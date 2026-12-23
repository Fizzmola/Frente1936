using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Fuego, explosiones y sonidos de las armas de apoyo en la galería, con las mismas partículas que la batalla.
    /// La galería no tiene simulación: aquí solo hay imagen y sonido, sin daño.
    /// </summary>
    public sealed class GaleriaFuego : MonoBehaviour
    {
        /// <summary>Alcance del chorro; el mismo que en la batalla.</summary>
        public const float Alcance = (float)Frente.Core.Simulation.FlameReach;
        private const float DuraFoco = 8f;
        private const int MaxFocos = 24;
        /// <summary>Lo que sigue saliendo el chorro tras el último disparo, para que no parpadee entre dos.</summary>
        private const float Sosten = 0.2f;

        private struct Foco { public Vector3 En; public float Hasta; }

        private readonly Particulas particulas = new Particulas();
        private readonly List<Foco> focos = new List<Foco>();
        private Camera cam;
        private Texture2D atlas;
        private Material humoMat, fuegoMat;
        private Mesh humo, fuego;
        private int humoAntes, fuegoAntes;
        private Light luz;
        private float chorroHasta, destelloHasta;
        private Vector3 chorroA;
        private System.Func<Vector3> boca;
        private AudioSource vozChorro, vozFuego, vozGolpe;
        private AudioClip tiroMortero, silbido, explosion, granada;

        public void Setup(Camera camara, System.Func<Vector3> bocaDelArma)
        {
            cam = camara;
            boca = bocaDelArma;
            atlas = new Texture2D(Particulas.Celda * Particulas.Columnas, Particulas.Celda * Particulas.Filas, TextureFormat.RGBA32, true);
            atlas.wrapMode = TextureWrapMode.Clamp;
            atlas.SetPixels(Particulas.Atlas());
            atlas.Apply();
            Shader shader = Resources.Load<Shader>("Efectos/Fuego") ?? Shader.Find("Sprites/Default");
            humoMat = new Material(shader) { mainTexture = atlas };
            fuegoMat = new Material(shader) { mainTexture = atlas };
            fuegoMat.SetFloat("_Brillo", 0.8f);
            fuegoMat.renderQueue = humoMat.renderQueue + 1;
            humo = Capa("Humo de la galería", humoMat);
            fuego = Capa("Fuego de la galería", fuegoMat);
            GameObject l = new GameObject("Luz del fuego");
            l.transform.SetParent(transform, false);
            luz = l.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.55f, 0.2f);
            luz.range = 16f;
            luz.enabled = false;
            vozChorro = Voz(Synth.Fire("Chorro de llamas", 2f, 0.16f, 0f));
            vozFuego = Voz(Synth.Fire("Fuego", 3f, 0.05f, 1f));
            vozGolpe = Voz(null);
            vozGolpe.volume = 1f;
            tiroMortero = Synth.Noise("Disparo de mortero", 0.5f, 9f, 0.12f, 72f, 51);
            silbido = Synth.Tone("Silbido", 1.5f, 1500f, 480f, 0.3f);
            explosion = Synth.Noise("Explosión de mortero", 2.6f, 2.0f, 0.14f, 36f, 52);
            granada = Synth.Noise("Explosión de granada", 1.6f, 3.2f, 0.18f, 48f, 53);
        }

        private Mesh Capa(string nombre, Material material)
        {
            GameObject g = new GameObject(nombre);
            // Los vértices van en coordenadas del mundo: la capa no puede moverse con la galería.
            g.transform.SetParent(transform, false);
            g.transform.position = Vector3.zero;
            Mesh m = BattlefieldView.ParticleMesh(nombre);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return m;
        }

        private AudioSource Voz(AudioClip clip)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = clip != null;
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.volume = 0f;
            return a;
        }

        /// <summary>Un disparo del lanzallamas: el chorro va a donde se mira y deja ardiendo el suelo que alcanza.</summary>
        public void Chorro(Vector3 ojo, Vector3 dir)
        {
            Vector3 desde = boca();
            RaycastHit hit;
            Vector3 fin = Physics.Raycast(ojo, dir, out hit, 60f) ? hit.point : ojo + dir * 60f;
            Vector3 d = fin - desde;
            if (d.magnitude > Alcance) d = d.normalized * Alcance;
            chorroA = desde + d;
            chorroHasta = Time.time + Sosten;
            if (!Physics.Raycast(chorroA + Vector3.up * 0.3f - d.normalized * 0.3f, Vector3.down, out hit, 3f) || hit.normal.y < 0.5f) return;
            for (int i = 0; i < focos.Count; i++)
                if (Vector3.Distance(focos[i].En, hit.point) < 1.2f) { focos[i] = new Foco { En = focos[i].En, Hasta = Time.time + DuraFoco }; return; }
            if (focos.Count >= MaxFocos) focos.RemoveAt(0);
            focos.Add(new Foco { En = hit.point, Hasta = Time.time + DuraFoco });
        }

        public void DisparoMortero(Vector3 tubo, Vector3 dir)
        {
            particulas.Bocanada(tubo, dir);
            vozGolpe.PlayOneShot(tiroMortero, Prefs.Effects);
        }

        public void Silbido() { vozGolpe.PlayOneShot(silbido, 0.5f * Prefs.Effects); }

        public void Explosion(Vector3 en, bool mortero)
        {
            particulas.Explosion(en, mortero ? 2.2f : 1.2f);
            float lejos = Vector3.Distance(cam.transform.position, en);
            vozGolpe.PlayOneShot(mortero ? explosion : granada, Mathf.Clamp(1f - lejos / 140f, 0.25f, 1f) * Prefs.Effects);
            luz.transform.position = en + Vector3.up * 1.2f;
            destelloHasta = Time.time + 0.16f;
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            float dt = Time.deltaTime;
            float titila = 0.75f + 0.25f * Mathf.Sin(Time.time * 31f) * Mathf.Sin(Time.time * 19f);
            bool chorro = Time.time < chorroHasta;
            if (chorro) particulas.Chorro(boca(), chorroA, dt);
            Vector3 ojo = cam.transform.position;
            float cerca = float.MaxValue;
            Vector3 focoCerca = Vector3.zero;
            for (int i = focos.Count - 1; i >= 0; i--)
            {
                float queda = focos[i].Hasta - Time.time;
                if (queda <= 0f) { focos.RemoveAt(i); continue; }
                float d = Vector3.Distance(focos[i].En, ojo);
                if (d < cerca) { cerca = d; focoCerca = focos[i].En; }
                particulas.Hoguera(focos[i].En, (float)Frente.Core.FirePatch.Radius, Mathf.Clamp01(queda / (DuraFoco * 0.6f)), Mathf.Min(1f, 16f / focos.Count), dt);
            }
            if (Time.time < destelloHasta) { luz.enabled = true; luz.intensity = 6f; }
            else if (chorro) { luz.enabled = true; luz.intensity = 3.2f * titila; luz.transform.position = Vector3.Lerp(boca(), chorroA, 0.45f) + Vector3.up; }
            else if (focos.Count > 0) { luz.enabled = true; luz.intensity = 2f * titila; luz.transform.position = focoCerca + Vector3.up * 0.8f; }
            else luz.enabled = false;
            Bucle(vozChorro, chorro ? 0.8f : 0f, 14f, dt);
            Bucle(vozFuego, focos.Count > 0 ? 0.7f * Mathf.Clamp01(1f - cerca / 60f) : 0f, 3f, dt);

            particulas.Avanzar(dt);
            particulas.Componer(ojo, cam.transform.right, cam.transform.up, cam.transform.forward);
            humoAntes = Subir(humo, particulas.Humo, humoAntes, ojo);
            fuegoAntes = Subir(fuego, particulas.Fuego, fuegoAntes, ojo);
        }

        private static void Bucle(AudioSource a, float volumen, float ritmo, float dt)
        {
            a.volume = Mathf.MoveTowards(a.volume, volumen * Prefs.Effects, dt * ritmo);
            if (a.volume > 0.001f) { if (!a.isPlaying) a.Play(); }
            else if (a.isPlaying) a.Stop();
        }

        private static int Subir(Mesh m, Particulas.Lote lote, int antes, Vector3 ojo)
        {
            if (lote.Quads == 0 && antes == 0) return 0;
            m.vertices = lote.Vertices;
            m.colors = lote.Colors;
            m.uv = lote.Uv;
            // La galería está a 6 km del origen: la caja va con la cámara o el motor descartaría el fuego.
            m.bounds = new Bounds(ojo, Vector3.one * 2000f);
            return lote.Quads;
        }

        private void OnDestroy()
        {
            Destroy(humo);
            Destroy(fuego);
            Destroy(humoMat);
            Destroy(fuegoMat);
            Destroy(atlas);
        }
    }
}
