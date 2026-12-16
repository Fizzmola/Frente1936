using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Dibuja el estado del núcleo con geometría provisional. Solo lee.</summary>
    public sealed class BattlefieldView : MonoBehaviour
    {
        private sealed class Figure
        {
            public GameObject Root;
            public Transform Body;
            public Transform LegLeft;
            public Transform LegRight;
            public float Stride;
        }

        private sealed class Tracer
        {
            public GameObject Line;
            public float Until;
        }

        public static readonly Color[] SideColor = { new Color(0.25f, 0.45f, 0.75f), new Color(0.75f, 0.28f, 0.2f) };
        private static readonly Color Neutral = new Color(0.9f, 0.87f, 0.78f);

        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        private readonly List<Tracer> tracers = new List<Tracer>();
        private GameSession session;
        private GameObject root;
        private Figure[] figures;
        private Renderer[] flags;
        private readonly List<GameObject> fallen = new List<GameObject>();
        private static readonly Color Inactive = new Color(0.45f, 0.45f, 0.45f);
        private bool listening;

        public void Build(GameSession owner)
        {
            session = owner;
            Clear();
            root = new GameObject("Campo de pruebas");
            if (!listening) session.Happened += OnEvent;
            listening = true;
            World world = session.Sim.World;
            float w = (float)world.Width;
            float h = (float)world.Height;

            GameObject sun = new GameObject("Sol");
            sun.transform.SetParent(root.transform);
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.84f);
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.78f, 0.78f, 0.74f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 320f;

            Box(root.transform, new Vector3(w / 2f, -0.5f, h / 2f), new Vector3(w + 200f, 1f, h + 200f), new Color(0.62f, 0.5f, 0.33f));
            foreach (Obstacle o in world.Obstacles)
            {
                float height = o.Tall ? 3.2f : 1.05f;
                Vector3 center = session.ToWorld((o.X0 + o.X1) / 2.0, (o.Y0 + o.Y1) / 2.0) + Vector3.up * height / 2f;
                Vector3 size = new Vector3((float)(o.X1 - o.X0), height, (float)(o.Y1 - o.Y0));
                Box(root.transform, center, size, o.Tall ? new Color(0.5f, 0.38f, 0.28f) : new Color(0.72f, 0.63f, 0.47f));
            }

            flags = new Renderer[world.Sectors.Length];
            for (int i = 0; i < flags.Length; i++)
            {
                Sector s = world.Sectors[i];
                Vector3 at = session.ToWorld(s.X, s.Y);
                Box(root.transform, at + Vector3.up * 4f, new Vector3(0.15f, 8f, 0.15f), new Color(0.3f, 0.22f, 0.16f));
                flags[i] = Box(root.transform, at + new Vector3(1.3f, 7.1f, 0f), new Vector3(2.4f, 1.5f, 0.08f), Neutral);
                Border(at, (float)s.Radius);
            }

            figures = new Figure[session.Sim.Soldiers.Length];
            foreach (Soldier s in session.Sim.Soldiers) figures[s.Id] = CreateFigure(s);
        }

        public void Clear()
        {
            if (root != null) Destroy(root);
            root = null;
            figures = null;
            tracers.Clear();
            fallen.Clear();
        }

        private Material Paint(Color color, Renderer sample)
        {
            Material m;
            if (!materials.TryGetValue(color, out m))
            {
                // Se parte del material de la propia primitiva: siempre existe, también en la build.
                m = new Material(sample.sharedMaterial);
                m.color = color;
                m.enableInstancing = true;
                materials[color] = m;
            }
            return m;
        }

        private Renderer Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            // Las colisiones son del núcleo.
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Renderer r = part.GetComponent<Renderer>();
            r.sharedMaterial = Paint(color, r);
            return r;
        }

        public Renderer Box(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            return Part(PrimitiveType.Cube, parent, position, scale, color);
        }

        private void Border(Vector3 center, float radius)
        {
            const int marks = 28;
            for (int i = 0; i < marks; i++)
            {
                float a = i * Mathf.PI * 2f / marks;
                Vector3 at = center + new Vector3(Mathf.Cos(a) * radius, 0.06f, Mathf.Sin(a) * radius);
                Box(root.transform, at, new Vector3(0.5f, 0.12f, 0.5f), Neutral);
            }
        }

        private Figure CreateFigure(Soldier s)
        {
            Figure f = new Figure();
            f.Root = new GameObject("Soldado " + s.Id);
            f.Root.transform.SetParent(root.transform);
            Color cloth = SideColor[s.Side];
            Color dark = cloth * 0.6f;
            dark.a = 1f;
            Color skin = new Color(0.82f, 0.62f, 0.48f);
            Color wood = new Color(0.33f, 0.2f, 0.12f);
            f.LegLeft = Box(f.Root.transform, new Vector3(-0.11f, 0.42f, 0f), new Vector3(0.16f, 0.84f, 0.2f), dark).transform;
            f.LegRight = Box(f.Root.transform, new Vector3(0.11f, 0.42f, 0f), new Vector3(0.16f, 0.84f, 0.2f), dark).transform;
            GameObject body = new GameObject("Cuerpo");
            body.transform.SetParent(f.Root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.84f, 0f);
            f.Body = body.transform;
            Box(f.Body, new Vector3(0f, 0.3f, 0f), new Vector3(0.42f, 0.6f, 0.24f), cloth);
            Box(f.Body, new Vector3(-0.27f, 0.3f, 0.12f), new Vector3(0.12f, 0.5f, 0.16f), cloth);
            Box(f.Body, new Vector3(0.27f, 0.3f, 0.12f), new Vector3(0.12f, 0.5f, 0.16f), cloth);
            Part(PrimitiveType.Sphere, f.Body, new Vector3(0f, 0.75f, 0f), new Vector3(0.23f, 0.27f, 0.25f), skin);
            Part(PrimitiveType.Sphere, f.Body, new Vector3(0f, 0.82f, 0f), new Vector3(0.3f, 0.2f, 0.32f), s.Role == Role.Leader ? Neutral : dark);
            Box(f.Body, new Vector3(0.12f, 0.36f, 0.4f), new Vector3(0.05f, 0.07f, s.Kind == 1 ? 1.15f : s.Kind == 2 ? 0.6f : 0.95f), wood);
            return f;
        }

        private void LateUpdate()
        {
            if (figures == null || session.Sim == null) return;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                Figure f = figures[s.Id];
                if (f.Root.activeSelf != s.Alive) f.Root.SetActive(s.Alive);
                if (!s.Alive) continue;
                f.Root.transform.position = session.PositionOf(s.Id);
                Vector3 look = new Vector3((float)s.LookX, 0f, -(float)s.LookY);
                if (look.sqrMagnitude > 0.001f)
                {
                    f.Root.transform.rotation = Quaternion.Slerp(f.Root.transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 14f);
                }
                f.Stride += (float)s.Speed * Time.deltaTime * 2.2f;
                float swing = s.Speed > 0.3 ? Mathf.Sin(f.Stride) * 32f : 0f;
                f.LegLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
                f.LegRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                float height = Mathf.Lerp(f.Root.transform.localScale.y, s.Crouched ? 0.66f : 1f, Time.deltaTime * 10f);
                f.Root.transform.localScale = new Vector3(1f, height, 1f);
            }
            for (int i = 0; i < flags.Length; i++)
            {
                Sector s = session.Sim.World.Sectors[i];
                flags[i].sharedMaterial = Paint(!s.Active ? Inactive : s.Owner < 0 ? Neutral : SideColor[s.Owner], flags[i]);
            }
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                if (Time.time < tracers[i].Until) continue;
                Destroy(tracers[i].Line);
                tracers.RemoveAt(i);
            }
        }

        private void OnEvent(GameEvent e)
        {
            if (root == null) return;
            if (e.Type == GameEvent.Shot) ShowShot(e);
            if (e.Type == GameEvent.Death) ShowFallen(e);
        }

        private void ShowShot(GameEvent e)
        {
            if (tracers.Count > 90) return;
            Soldier shooter = session.Sim.Soldiers[e.A];
            Vector3 from = session.ToWorld(shooter.X, shooter.Y) + Vector3.up * (shooter.Crouched ? 0.8f : 1.35f);
            Vector3 to = session.ToWorld(e.X, e.Y) + Vector3.up * 1.1f;
            float length = Vector3.Distance(from, to);
            if (length < 2f) return;
            Vector3 direction = (to - from).normalized;
            Quaternion facing = Quaternion.LookRotation(direction);
            Flash(from + direction * (length + 1f) * 0.5f, new Vector3(0.025f, 0.025f, length - 1f), facing, new Color(1f, 0.93f, 0.6f), 0.05f);
            Flash(from + direction * 0.95f, new Vector3(0.16f, 0.16f, 0.3f), facing, new Color(1f, 0.8f, 0.35f), 0.05f);
            // Polvo donde termina la bala.
            Flash(to, new Vector3(0.25f, 0.25f, 0.25f), facing, new Color(0.75f, 0.66f, 0.5f), 0.18f);
        }

        private void Flash(Vector3 position, Vector3 size, Quaternion rotation, Color color, float seconds)
        {
            Renderer r = Box(root.transform, position, size, color);
            r.transform.rotation = rotation;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracers.Add(new Tracer { Line = r.gameObject, Until = Time.time + seconds });
        }

        /// <summary>Deja una figura tendida. Se retiran las más antiguas.</summary>
        private void ShowFallen(GameEvent e)
        {
            Soldier s = session.Sim.Soldiers[e.A];
            Color cloth = SideColor[s.Side] * 0.75f;
            cloth.a = 1f;
            GameObject body = new GameObject("Caído");
            body.transform.SetParent(root.transform);
            body.transform.position = session.ToWorld(e.X, e.Y);
            body.transform.rotation = Quaternion.Euler(0f, e.A * 67f, 0f);
            Box(body.transform, new Vector3(0f, 0.13f, 0.1f), new Vector3(0.44f, 0.24f, 0.62f), cloth);
            Box(body.transform, new Vector3(0f, 0.1f, -0.6f), new Vector3(0.36f, 0.18f, 0.8f), cloth);
            Box(body.transform, new Vector3(0f, 0.12f, 0.55f), new Vector3(0.24f, 0.22f, 0.26f), new Color(0.82f, 0.62f, 0.48f));
            fallen.Add(body);
            if (fallen.Count <= 40) return;
            Destroy(fallen[0]);
            fallen.RemoveAt(0);
        }

        public void HideForFirstPerson(int soldierId)
        {
            if (figures == null) return;
            for (int i = 0; i < figures.Length; i++)
            {
                bool hide = i == soldierId;
                foreach (Renderer r in figures[i].Root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.enabled == hide) r.enabled = !hide;
                }
            }
        }
    }
}
