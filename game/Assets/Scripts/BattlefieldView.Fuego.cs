using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Fuego y explosiones en pantalla: lanzallamas, suelo y soldados ardiendo, granadas y proyectiles de mortero.
    /// El cálculo está en <see cref="Particulas"/>; el daño, en el núcleo.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Lo que sigue saliendo el chorro tras el último aviso del núcleo, para que no parpadee.</summary>
        private const float JetHold = 0.16f;

        private Particulas particles;
        private Mesh smokeMesh, fireMesh;
        private Texture2D particleAtlas;
        private Material smokeMaterial, fireMaterial;
        private int smokeShown, fireShown;
        private float[] jetUntil;
        private Vector3[] jetTo;
        private Light jetLight;
        private readonly Light[] fireLights = new Light[3];
        private readonly Queue<GameObject> scorches = new Queue<GameObject>();

        private void BuildParticles()
        {
            particles = new Particulas();
            smokeShown = fireShown = 0;
            jetUntil = new float[session.Sim.Soldiers.Length];
            jetTo = new Vector3[session.Sim.Soldiers.Length];
            scorches.Clear();
            if (particleAtlas == null)
            {
                particleAtlas = new Texture2D(Particulas.Celda * Particulas.Columnas, Particulas.Celda * Particulas.Filas, TextureFormat.RGBA32, true);
                particleAtlas.wrapMode = TextureWrapMode.Clamp;
                particleAtlas.SetPixels(Particulas.Atlas());
                particleAtlas.Apply();
                Shader shader = Resources.Load<Shader>("Efectos/Fuego") ?? Shader.Find("Sprites/Default");
                smokeMaterial = new Material(shader) { mainTexture = particleAtlas };
                fireMaterial = new Material(shader) { mainTexture = particleAtlas };
                fireMaterial.SetFloat("_Brillo", 0.8f);
                // El fuego se dibuja encima del humo.
                fireMaterial.renderQueue = smokeMaterial.renderQueue + 1;
                smokeMesh = ParticleMesh("Humo");
                fireMesh = ParticleMesh("Fuego");
            }
            smokeMesh.vertices = particles.Humo.Vertices;
            fireMesh.vertices = particles.Fuego.Vertices;
            ParticleLayer(smokeMesh, smokeMaterial);
            ParticleLayer(fireMesh, fireMaterial);
            jetLight = FireLight("Luz del chorro", 16f);
            for (int i = 0; i < fireLights.Length; i++) fireLights[i] = FireLight("Luz de fuego " + i, 9f);
        }

        internal static Mesh ParticleMesh(string name)
        {
            int n = Particulas.Tope;
            int[] triangles = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                triangles[i * 6] = i * 4;
                triangles[i * 6 + 1] = i * 4 + 1;
                triangles[i * 6 + 2] = i * 4 + 2;
                triangles[i * 6 + 3] = i * 4;
                triangles[i * 6 + 4] = i * 4 + 2;
                triangles[i * 6 + 5] = i * 4 + 3;
            }
            Mesh m = new Mesh { name = name };
            m.vertices = new Vector3[n * 4];
            m.triangles = triangles;
            // Siempre se dibuja: las partículas se mueven por todo el mapa y recalcular la caja no compensa.
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            return m;
        }

        private void ParticleLayer(Mesh mesh, Material material)
        {
            GameObject g = new GameObject(mesh.name);
            g.transform.SetParent(root.transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private Light FireLight(string name, float range)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            Light l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.2f);
            l.range = range;
            l.enabled = false;
            return l;
        }

        private void ShowFlameShot(GameEvent e)
        {
            if (jetUntil == null) return;
            jetUntil[e.A] = Time.time + JetHold;
            jetTo[e.A] = session.ToWorld(e.X, e.Y) + Vector3.up * 0.7f;
        }

        private void ShowMortarShot(GameEvent e)
        {
            if (particles == null) return;
            Soldier s = session.Sim.Soldiers[e.A];
            Vector3 dir = new Vector3((float)s.LookX * 0.45f, 1f, -(float)s.LookY * 0.45f).normalized;
            particles.Bocanada(session.ToWorld(s.X, s.Y) + new Vector3((float)s.LookX * 0.7f, 0.9f, -(float)s.LookY * 0.7f), dir);
        }

        private void UpdateParticles(float dt)
        {
            Camera cam = Camera.main;
            if (particles == null || cam == null) return;
            if (session.Paused) return;
            Simulation sim = session.Sim;
            Vector3 eye = cam.transform.position;
            float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * 31f) * Mathf.Sin(Time.time * 19f);

            bool jet = false;
            foreach (Soldier s in sim.Soldiers)
            {
                if (!s.Alive) continue;
                if (Time.time < jetUntil[s.Id])
                {
                    Vector3 from = s.Id == firstPerson && held != null && held.Visible ? held.MuzzleWorld : MuzzleOf(s);
                    particles.Chorro(from, jetTo[s.Id], dt);
                    jetLight.transform.position = Vector3.Lerp(from, jetTo[s.Id], 0.45f) + Vector3.up;
                    jet = true;
                }
                if (s.BurnUntil > sim.Tick) particles.Antorcha(session.PositionOf(s.Id), s.Prone ? 0.5f : s.Crouched ? 1.1f : 1.65f, dt);
            }
            jetLight.enabled = jet;
            Polvo(eye, dt);
            jetLight.intensity = 3.2f * flicker;

            // Con muchos fuegos cada uno echa menos llamas, y los lejanos menos aún: el total no crece sin límite.
            float share = Mathf.Min(1f, 16f / Mathf.Max(1, sim.Fires.Count)) * Prefs.ParticleShare;
            for (int i = 0; i < fireLights.Length; i++) fireLights[i].enabled = false;
            int lit = 0;
            foreach (FirePatch f in sim.Fires)
            {
                Vector3 at = session.ToWorld(f.X, f.Y);
                float away = Vector3.Distance(at, eye);
                if (away > 260f) continue;
                float strength = Mathf.Clamp01((f.Until - sim.Tick) / (FirePatch.BurnTicks * 0.6f));
                particles.Hoguera(at, (float)FirePatch.Radius, strength, share * Mathf.Clamp(45f / Mathf.Max(1f, away), 0.25f, 1f), dt);
                if (lit >= fireLights.Length || away > 60f) continue;
                Light l = fireLights[lit++];
                l.enabled = true;
                l.transform.position = at + Vector3.up * 0.8f;
                l.intensity = 2f * strength * flicker;
            }

            HumoDeVehiculos(eye, dt);
            AnimaModerno(eye, dt);
            particles.Avanzar(dt);
            particles.Componer(eye, cam.transform.right, cam.transform.up, cam.transform.forward);
            smokeShown = Upload(smokeMesh, particles.Humo, smokeShown);
            fireShown = Upload(fireMesh, particles.Fuego, fireShown);
        }

        /// <summary>Tierra seca: la levantan quien corre cerca y los camiones en marcha. En calle empedrada o bajo techo, no.</summary>
        private void Polvo(Vector3 eye, float dt)
        {
            World world = session.Sim.World;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (!s.Alive || s.Riding >= 0 || s.Speed < 4.0 || s.Id == firstPerson) continue;
                Vector3 feet = session.PositionOf(s.Id);
                if ((feet - eye).sqrMagnitude > 2500f || world.Covered(s.X, s.Y) || world.IsStreet(world.CellAt(s.X, s.Y))) continue;
                particles.Polvareda(feet, Vector3.zero, 7f * Prefs.ParticleShare, 0.7f, dt);
            }
            for (int i = 0; i < world.Vehicles.Length; i++)
            {
                Vehicle v = world.Vehicles[i];
                Vector3 at;
                float yaw;
                if (v.Driver < 0 || v.Flying || System.Math.Abs(v.Speed) < 2.0 || !TruckAt(i, out at, out yaw) || (at - eye).sqrMagnitude > 22500f) continue;
                Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float bulto = v.Model.Tracked ? 1.5f : v.Model == VehicleModel.Truck ? 1f : v.Model == VehicleModel.Car ? 0.7f : v.Model.Engine ? 0.35f : 0.12f;
                particles.Polvareda(at - ahead * (float)v.Model.Length * 0.33f, ahead * (float)v.Speed, (5f + 2f * (float)System.Math.Abs(v.Speed)) * bulto * Prefs.ParticleShare, 0.8f + 1.4f * bulto, dt);
            }
        }

        private static int Upload(Mesh mesh, Particulas.Lote lote, int before)
        {
            if (lote.Quads == 0 && before == 0) return 0;
            mesh.vertices = lote.Vertices;
            mesh.colors = lote.Colors;
            mesh.uv = lote.Uv;
            // Asignar vértices no toca la caja que se fijó al crearla, salvo en la primera carga.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            return lote.Quads;
        }

        /// <summary>Tamaño del dibujo de cada explosión, en el orden de BlastKind desde la granada.</summary>
        private static readonly float[] Tamano = { 1.2f, 2.2f, 1.5f, 1.9f, 4.2f, 2.4f, 2.1f };

        /// <summary>Explosión de la clase que diga el núcleo, a la altura real del terreno. Solo es imagen.</summary>
        private void Blast(Vector3 ground, int kind)
        {
            if (root == null || particles == null) return;
            kind = Mathf.Clamp(kind, 0, Tamano.Length - 1);
            float scale = Tamano[kind];
            bool grande = kind != 0, aire = false;
            if (kind == BlastKind.Wreck && trucks != null)
                foreach (TruckFigure t in trucks)
                    // Derribado en vuelo: estalla donde iba, no en el suelo.
                    if (t.Posado != null && t.Vista.y > ground.y + 3f && new Vector2(t.Vista.x - ground.x, t.Vista.z - ground.z).sqrMagnitude < 100f) { ground = t.Vista; aire = true; }
            particles.Explosion(ground, scale);
            if (kind == BlastKind.Wreck) particles.Combustible(ground + Vector3.up, 1.7f);
            if (kind == BlastKind.Bomb) particles.Combustible(ground + Vector3.up * 1.5f, 2.6f);
            Destello(ground + Vector3.up * (1.2f + scale), 12f * scale, 2.6f / Mathf.Sqrt(scale), kind == BlastKind.Bomb ? 0.22f : 0.14f);
            if (grande && !aire)
            {
                // Onda que levanta el polvo del suelo alrededor.
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 6.2832f / 18f;
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    particles.Nube(ground + d * scale + Vector3.up * 0.25f, d * 9f * Mathf.Sqrt(scale), 1.1f, 0.6f * scale, 1.8f * scale, new Color(0.6f, 0.53f, 0.42f), 0.35f);
                }
            }
            // Terrones y piedras que salen en abanico, caen y se quedan un rato.
            int pieces = kind == BlastKind.Bomb ? 34 : grande ? 20 : 12;
            for (int i = 0; i < pieces && effects.Count < 280; i++)
            {
                float a = i * 6.2832f / pieces + Rand(0f, 0.4f);
                float speed = Rand(3f, 8f) * Mathf.Sqrt(scale);
                float size = Rand(0.07f, 0.17f) * (kind == BlastKind.Bomb ? 2.2f : grande ? 1.3f : 1f);
                Color tierra = kind == BlastKind.Wreck ? new Color(0.09f, 0.08f, 0.07f) : i % 3 == 0 ? new Color(0.55f, 0.52f, 0.47f) : new Color(0.38f, 0.3f, 0.22f);
                Transform piece = Part(Shapes.Cube, root.transform, ground + Vector3.up * 0.3f, new Vector3(size, size * 0.8f, size * 1.2f), Paint(tierra));
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                effects.Add(new Effect
                {
                    Item = piece.gameObject, Born = Time.time, Until = Time.time + (aire ? 3f : 6f), Fall = 14f, Floor = aire ? ground.y - 500f : ground.y,
                    Drift = new Vector3(Mathf.Cos(a) * speed, Rand(5f, 10f) * Mathf.Sqrt(scale), Mathf.Sin(a) * speed),
                    Spin = new Vector3(Rand(-500f, 500f), Rand(-500f, 500f), Rand(-500f, 500f))
                });
            }
            // La granada solo chamusca; lo demás cava su hoyo, que dibuja PonHoyos.
            if (grande) return;
            Scorch(ground + Vector3.up * 0.02f, 1.5f * scale, new Color(0.3f, 0.25f, 0.2f));
            Scorch(ground + Vector3.up * 0.035f, 0.8f * scale, new Color(0.17f, 0.15f, 0.13f));
        }

        private void Scorch(Vector3 at, float width, Color color)
        {
            Transform t = Part(Shapes.Hex, root.transform, at, new Vector3(width, 0.02f, width), Paint(color));
            t.rotation = Quaternion.Euler(0f, Rand(0f, 60f), 0f);
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scorches.Enqueue(t.gameObject);
            while (scorches.Count > 40)
            {
                GameObject old = scorches.Dequeue();
                if (old != null) Destroy(old);
            }
        }
    }
}
