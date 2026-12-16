using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Menú, marcador, minimapa y avisos de combate. Interfaz provisional.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private sealed class Notice
        {
            public string Text;
            public Color Color;
            public float Until;
        }

        private static readonly string[] SideName = { "Azul", "Rojo" };
        private static readonly Color Shade = new Color(0f, 0f, 0f, 0.45f);
        private GameSession session;
        private CameraRig rig;
        private PlayerInput input;
        private readonly List<Notice> notices = new List<Notice>();
        private List<Scenario> scenarios;
        private int chosen;
        private string seed = "8";
        private bool diagnosis;
        private float hitUntil;
        private bool hitKilled;
        private float hurtUntil;
        private Vector3 hurtFrom;
        private string shownMessage = "";
        private float messageUntil;
        private GUIStyle title;
        private GUIStyle text;
        private GUIStyle small;
        private GUIStyle button;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            input = GetComponent<PlayerInput>();
            session.Happened += OnEvent;
            session.BattleStarted += notices.Clear;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) diagnosis = !diagnosis;
            if (session.Message != shownMessage)
            {
                shownMessage = session.Message;
                messageUntil = Time.unscaledTime + 4f;
            }
        }

        private void OnEvent(GameEvent e)
        {
            int me = rig.Subject();
            if (e.Type == GameEvent.Hit)
            {
                if (e.B == me)
                {
                    hitUntil = Time.time + 0.2f;
                    hitKilled = false;
                }
                if (e.A == me)
                {
                    Soldier shooter = session.Sim.Soldiers[e.B];
                    hurtFrom = session.ToWorld(shooter.X, shooter.Y);
                    hurtUntil = Time.time + 1.2f;
                }
            }
            else if (e.Type == GameEvent.Death)
            {
                Soldier dead = session.Sim.Soldiers[e.A];
                if (e.B == me)
                {
                    hitUntil = Time.time + 0.5f;
                    hitKilled = true;
                }
                // Solo se anuncia lo propio y lo de la escuadra: el resto no se sabe.
                if (e.B == me) Tell("Has abatido a un enemigo", Color.white);
                else if (e.A == me) Tell("Has caído", new Color(1f, 0.5f, 0.4f));
                else if (me >= 0 && dead.SquadIndex == session.Sim.Soldiers[me].SquadIndex && dead.Side == session.Sim.Soldiers[me].Side) Tell("Ha caído un compañero de tu escuadra", new Color(1f, 0.75f, 0.5f));
            }
            else if (e.Type == GameEvent.SectorChange)
            {
                Sector s = session.Sim.World.Sectors[e.A];
                Tell(s.Owner < 0 ? "Sector " + s.Name + " en disputa" : SideName[s.Owner] + " toma el sector " + s.Name, s.Owner < 0 ? Color.white : BattlefieldView.SideColor[s.Owner]);
            }
            else if (e.Type == GameEvent.PhaseChange)
            {
                Tell("El frente avanza. Fase " + (e.A + 1), Color.white);
            }
        }

        private void Tell(string what, Color color)
        {
            notices.Add(new Notice { Text = what, Color = color, Until = Time.time + 6f });
            if (notices.Count > 5) notices.RemoveAt(0);
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
                text = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                small = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = false };
                button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            }
            if (session.Sim == null)
            {
                Menu(width, height);
            }
            else
            {
                Score(width);
                Markers(scale);
                Fighter(width, height);
                Map(width, height);
                News(width);
                if (session.Paused || session.Sim.Finished) Panel(width, height);
            }
            if (Time.unscaledTime < messageUntil && !string.IsNullOrEmpty(shownMessage)) Line(new Rect(width / 2f - 300f, height - 40f, 600f, 30f), shownMessage, Color.yellow);
        }

        // ---- menú ----------------------------------------------------------

        private void Menu(float width, float height)
        {
            if (scenarios == null) scenarios = session.ListScenarios();
            GUILayout.BeginArea(new Rect(width / 2f - 240f, height / 2f - 280f, 480f, 560f), GUI.skin.box);
            GUILayout.Label("Frente 1936", title);
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (GUILayout.Button((i == chosen ? "▶ " : "") + scenarios[i].Name, button, GUILayout.Height(38f))) chosen = i;
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Semilla", text, GUILayout.Width(90f));
            seed = GUILayout.TextField(seed, 9, GUILayout.Height(30f));
            GUILayout.EndHorizontal();
            GUILayout.Space(10f);
            bool offensive = chosen < scenarios.Count && scenarios[chosen].Config.Offensive;
            int attacker = offensive ? scenarios[chosen].Config.Attacker : -1;
            if (GUILayout.Button("Jugar con el bando azul" + Duty(attacker, 0), button, GUILayout.Height(42f))) Begin(0);
            if (GUILayout.Button("Jugar con el bando rojo" + Duty(attacker, 1), button, GUILayout.Height(42f))) Begin(1);
            if (GUILayout.Button("Observar", button, GUILayout.Height(42f))) Begin(-1);
            if (GameSession.HasSave() && GUILayout.Button("Cargar la batalla guardada", button, GUILayout.Height(42f))) session.LoadBattle();
            if (GUILayout.Button("Sensibilidad del ratón: " + rig.Sensitivity.ToString("0.00"), button, GUILayout.Height(34f))) rig.ChangeSensitivity();
            if (GUILayout.Button("Salir", button, GUILayout.Height(34f))) Application.Quit();
            GUILayout.EndArea();
        }

        private static string Duty(int attacker, int side)
        {
            return attacker < 0 ? "" : attacker == side ? " (ataca)" : " (defiende)";
        }

        private void Begin(int side)
        {
            if (chosen >= scenarios.Count) return;
            long value;
            if (!long.TryParse(seed, out value)) value = 1;
            session.TimeScale = 1f;
            scenarios[chosen].Config.Seed = value;
            session.StartBattle(scenarios[chosen], side);
        }

        // ---- marcador ------------------------------------------------------

        private void Score(float width)
        {
            Simulation sim = session.Sim;
            Fill(new Rect(width / 2f - 300f, 8f, 600f, 62f), Shade);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? width / 2f - 288f : width / 2f + 138f;
                Line(new Rect(x, 12f, 160f, 54f), SideName[side] + ": " + sim.AliveCount(side) + " en pie\nRefuerzos " + sim.Reinforcements[side], BattlefieldView.SideColor[side]);
            }
            string middle;
            if (sim.Offensive != null)
            {
                OffensiveRule rule = sim.Offensive;
                int left = (rule.Deadline - sim.Tick) / Simulation.TicksPerSecond;
                string clock = left < 0 ? "prórroga" : left / 60 + ":" + (left % 60).ToString("00");
                middle = "Fase " + (rule.Current + 1) + " de " + rule.Phases.Length + "   " + clock + "\n";
            }
            else
            {
                int gone = sim.Tick / Simulation.TicksPerSecond;
                middle = gone / 60 + ":" + (gone % 60).ToString("00") + "\n";
            }
            foreach (Sector s in sim.World.Sectors)
            {
                if (s.Active) middle += s.Name + " " + (int)(System.Math.Abs(s.Control) * 100.0) + " %   ";
            }
            Line(new Rect(width / 2f - 120f, 12f, 250f, 54f), middle, Color.white);
        }

        /// <summary>Nombre y distancia de cada objetivo sobre el terreno.</summary>
        private void Markers(float scale)
        {
            int subject = rig.Subject();
            foreach (Sector s in session.Sim.World.Sectors)
            {
                if (!s.Active) continue;
                Vector3 at = session.ToWorld(s.X, s.Y) + Vector3.up * 9f;
                Vector3 p = rig.OnScreen(at);
                if (p.z < 0f) continue;
                string label = s.Name;
                if (subject >= 0) label += " " + (int)Vector3.Distance(session.PositionOf(subject), at) + " m";
                Small(new Rect(p.x / scale - 30f, p.y / scale - 12f, 120f, 24f), label, s.Owner < 0 ? Color.white : BattlefieldView.SideColor[s.Owner] * 1.4f);
            }
        }

        private void Fighter(float width, float height)
        {
            Simulation sim = session.Sim;
            int subject = rig.Subject();
            if (rig.Mode == ViewMode.Free || subject < 0)
            {
                string help = session.Seat == null
                    ? "Tab: seguir a un soldado · F: cámara libre · V: primera o tercera persona · F1: motivo de la IA · Esc: pausa"
                    : "F: volver al combate · WASD, Q y E: volar · Esc: pausa";
                Small(new Rect(12f, 76f, width - 24f, 24f), help, new Color(1f, 1f, 1f, 0.8f));
                return;
            }
            Soldier me = sim.Soldiers[subject];
            Fill(new Rect(12f, height - 82f, 330f, 70f), Shade);
            Bar(24f, height - 72f, "Salud", (float)me.Health / 100f, new Color(0.45f, 0.75f, 0.4f));
            Bar(24f, height - 52f, "Ánimo", (float)me.Morale, new Color(0.85f, 0.75f, 0.35f));
            Bar(24f, height - 32f, me.Winded ? "Sin aliento" : "Aliento", 1f - (float)me.Fatigue, new Color(0.45f, 0.65f, 0.85f));
            Fill(new Rect(width - 210f, height - 82f, 198f, 70f), Shade);
            string ammo = me.ReloadUntil > 0 ? "Recargando" : me.Rounds + " / " + me.MagazineSize();
            Line(new Rect(width - 198f, height - 78f, 190f, 60f), ammo + "\n" + (me.Role == Role.Support ? "Arma de apoyo" : me.Role == Role.Leader ? "Fusil, jefe" : "Fusil"), Color.white);

            float x = width / 2f;
            float y = height / 2f;
            bool mine = me.ControllerId == GameSession.PlayerId;
            if (mine && !(rig.Aiming && rig.Mode == ViewMode.FirstPerson))
            {
                // La mira se abre con la dispersión real del arma.
                float gap = 5f + 26f * (float)(1.0 - me.Steady) + 30f * (float)me.Suppression + (me.Speed > 0.5 ? 12f : 0f);
                Fill(new Rect(x - gap - 9f, y - 1f, 9f, 2f), Color.white);
                Fill(new Rect(x + gap, y - 1f, 9f, 2f), Color.white);
                Fill(new Rect(x - 1f, y - gap - 9f, 2f, 9f), Color.white);
                Fill(new Rect(x - 1f, y + gap, 2f, 9f), Color.white);
            }
            if (Time.time < hitUntil) Line(new Rect(x - 7f, y - 15f, 30f, 30f), "×", hitKilled ? new Color(1f, 0.35f, 0.25f) : Color.white);
            if (Time.time < hurtUntil) Hurt(subject, x, y);
            if (me.Suppression > 0.15)
            {
                // Bajo fuego, los bordes se oscurecen.
                Color dark = new Color(0f, 0f, 0f, (float)me.Suppression * 0.4f);
                Fill(new Rect(0f, 0f, width, height * 0.08f), dark);
                Fill(new Rect(0f, height * 0.92f, width, height * 0.08f), dark);
                Fill(new Rect(0f, 0f, width * 0.06f, height), dark);
                Fill(new Rect(width * 0.94f, 0f, width * 0.06f, height), dark);
            }
            if (diagnosis && !mine) Small(new Rect(24f, height - 112f, 600f, 24f), "IA: " + me.Mind.Reason, Color.yellow);
            if (mine && sim.Tick < 400) Small(new Rect(12f, 76f, width - 24f, 24f), "WASD · Botón derecho: apuntar · R: recargar · Mayús: correr · C: agacharse · Tab: otro soldado · V: cámara · F: observar · F5 y F9: guardar y cargar", new Color(1f, 1f, 1f, 0.8f));
        }

        /// <summary>Marca de qué lado llegó el disparo.</summary>
        private void Hurt(int subject, float x, float y)
        {
            Vector3 d = hurtFrom - session.PositionOf(subject);
            float angle = Mathf.Atan2(d.x, d.z) - rig.Yaw * Mathf.PI / 180f;
            float px = x + Mathf.Sin(angle) * 120f;
            float py = y - Mathf.Cos(angle) * 120f;
            Fill(new Rect(px - 9f, py - 9f, 18f, 18f), new Color(0.9f, 0.15f, 0.1f, 0.8f));
        }

        // ---- minimapa ------------------------------------------------------

        private void Map(float width, float height)
        {
            World world = session.Sim.World;
            float scale = 260f / (float)world.Width;
            float left = width - 272f;
            float top = 80f;
            Fill(new Rect(left, top, 260f, (float)world.Height * scale), Shade);
            foreach (Obstacle o in world.Obstacles)
            {
                Fill(new Rect(left + (float)o.X0 * scale, top + (float)o.Y0 * scale, Mathf.Max(1.5f, (float)(o.X1 - o.X0) * scale), Mathf.Max(1.5f, (float)(o.Y1 - o.Y0) * scale)), new Color(0.8f, 0.75f, 0.65f, o.Tall ? 0.9f : 0.5f));
            }
            foreach (Sector s in world.Sectors)
            {
                if (!s.Active) continue;
                float r = (float)s.Radius * scale;
                Color c = s.Owner < 0 ? Color.white : BattlefieldView.SideColor[s.Owner];
                c.a = 0.35f;
                Fill(new Rect(left + (float)s.X * scale - r, top + (float)s.Y * scale - r, r * 2f, r * 2f), c);
            }
            int subject = rig.Subject();
            bool spectator = session.Seat == null;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (!s.Alive || (!spectator && s.Side != session.Seat.Side)) continue;
                Dot(left + (float)s.X * scale, top + (float)s.Y * scale, s.Id == subject ? 6f : 3f, s.Id == subject ? Color.yellow : BattlefieldView.SideColor[s.Side] * 1.3f);
            }
            if (spectator || subject < 0) return;
            // Del adversario, solo lo que tu soldado ha visto u oído.
            Knowledge know = session.Sim.Soldiers[subject].Knowledge;
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (s.Side == session.Seat.Side || know.Tick[s.Id] < 0 || know.Confidence[s.Id] < 0.2) continue;
                Color c = BattlefieldView.SideColor[s.Side] * 1.3f;
                c.a = (float)know.Confidence[s.Id];
                Dot(left + (float)know.X[s.Id] * scale, top + (float)know.Y[s.Id] * scale, 4f, c);
            }
        }

        private void News(float width)
        {
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                if (Time.time > notices[i].Until) notices.RemoveAt(i);
            }
            for (int i = 0; i < notices.Count; i++) Small(new Rect(14f, 108f + i * 22f, 420f, 24f), notices[i].Text, notices[i].Color);
        }

        private void Panel(float width, float height)
        {
            Simulation sim = session.Sim;
            GUILayout.BeginArea(new Rect(width / 2f - 210f, height / 2f - 200f, 420f, 400f), GUI.skin.box);
            if (sim.Finished)
            {
                GUILayout.Label(sim.Winner < 0 ? "Empate" : "Gana el bando " + SideName[sim.Winner].ToLower(), title);
                int seconds = sim.Tick / Simulation.TicksPerSecond;
                GUILayout.Label("Motivo: " + sim.EndReason + ". Duración: " + seconds / 60 + " min " + seconds % 60 + " s.", text);
                if (GUILayout.Button("Repetir con la misma semilla", button, GUILayout.Height(42f))) session.StartBattle(session.Scenario, session.Seat == null ? -1 : session.Seat.Side);
            }
            else
            {
                GUILayout.Label("Pausa", title);
                if (GUILayout.Button("Continuar", button, GUILayout.Height(42f))) input.Resume();
                if (GUILayout.Button("Guardar (F5)", button, GUILayout.Height(38f))) session.SaveBattle();
                if (GameSession.HasSave() && GUILayout.Button("Cargar (F9)", button, GUILayout.Height(38f))) session.LoadBattle();
                if (GUILayout.Button("Velocidad: " + session.TimeScale + "×", button, GUILayout.Height(38f))) session.TimeScale = session.TimeScale >= 4f ? 1f : session.TimeScale * 2f;
                if (GUILayout.Button("Sensibilidad: " + rig.Sensitivity.ToString("0.00"), button, GUILayout.Height(38f))) rig.ChangeSensitivity();
            }
            if (GUILayout.Button("Volver al menú", button, GUILayout.Height(42f))) session.EndBattle();
            GUILayout.EndArea();
        }

        // ---- piezas --------------------------------------------------------

        private void Bar(float x, float y, string label, float value, Color color)
        {
            Small(new Rect(x, y - 4f, 100f, 22f), label, Color.white);
            Fill(new Rect(x + 92f, y + 1f, 200f, 10f), Shade);
            Fill(new Rect(x + 92f, y + 1f, 200f * Mathf.Clamp(value, 0f, 1f), 10f), color);
        }

        private static void Dot(float x, float y, float size, Color color)
        {
            Fill(new Rect(x - size / 2f, y - size / 2f, size, size), color);
        }

        private static void Fill(Rect area, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = before;
        }

        private void Line(Rect area, string content, Color color)
        {
            Write(area, content, color, text);
        }

        private void Small(Rect area, string content, Color color)
        {
            Write(area, content, color, small);
        }

        private static void Write(Rect area, string content, Color color, GUIStyle style)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.Label(area, content, style);
            GUI.color = before;
        }
    }
}
