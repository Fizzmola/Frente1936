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
        private const float GrenadeBlast = 1.2f;
        private const float ShellBlast = 2.2f;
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
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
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
            Camera cam = CamaraFoto != null ? CamaraFoto : Camera.main;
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
                // El cañón recalentado humea hasta que se puede volver a disparar.
                if (s.Overheated && s.Slot == 0 && Rand(0f, 1f) < dt * 14f)
                    particles.Hilo(s.Id == firstPerson && held != null && held.Visible ? held.MuzzleWorld : MuzzleOf(s), 0.05f);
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
                if (v.Wrecked || v.Driver < 0 || System.Math.Abs(v.Speed) < 2.0 || !TruckAt(i, out at, out yaw) || (at - eye).sqrMagnitude > 22500f) continue;
                Vector3 ahead = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                particles.Polvareda(at - ahead * 2f, ahead * (float)v.Speed, (5f + 2f * (float)System.Math.Abs(v.Speed)) * Prefs.ParticleShare, 2.2f, dt);
            }
        }

        private static int Upload(Mesh mesh, Particulas.Lote lote, int before)
        {
            if (lote.Quads == 0 && before == 0) return 0;
            mesh.vertices = lote.Vertices;
            mesh.colors = lote.Colors;
            mesh.uv = lote.Uv;
            // Asignar vértices no toca la caja que se fijó al crearla, salvo en la primera carga.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
            return lote.Quads;
        }

        /// <summary>Explosión de granada o de proyectil de mortero, a la altura real del terreno. Solo es imagen.</summary>
        private void Blast(Vector3 ground, bool shell)
        {
            if (root == null || particles == null) return;
            float scale = shell ? ShellBlast : GrenadeBlast;
            particles.Explosion(ground, scale);
            GameObject flash = new GameObject("Destello");
            flash.transform.SetParent(root.transform, false);
            flash.transform.position = ground + Vector3.up * 1.2f;
            Light light = flash.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.35f);
            light.range = 17f * scale;
            light.intensity = 2.4f;
            effects.Add(new Effect { Item = flash, Born = Time.time, Until = Time.time + 0.16f });
            // Terrones y piedras que salen en abanico, caen y se quedan un rato.
            int pieces = shell ? 20 : 12;
            for (int i = 0; i < pieces && effects.Count < 280; i++)
            {
                float a = i * 6.2832f / pieces + Rand(0f, 0.4f);
                float speed = Rand(3f, 8f) * Mathf.Sqrt(scale);
                float size = Rand(0.07f, 0.17f) * (shell ? 1.3f : 1f);
                Transform piece = Part(Shapes.Cube, root.transform, ground + Vector3.up * 0.3f, new Vector3(size, size * 0.8f, size * 1.2f), Paint(i % 3 == 0 ? new Color(0.55f, 0.52f, 0.47f) : new Color(0.38f, 0.3f, 0.22f)));
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                effects.Add(new Effect
                {
                    Item = piece.gameObject, Born = Time.time, Until = Time.time + 6f, Fall = 14f, Floor = ground.y,
                    Drift = new Vector3(Mathf.Cos(a) * speed, Rand(5f, 10f) * Mathf.Sqrt(scale), Mathf.Sin(a) * speed),
                    Spin = new Vector3(Rand(-500f, 500f), Rand(-500f, 500f), Rand(-500f, 500f))
                });
            }
            // Tierra quemada: dos manchas planas que se retiran cuando hay muchas.
            Scorch(ground + Vector3.up * 0.02f, 1.5f * scale, new Color(0.3f, 0.25f, 0.2f));
            Scorch(ground + Vector3.up * 0.035f, 0.8f * scale, new Color(0.17f, 0.15f, 0.13f));
            if (shell) Estrago(ground);
        }

        /// <summary>Lo que deja un proyectil: el labio de tierra del embudo y, si hay un muro al lado, un desconchón grande con cascotes al pie.</summary>
        private void Estrago(Vector3 ground)
        {
            if (Prefs.Particles == 0) return;
            World world = session.Sim.World;
            GameObject heap = new GameObject("Embudo");
            heap.transform.SetParent(root.transform, false);
            Material earth = Paint(new Color(0.33f, 0.27f, 0.2f)), stone = Paint(new Color(0.56f, 0.51f, 0.44f));
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * 6.2832f + Rand(-0.2f, 0.2f), d = Rand(1.25f, 1.75f), size = Rand(0.35f, 0.75f);
                Vector3 at = ground + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                if (at.x < 1f || at.z < 1f || at.x > world.Width - 1f || at.z > world.Height - 1f || world.Covered(at.x, world.Height - at.z)) continue;
                Transform t = Part(Shapes.Ico, heap.transform, session.ToWorld(at.x, world.Height - at.z), new Vector3(size, size * 0.38f, size), earth);
                t.rotation = Quaternion.Euler(Rand(-12f, 12f), Rand(0f, 360f), 0f);
            }
            int walls = 0;
            for (int i = 0; i < 8 && walls < 2; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector3 way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), normal;
                for (float d = 0.8f; d < 4.2f; d += 0.3f)
                {
                    Vector3 p = ground + way * d;
                    double x = p.x, y = world.Height - p.z;
                    if (x < 1.0 || y < 1.0 || x > world.Width - 1.0 || y > world.Height - 1.0) break;
                    if (!world.Covered(x + way.x * 0.5, y - way.z * 0.5)) continue;
                    if (!WallAt(world, x, y, way, out normal)) break;
                    walls++;
                    float big = Mathf.Lerp(1.7f, 0.8f, d / 4.2f);
                    Quaternion turn = Quaternion.LookRotation(normal) * Quaternion.Euler(90f, 0f, 0f);
                    Vector3 hit = session.ToWorld(x, y) + Vector3.up * Rand(1f, 1.6f);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 slip = turn * new Vector3(Rand(-0.4f, 0.4f), 0f, Rand(-0.4f, 0.4f)) * big;
                        Part(Shapes.Hex, heap.transform, hit + slip + normal * (0.012f + k * 0.004f), new Vector3(big * Rand(0.5f, 0.9f), 0.006f, big * Rand(0.4f, 0.8f)), k == 3 ? Paint(new Color(0.24f, 0.21f, 0.18f)) : stone).rotation = turn * Quaternion.Euler(0f, Rand(0f, 360f), 0f);
                    }
                    for (int k = 0; k < 9; k++)
                    {
                        Vector3 side = Vector3.Cross(Vector3.up, normal);
                        Vector3 foot = hit + normal * Rand(0.15f, 0.9f) + side * Rand(-1f, 1f);
                        float size = Rand(0.1f, 0.3f);
                        Part(Shapes.Cube, heap.transform, session.ToWorld(foot.x, world.Height - foot.z) + Vector3.up * size * 0.3f, new Vector3(size, size * 0.7f, size * 1.2f), stone).rotation = Quaternion.Euler(Rand(-30f, 30f), Rand(0f, 360f), Rand(-30f, 30f));
                    }
                    break;
                }
            }
            foreach (Renderer r in heap.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            scorches.Enqueue(heap);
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
