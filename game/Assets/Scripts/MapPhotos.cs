using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Imagen de cada mapa para el menú, tomada del propio juego en el equipo del jugador: la primera vez que se abre un
    /// mapa, una cámara aparte lo retrata durante un fotograma y se guarda en la carpeta de datos. No viaja en el
    /// repositorio, así que siempre enseña el mapa tal como se ve con la versión instalada.
    /// </summary>
    public sealed class MapPhotos : MonoBehaviour
    {
        private const int Width = 960, Height = 540, Warmup = 20;
        private static readonly Dictionary<string, Texture2D> loaded = new Dictionary<string, Texture2D>();

        private GameSession session;
        private int wait = -1;
        private string file;
        private string map;
        private Camera cam;
        private RenderTexture target;

        public void Setup(GameSession owner)
        {
            session = owner;
            session.BattleStarted += Plan;
        }

        private static string PathOf(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return Path.Combine(Path.Combine(Application.persistentDataPath, "mapas"), name + " " + Application.version + ".png");
        }

        /// <summary>Imagen de ese mapa, o null si aún no se ha jugado con esta versión.</summary>
        public static Texture2D Of(string name)
        {
            Texture2D image;
            if (loaded.TryGetValue(name, out image)) return image;
            try
            {
                string path = PathOf(name);
                if (File.Exists(path))
                {
                    image = new Texture2D(2, 2);
                    if (!image.LoadImage(File.ReadAllBytes(path))) image = null;
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { image = null; }
            loaded[name] = image;
            return image;
        }

        private void Plan()
        {
            Finish();
            if (session.Benchmarking || session.Scenario == null) return;
            map = GameSession.MapName(session.Scenario);
            file = PathOf(map);
            wait = File.Exists(file) ? -1 : Warmup;
        }

        private void LateUpdate()
        {
            if (wait < 0 || session.Sim == null) return;
            wait--;
            if (wait == 0) Shoot();
            else if (wait < 0) Keep();
        }

        private void Shoot()
        {
            Vector3 from, at;
            Viewpoint(session.Sim.World, out from, out at);
            target = new RenderTexture(Width, Height, 24);
            cam = new GameObject("Foto del mapa").AddComponent<Camera>();
            cam.transform.position = from;
            cam.transform.LookAt(at);
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = Prefs.DrawDistance + 150f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.66f, 0.72f, 0.8f);
            cam.targetTexture = target;
            Acabado.Poner(cam);
        }

        /// <summary>Al fotograma siguiente, la cámara ya ha pintado su textura: se guarda y se retira.</summary>
        private void Keep()
        {
            if (cam == null || target == null) { Finish(); return; }
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, Width, Height), 0, 0);
            image.Apply();
            RenderTexture.active = before;
            loaded[map] = image;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllBytes(file, image.EncodeToPNG());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.Log("No se pudo guardar la imagen del mapa: " + e.Message); }
            Finish();
        }

        private void Finish()
        {
            wait = -1;
            if (cam != null)
            {
                cam.targetTexture = null;
                Destroy(cam.gameObject);
            }
            if (target != null) { target.Release(); Destroy(target); }
            cam = null;
            target = null;
        }

        /// <summary>
        /// Desde lo alto y a un lado del sector más céntrico, en la dirección en la que el terreno deja verlo desde más
        /// abajo: así salen fachadas y calles, y no solo tejados.
        /// </summary>
        private void Viewpoint(World world, out Vector3 from, out Vector3 at)
        {
            double mx = 0.0, my = 0.0;
            foreach (Sector s in world.Sectors) { mx += s.X / world.Sectors.Length; my += s.Y / world.Sectors.Length; }
            double x = world.Width / 2.0, y = world.Height / 2.0, best = double.MaxValue;
            foreach (Sector s in world.Sectors)
            {
                double d = (s.X - mx) * (s.X - mx) + (s.Y - my) * (s.Y - my);
                if (d < best) { best = d; x = s.X; y = s.Y; }
            }
            at = session.ToWorld(x, y) + Vector3.up * 2f;
            from = at + new Vector3(0f, 30f, -45f);
            float lowest = float.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                double a = i * Math.PI / 6.0, fx = x + Math.Cos(a) * 48.0, fy = y + Math.Sin(a) * 48.0;
                if (fx < 2.0 || fy < 2.0 || fx > world.Width - 2.0 || fy > world.Height - 2.0) continue;
                Vector3 ground = session.ToWorld(fx, fy);
                // Un poco de preferencia por mirar al norte, con el sol a la espalda.
                float cost = Mathf.Abs(ground.y + 17f - at.y - 15f) - (float)Math.Sin(a) * 3f;
                if (cost >= lowest) continue;
                lowest = cost;
                from = new Vector3(ground.x, Mathf.Max(ground.y + 17f, at.y + 11f), ground.z);
            }
        }
    }
}
