using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// -modelos CARPETA: retrata de cerca, en Arén grande y con su luz, un vehículo de cada clase y una fila de soldados de los
    /// dos bandos; con -soldados, solo los soldados, de frente, de medio lado y las manos. Solo para comparar antes y después; sin el argumento no hace nada.
    /// </summary>
    public sealed class RevisionModelos : MonoBehaviour
    {
        private readonly List<FiguraAnimada> figuras = new List<FiguraAnimada>();
        private readonly List<Soldier> quienes = new List<Soldier>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Empieza()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-modelos") >= 0) new GameObject("Revisión de modelos").AddComponent<RevisionModelos>();
        }

        private void LateUpdate()
        {
            for (int i = 0; i < figuras.Count; i++) figuras[i].Actualizar(quienes[i], Time.time * Simulation.TicksPerSecond, false, -10f, 0f);
        }

        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            string dir = args[Array.IndexOf(args, "-modelos") + 1];
            Directory.CreateDirectory(dir);
            QualitySettings.vSyncCount = 0;
            yield return new WaitForSecondsRealtime(4f);
            GameSession session = FindFirstObjectByType<GameSession>();
            string file = Path.Combine(Application.streamingAssetsPath, "Scenarios", Array.IndexOf(args, "-ligero") >= 0 ? "aren_pequeno_v2.scenario" : "aren_grande_v2.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(file), name => File.ReadAllText(Path.Combine(Path.GetDirectoryName(file), name)));
            session.StartBattle(read.Scenario, 0);
            yield return new WaitForSecondsRealtime(3f);
            foreach (Hud hud in FindObjectsByType<Hud>(FindObjectsSortMode.None)) hud.enabled = false;
            Camera cam = new GameObject("Cámara de modelos").AddComponent<Camera>();
            cam.depth = 90f;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            // Una ventana tapada con sincronización vertical casi no avanza.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
            if (Array.IndexOf(args, "-heroes") < 0) Acabado.Poner(cam);
            var hechos = new HashSet<VehicleModel>();
            // -solo clave,clave: solo esos vehículos.
            int filtro = Array.IndexOf(args, "-solo");
            foreach (Vehicle v in session.Sim.World.Vehicles)
            {
                if (filtro >= 0 && filtro + 1 < args.Length && Array.IndexOf(args[filtro + 1].Split(','), v.Model.Key) < 0) continue;
                if (!hechos.Add(v.Model) || Array.IndexOf(args, "-soldados") >= 0) continue;
                Vector3 en = session.ToWorld(v.X, v.Y), f = new Vector3((float)v.ForwardX, 0f, -(float)v.ForwardY), l = new Vector3(f.z, 0f, -f.x);
                float r = v.Model.Flies ? 8f : v.Model.Small ? 2.1f : 5f;
                Vector3 centro = en + Vector3.up * (v.Model.Small ? 0.6f : 1.05f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 d = i == 0 ? f * 0.8f + l * 0.65f : i == 1 ? -f * 0.8f - l * 0.65f : f * 0.35f + l * 0.4f;
                    cam.transform.position = centro + d * r + Vector3.up * r * (i == 2 ? 0.12f : 0.25f);
                    cam.transform.LookAt(centro + (i == 2 ? f * 0.3f * r * 0.5f : Vector3.zero));
                    yield return new WaitForSecondsRealtime(i == 0 ? 1.6f : 0.4f);
                    yield return Foto(dir, v.Model.Key + "_" + i);
                }
            }
            // Fila de soldados: tres clases por bando, en la plaza del camión.
            Vector3 suelo = session.ToWorld(3121, 1500);
            Vehicle camion = Array.Find(session.Sim.World.Vehicles, v => v.Model == VehicleModel.Truck) ?? session.Sim.World.Vehicles[0];
            Vector3 lado = new Vector3(-(float)camion.ForwardY, 0f, -(float)camion.ForwardX);
            double cx = camion.X + camion.ForwardX * 9.0, cy = camion.Y + camion.ForwardY * 9.0;
            suelo = session.ToWorld(cx, cy);
            Arsenal arsenal = new Arsenal();
            if (Array.IndexOf(args, "-heroes") >= 0)
            {
                yield return Heroes(session, cam, dir, suelo, camion, arsenal);
                Application.Quit(0);
                yield break;
            }
            for (int i = 0; i < 6; i++)
            {
                int bando = i / 3, clase = i % 3 * 2;
                Soldier s = new Soldier(900 + i * 7, bando, 0, 0, 0, 2) { Kind = clase, LookX = camion.ForwardX, LookY = camion.ForwardY };
                s.Primary = arsenal.Long(bando, clase, i % 2);
                s.Secondary = arsenal.GetSidearm(bando, 0);
                s.Rounds = 5;
                Transform cuerpo = new GameObject("Retrato " + i).transform;
                Vector3 p = suelo + lado * ((i - 2.5f) * 0.95f);
                p.y = (float)session.Sim.World.Ground(p.x, session.Sim.World.Height - p.z);
                cuerpo.position = p;
                quienes.Add(s);
                figuras.Add(new FiguraAnimada(cuerpo, s));
            }
            Vector3 mira = new Vector3((float)camion.ForwardX, 0f, -(float)camion.ForwardY);
            cam.transform.position = suelo + mira * 5.2f + Vector3.up * 1.7f;
            cam.transform.LookAt(suelo + Vector3.up * 1.0f);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Foto(dir, "soldados_0");
            for (int i = 0; i < 6; i++)
            {
                Transform cabeza = null, mano = null;
                foreach (Transform t in quienes[i] != null ? GameObject.Find("Retrato " + i).GetComponentsInChildren<Transform>() : new Transform[0])
                {
                    if (t.name == "Head") cabeza = t;
                    if (t.name == "LeftHand") mano = t;
                }
                if (cabeza == null) continue;
                Vector3 cara = cabeza.position + Vector3.up * 0.06f;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 donde = k == 3 ? mano.position : k == 2 ? cara - Vector3.up * 0.28f : cara;
                    Vector3 d = k == 0 ? mira : k == 1 ? mira * 0.62f + lado * 0.78f : k == 2 ? mira * 0.9f - lado * 0.45f : mira * 0.8f + Vector3.up * 0.5f;
                    cam.transform.position = donde + d * (k == 2 ? 1.5f : k == 3 ? 0.55f : 0.62f);
                    cam.transform.LookAt(donde);
                    yield return new WaitForSecondsRealtime(0.12f);
                    yield return Foto(dir, "soldados_cerca_" + i + "_" + k);
                }
            }
            // Las demás clases, agachadas y tumbadas, y la misma fila a 60 m con la malla sencilla.
            for (int i = 0; i < 6; i++) Destroy(GameObject.Find("Retrato " + i));
            figuras.Clear();
            quienes.Clear();
            int[] clases = { Arsenal.Officer, Arsenal.Medic, Arsenal.Sniper, Arsenal.Officer, Arsenal.Medic, 0 };
            for (int vuelta = 0; vuelta < 3; vuelta++)
            {
                for (int i = 0; i < 6; i++)
                {
                    if (vuelta == 0)
                    {
                        Soldier s = new Soldier(960 + i * 5, i / 3, 0, 0, 0, 2) { Kind = clases[i], LookX = camion.ForwardX, LookY = camion.ForwardY };
                        s.Primary = arsenal.Long(i / 3, clases[i], 0);
                        s.Secondary = arsenal.GetSidearm(i / 3, 0);
                        s.Rounds = 5;
                        Transform cuerpo = new GameObject("Segundo " + i).transform;
                        Vector3 p = suelo + lado * ((i - 2.5f) * 1.1f);
                        p.y = (float)session.Sim.World.Ground(p.x, session.Sim.World.Height - p.z);
                        cuerpo.position = p;
                        quienes.Add(s);
                        figuras.Add(new FiguraAnimada(cuerpo, s));
                    }
                    quienes[i].Crouched = vuelta == 1;
                    quienes[i].Prone = vuelta == 2;
                }
                cam.fieldOfView = 40f;
                cam.transform.position = suelo + mira * 5.2f + Vector3.up * 1.9f;
                cam.transform.LookAt(suelo + Vector3.up * (vuelta == 0 ? 1f : 0.5f));
                yield return new WaitForSecondsRealtime(2f);
                yield return Foto(dir, "soldados_pose_" + vuelta);
                if (vuelta != 0) continue;
                cam.fieldOfView = 4f;
                cam.transform.position = suelo + mira * 42f + Vector3.up * 34f;
                cam.transform.LookAt(suelo + Vector3.up);
                yield return new WaitForSecondsRealtime(1f);
                yield return Foto(dir, "soldados_pose_lejos");
            }
            Application.Quit(0);
        }

        /// <summary>
        /// -modelos CARPETA -heroes: los retratos de clase del menú y del despliegue (Resources/UI/Heroes), con fondo transparente.
        /// La transparencia sale de retratar lo mismo sobre negro y sobre blanco.
        /// </summary>
        private IEnumerator Heroes(GameSession session, Camera cam, string dir, Vector3 suelo, Vehicle camion, Arsenal arsenal)
        {
            const int ancho = 640, alto = 1000, capa = 31;
            cam.enabled = false;
            cam.cullingMask = 1 << capa;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.fieldOfView = 22f;
            cam.allowHDR = false;
            // De cara al sol, algo girados para que la sombra dé volumen.
            Vector3 mira = RenderSettings.sun != null ? -RenderSettings.sun.transform.forward : new Vector3((float)camion.ForwardX, 0f, -(float)camion.ForwardY);
            mira.y = 0f;
            mira = Quaternion.Euler(0f, 20f, 0f) * mira.normalized;
            Vector3 lado = new Vector3(mira.z, 0f, -mira.x);
            var lienzo = new RenderTexture(ancho * 2, alto * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var foto = new Texture2D(ancho * 2, alto * 2, TextureFormat.RGB24, false);
            cam.targetTexture = lienzo;
            for (int i = 0; i < 14; i++)
            {
                int bando = i / 7, clase = i % 7;
                Soldier s = new Soldier(900 + i * 7, bando, 0, 0, 0, 2) { Kind = clase, LookX = mira.x, LookY = -mira.z };
                s.Primary = arsenal.Long(bando, clase, 0);
                s.Secondary = arsenal.GetSidearm(bando, 0);
                s.Rounds = 5;
                Transform cuerpo = new GameObject("Héroe " + i).transform;
                cuerpo.SetPositionAndRotation(suelo, Quaternion.LookRotation(mira));
                quienes.Add(s);
                figuras.Add(new FiguraAnimada(cuerpo, s));
                yield return new WaitForSecondsRealtime(1f);
                yield return new WaitForEndOfFrame();
                foreach (Transform t in cuerpo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
                Vector3 centro = suelo + Vector3.up * 0.93f;
                cam.transform.position = centro + (mira * 0.82f + lado * 0.57f).normalized * 5.3f + Vector3.up * 0.25f;
                cam.transform.LookAt(centro);
                cam.transform.position += cam.transform.right * 0.19f;
                Color32[] negro = Retrata(cam, lienzo, foto, Color.black), blanco = Retrata(cam, lienzo, foto, Color.white);
                var sale = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
                var puntos = new Color32[ancho * alto];
                for (int y = 0; y < alto; y++)
                    for (int x = 0; x < ancho; x++)
                    {
                        float r = 0f, g = 0f, b = 0f, a = 0f;
                        for (int k = 0; k < 4; k++)
                        {
                            int n = (y * 2 + k / 2) * ancho * 2 + x * 2 + k % 2;
                            r += negro[n].r;
                            g += negro[n].g;
                            b += negro[n].b;
                            a += 255 - Mathf.Clamp(blanco[n].g - negro[n].g, 0, 255);
                        }
                        a /= 4f;
                        float q = a > 0.5f ? 255f / a / 4f : 0f;
                        puntos[y * ancho + x] = new Color32((byte)Mathf.Min(255f, r * q), (byte)Mathf.Min(255f, g * q), (byte)Mathf.Min(255f, b * q), (byte)a);
                    }
                sale.SetPixels32(puntos);
                File.WriteAllBytes(Path.Combine(dir, Records.ClassNames[clase] + (bando == 1 ? "_nacional" : "") + ".png"), sale.EncodeToPNG());
                Destroy(sale);
                figuras.Clear();
                quienes.Clear();
                Destroy(cuerpo.gameObject);
            }
        }

        private static Color32[] Retrata(Camera cam, RenderTexture lienzo, Texture2D foto, Color fondo)
        {
            cam.backgroundColor = fondo;
            cam.Render();
            RenderTexture antes = RenderTexture.active;
            RenderTexture.active = lienzo;
            foto.ReadPixels(new Rect(0f, 0f, lienzo.width, lienzo.height), 0, 0);
            RenderTexture.active = antes;
            return foto.GetPixels32();
        }

        private static IEnumerator Foto(string dir, string nombre)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, nombre + ".png"));
            yield return null;
            yield return null;
        }
    }
}
