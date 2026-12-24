using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Hora y tiempo de la partida, y lo que se ve de los apoyos del oficial: humo, bengalas y la pasada del avión.
    /// Cuánto tapa cada cosa lo decide el núcleo; aquí se dibuja para que se vea lo mismo que ven los bots.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private int tiempo;
        /// <summary>Parte de la distancia de bruma normal: con niebla o de noche se pierde antes la vista.</summary>
        private float bruma = 1f;
        private Transform lluvia;
        private Mesh gotas;
        private Material gotaMaterial;
        private readonly List<Avion> aviones = new List<Avion>();
        private readonly Dictionary<SignalFlare, Light> luces = new Dictionary<SignalFlare, Light>();

        private sealed class Avion
        {
            public Transform Root, Helice;
            public AudioSource Motor;
            public Vector3 Centro, Rumbo;
            public float Llega;
        }

        public bool Lloviendo { get { return tiempo == 2; } }

        /// <summary>Se llama al acabar de levantar el mapa: cambia el sol, el ambiente, la bruma y el cielo.</summary>
        private void AplicaTiempo()
        {
            tiempo = Mathf.Clamp(session.Sim.Config.Weather, 0, Simulation.WeatherNames.Length - 1);
            bruma = 1f;
            if (lluvia != null) Destroy(lluvia.gameObject);
            lluvia = null;
            aviones.Clear();
            luces.Clear();
            Color tint = Color.white;
            float clouds = 0.56f;
            if (tiempo == 1)
            {
                Ambiente(new Color(0.95f, 0.93f, 0.88f), 0.55f, 0.92f, new Color(0.74f, 0.77f, 0.79f), new Vector3(34f, -42f, 0f));
                sun.shadowStrength *= 0.5f;
                bruma = 0.16f;
                clouds = 0.95f;
            }
            else if (tiempo == 2)
            {
                Ambiente(new Color(0.78f, 0.84f, 0.92f), 0.42f, 0.82f, new Color(0.52f, 0.56f, 0.6f), new Vector3(48f, -42f, 0f));
                sun.shadowStrength *= 0.45f;
                bruma = 0.42f;
                clouds = 1.6f;
                tint = new Color(0.68f, 0.71f, 0.75f);
                HazLluvia();
            }
            else if (tiempo == 3)
            {
                Ambiente(new Color(1f, 0.7f, 0.5f), 0.95f, 0.8f, new Color(0.8f, 0.66f, 0.62f), new Vector3(9f, 118f, 0f));
                bruma = 0.55f;
                tint = new Color(0.98f, 0.84f, 0.82f);
            }
            else if (tiempo == 4)
            {
                Ambiente(new Color(0.52f, 0.64f, 0.95f), 0.72f, 0.62f, new Color(0.13f, 0.165f, 0.25f), new Vector3(42f, 60f, 0f));
                bruma = 0.34f;
                clouds = 0.42f;
                tint = new Color(0.17f, 0.215f, 0.33f);
            }
            Particulas.Luz = tiempo == 4 ? new Color(0.24f, 0.28f, 0.38f) : tiempo == 2 ? new Color(0.75f, 0.77f, 0.8f) : Color.white;
            Shader.SetGlobalFloat("_Mojado", tiempo == 2 ? 1f : 0f);
            if (skybox != null)
            {
                skybox.SetColor("_Tinte", tint);
                skybox.SetFloat("_Nubes", clouds);
                skybox.SetFloat("_Noche", tiempo == 4 ? 1f : 0f);
            }
        }

        private void Ambiente(Color light, float strength, float ambient, Color fog, Vector3 angle)
        {
            sun.color = light;
            sun.intensity = strength;
            sun.transform.rotation = Quaternion.Euler(angle);
            Color cool = tiempo == 4 ? new Color(0.62f, 0.76f, 1.1f) : Color.white;
            RenderSettings.ambientSkyColor *= cool * ambient;
            RenderSettings.ambientEquatorColor *= cool * ambient;
            RenderSettings.ambientGroundColor *= cool * ambient;
            RenderSettings.fogColor = fog;
            Shader.SetGlobalFloat("_LuzFigura", tiempo == 4 ? 0.62f : 1f);
        }

        /// <summary>Gotas alargadas en una caja que sigue a la cámara. Una sola malla: no hay partículas que simular.</summary>
        private void HazLluvia()
        {
            if (gotas == null)
            {
                System.Random dice = new System.Random(36);
                const int count = 2600;
                Vector3[] v = new Vector3[count * 4];
                Vector2[] uv = new Vector2[v.Length];
                int[] t = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    float a = (float)dice.NextDouble() * Mathf.PI * 2f, d = 0.8f + Mathf.Sqrt((float)dice.NextDouble()) * 17f, y = (float)dice.NextDouble() * 24f - 12f;
                    Vector3 at = new Vector3(Mathf.Cos(a) * d, y, Mathf.Sin(a) * d), across = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (0.004f + d * 0.0007f), down = new Vector3(0.05f, -0.55f, 0.02f);
                    v[i * 4] = at - across;
                    v[i * 4 + 1] = at + across;
                    v[i * 4 + 2] = at + across + down;
                    v[i * 4 + 3] = at - across + down;
                    int n = i * 6, b = i * 4;
                    t[n] = b; t[n + 1] = b + 1; t[n + 2] = b + 2; t[n + 3] = b; t[n + 4] = b + 2; t[n + 5] = b + 3;
                }
                gotas = new Mesh { name = "Gotas", vertices = v, uv = uv, triangles = t };
                gotas.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            }
            if (gotaMaterial == null)
            {
                Shader s = Resources.Load<Shader>("Grafica/Lluvia");
                if (s == null) return;
                gotaMaterial = new Material(s);
            }
            lluvia = new GameObject("Lluvia").transform;
            lluvia.SetParent(root.transform, false);
            for (int k = 0; k < 2; k++)
            {
                GameObject g = new GameObject("Capa " + k);
                g.transform.SetParent(lluvia, false);
                g.transform.localPosition = Vector3.up * 24f * k;
                g.AddComponent<MeshFilter>().sharedMesh = gotas;
                MeshRenderer r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = gotaMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        private void UpdateTiempo(float dt)
        {
            Simulation sim = session.Sim;
            Camera cam = CamaraFoto != null ? CamaraFoto : Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            if (lluvia != null)
            {
                double x = eye.x, y = sim.World.Height - eye.z;
                bool inside = x > 0 && y > 0 && x < sim.World.Width && y < sim.World.Height && sim.World.Covered(x, y) && eye.y - FloorAt(eye) < 4f;
                if (lluvia.gameObject.activeSelf == inside) lluvia.gameObject.SetActive(!inside);
                lluvia.position = eye - Vector3.up * (Time.time * 15f % 24f);
            }
            if (particles != null)
                foreach (SmokeCloud c in sim.Smokes)
                {
                    int age = sim.Tick - c.From;
                    if (age < 0 || age > SmokeCloud.LastTicks - 5 * Simulation.TicksPerSecond) continue;
                    Vector3 at = session.ToWorld(c.X, c.Y);
                    // Al caer, deprisa para que cierre a tiempo; después, lo justo para mantenerla.
                    if (Random.value < dt * (age < SmokeCloud.GrowTicks ? 34f : 15f))
                    {
                        float turn = Rand(0f, 6.283f), off = Mathf.Sqrt(Random.value) * (float)SmokeCloud.Radius * 0.75f;
                        particles.Nube(at + new Vector3(Mathf.Cos(turn) * off, Rand(0.5f, 2f), Mathf.Sin(turn) * off), new Vector3(Rand(0f, 0.35f), Rand(0.05f, 0.25f), Rand(-0.15f, 0.15f)), Rand(6f, 8.5f), 4.2f, 8f, new Color(0.82f, 0.82f, 0.8f), 0.95f);
                    }
                }
            foreach (SignalFlare f in sim.Flares)
            {
                Light l;
                if (sim.Tick < f.From) continue;
                if (!luces.TryGetValue(f, out l) || l == null)
                {
                    Transform t = Part(Shapes.Ico, root.transform, Vector3.zero, Vector3.one * 0.5f, Glow(new Color(1f, 0.95f, 0.8f)));
                    t.name = "Bengala";
                    l = t.gameObject.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.93f, 0.76f);
                    l.range = 95f;
                    luces[f] = l;
                }
                float life = (sim.Tick - f.From) / (float)SignalFlare.LastTicks;
                l.transform.position = session.ToWorld(f.X, f.Y) + new Vector3(Mathf.Sin(Time.time * 0.7f) * 2f, 46f - 30f * life, Mathf.Cos(Time.time * 0.5f) * 2f);
                l.intensity = (tiempo == 4 ? 1f : 0.06f) * (0.5f + Mathf.PerlinNoise(Time.time * 9f, 0.5f) * 0.14f) * Mathf.Clamp01((1f - life) * 6f);
                if (particles != null && Random.value < dt * 5f) particles.Hilo(l.transform.position + Vector3.up * 0.5f, 0.5f);
            }
            if (luces.Count > sim.Flares.Count)
                foreach (SignalFlare f in new List<SignalFlare>(luces.Keys))
                    if (!sim.Flares.Contains(f))
                    {
                        if (luces[f] != null) Destroy(luces[f].gameObject);
                        luces.Remove(f);
                    }
            for (int i = aviones.Count - 1; i >= 0; i--)
            {
                Avion a = aviones[i];
                float s = Time.time - a.Llega;
                if (s > 9f || a.Root == null)
                {
                    if (a.Root != null) Destroy(a.Root.gameObject);
                    aviones.RemoveAt(i);
                    continue;
                }
                if (session.Paused) a.Llega += Time.unscaledDeltaTime;
                a.Root.position = a.Centro + a.Rumbo * (s * 58f) + Vector3.up * (38f + s * s * 0.9f);
                a.Root.rotation = Quaternion.LookRotation(a.Rumbo) * Quaternion.Euler(-s * 1.8f, 0f, Mathf.Sin(Time.time * 1.3f) * 4f);
                a.Helice.localRotation = Quaternion.Euler(0f, 0f, Time.time * 2300f % 360f);
            }
        }

        private void SupportEvent(GameEvent e)
        {
            if (e.B != Simulation.CallPlane) return;
            Soldier s = session.Sim.Soldiers[e.A];
            Vector3 at = session.ToWorld(e.X, e.Y), look = at - session.ToWorld(s.X, s.Y);
            look.y = 0f;
            if (look.sqrMagnitude < 1f) return;
            // De través a la vista del oficial, igual que la hilera de bombas del núcleo.
            Vector3 way = Quaternion.Euler(0f, 90f, 0f) * look.normalized;
            Transform r = Pivot("Avión", root.transform, at);
            Color tone = s.Side == 0 ? new Color(0.36f, 0.4f, 0.3f) : new Color(0.5f, 0.49f, 0.45f);
            Material skin = Telas.Chapa(tone) ?? Paint(tone), dark = Paint(new Color(0.09f, 0.09f, 0.09f)), band = Paint(s.Side == 0 ? new Color(0.62f, 0.13f, 0.1f) : new Color(0.92f, 0.92f, 0.9f));
            // Biplano de asalto genérico: dos planos, montantes, morro redondo y tren fijo.
            Part(Shapes.Redondo, r, new Vector3(0f, 0f, 0.4f), new Vector3(1.1f, 1.2f, 3.2f), skin);
            Part(Shapes.Redondo, r, new Vector3(0f, 0.1f, -2.4f), new Vector3(0.7f, 0.8f, 5.4f), skin);
            Part(Shapes.Cube, r, new Vector3(0f, 1.25f, 0.6f), new Vector3(9.6f, 0.1f, 1.5f), skin);
            Part(Shapes.Cube, r, new Vector3(0f, -0.35f, 0.3f), new Vector3(8.4f, 0.1f, 1.4f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(Shapes.Cube, r, new Vector3(side * 3.1f, 0.45f, 0.9f), new Vector3(0.07f, 1.6f, 0.1f), dark);
                Part(Shapes.Cube, r, new Vector3(side * 3.1f, 0.45f, 0.1f), new Vector3(0.07f, 1.6f, 0.1f), dark);
                Part(Shapes.Cube, r, new Vector3(side * 4.4f, 1.31f, 0.6f), new Vector3(0.6f, 0.02f, 1.5f), band);
                Part(Shapes.Cube, r, new Vector3(side * 3.9f, -0.41f, 0.3f), new Vector3(0.6f, 0.02f, 1.4f), band);
                Part(Shapes.Cube, r, new Vector3(side * 0.75f, -0.85f, 0.9f), new Vector3(0.08f, 0.9f, 0.1f), dark);
                Part(Shapes.Disc, r, new Vector3(side * 0.85f, -1.3f, 0.95f), new Vector3(0.75f, 0.16f, 0.75f), dark).localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            Part(Shapes.Cube, r, new Vector3(0f, 0.25f, -4.6f), new Vector3(3f, 0.07f, 0.9f), skin);
            Part(Shapes.Cube, r, new Vector3(0f, 0.85f, -4.7f), new Vector3(0.07f, 1.2f, 0.95f), band);
            Transform prop = Pivot("Hélice", r, new Vector3(0f, 0f, 2.05f));
            Part(Shapes.Cube, prop, Vector3.zero, new Vector3(2.5f, 0.17f, 0.05f), dark);
            AudioSource motor = r.gameObject.AddComponent<AudioSource>();
            motor.clip = Resources.Load<AudioClip>("Audio/Motor");
            motor.loop = true;
            motor.spatialBlend = 1f;
            motor.pitch = 1.9f;
            motor.dopplerLevel = 0.8f;
            motor.minDistance = 30f;
            motor.maxDistance = 900f;
            motor.volume = Prefs.Effects * Prefs.Vehicles;
            if (motor.clip != null && !session.InMenu) motor.Play();
            aviones.Add(new Avion { Root = r, Helice = prop, Motor = motor, Centro = at, Rumbo = way, Llega = Time.time + (Simulation.PlaneDelay / (float)Simulation.TicksPerSecond) / Mathf.Max(0.2f, session.TimeScale) });
            aviones[aviones.Count - 1].Root.position = at - way * 400f + Vector3.up * 60f;
        }
    }
}
