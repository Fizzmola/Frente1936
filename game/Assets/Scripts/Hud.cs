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

        private static readonly string[] ClassName = { "Fusilero", "Apoyo", "Asalto" };
        private static readonly int[] Sizes = { 10, 20, 32, 50, 100 };
        private string[] SideName { get { return session.Scenario.Config.SideNames; } }
        private int size;
        private int supply = 100;
        private int side;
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
        private GUIStyle smallButton;
        private Vector2 scroll;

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
            else if (e.Type == GameEvent.Secured)
            {
                Tell("Sector " + session.Sim.World.Sectors[e.A].Name + " asegurado", Color.white);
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
                smallButton = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            }
            if (session.Sim == null)
            {
                Menu(width, height);
            }
            else
            {
                Score(width);
                Markers(scale);
                if (diagnosis) Thoughts(scale);
                Fighter(width, height);
                Map(width, height);
                News(width);
                if (session.Paused || session.Sim.Finished) Panel(width, height);
                else if (input.Deploying && session.Seat != null) Deployment(width, height);
            }
            if (Time.unscaledTime < messageUntil && !string.IsNullOrEmpty(shownMessage)) Line(new Rect(width / 2f - 300f, height - 40f, 600f, 30f), shownMessage, Color.yellow);
        }

        // ---- menú ----------------------------------------------------------

        private void Menu(float width, float height)
        {
            if (scenarios == null)
            {
                scenarios = session.ListScenarios();
                for (int i = 0; i < scenarios.Count; i++)
                {
                    if (scenarios[i].Name.StartsWith("Frente")) chosen = i;
                }
            }
            GUILayout.BeginArea(new Rect(width / 2f - 400f, height / 2f - 300f, 800f, 600f), GUI.skin.box);
            GUILayout.Label("Frente 1936", title);
            if (scenarios.Count == 0)
            {
                GUILayout.Label("No hay escenarios válidos. " + session.Message, text);
                if (GUILayout.Button("Salir", button, GUILayout.Height(34f))) Application.Quit();
                GUILayout.EndArea();
                return;
            }
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(380f));
            GUILayout.Label("Batalla", text);
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (GUILayout.Button((i == chosen ? "▶ " : "") + scenarios[i].Name, button, GUILayout.Height(36f)))
                {
                    chosen = i;
                    size = 0;
                }
            }
            GUILayout.EndVertical();
            GUILayout.Space(16f);
            GUILayout.BeginVertical(GUILayout.Width(380f));
            MatchConfig config = scenarios[chosen].Config;
            GUILayout.Label("Configuración", text);
            if (Option("Bando: " + (side < 0 ? "observar" : config.SideNames[side] + Duty(config, side)))) side = side == 1 ? -1 : side + 1;
            if (side >= 0)
            {
                if (Option("Clase: " + (session.WantedKind < 0 ? "cualquiera" : ClassName[session.WantedKind]))) session.WantedKind = session.WantedKind == 2 ? -1 : session.WantedKind + 1;
                int squads = ((size == 0 ? config.Size0 : size) + 5) / 6;
                if (session.WantedSquad >= squads) session.WantedSquad = -1;
                if (Option("Escuadra: " + (session.WantedSquad < 0 ? "cualquiera" : (session.WantedSquad + 1).ToString()))) session.WantedSquad = session.WantedSquad == squads - 1 ? -1 : session.WantedSquad + 1;
            }
            if (Option("Tamaño: " + (size == 0 ? "el del escenario" : size + " contra " + size + (size > 32 ? " (experimental)" : "")))) size = NextSize();
            if (Option("Refuerzos: " + supply + " %")) supply = supply >= 200 ? 50 : supply + 50;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Semilla", text, GUILayout.Width(90f));
            seed = GUILayout.TextField(seed, 9, GUILayout.Height(30f));
            if (GUILayout.Button("Al azar", button, GUILayout.Width(110f), GUILayout.Height(30f))) seed = new System.Random().Next(1, 999999).ToString();
            GUILayout.EndHorizontal();
            GUILayout.Space(12f);
            if (GUILayout.Button(side < 0 ? "Observar la batalla" : "Combatir", button, GUILayout.Height(52f))) Begin();
            if (GameSession.HasSave() && Option("Cargar la batalla guardada")) session.LoadBattle();
            if (Option("Sensibilidad del ratón: " + rig.Sensitivity.ToString("0.00"))) rig.ChangeSensitivity();
            if (Option("Volumen: " + (int)(AudioListener.volume * 100f + 0.5f) + " %")) AudioListener.volume = AudioListener.volume > 0.95f ? 0f : AudioListener.volume + 0.25f;
            if (Option("Salir")) Application.Quit();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private bool Option(string label)
        {
            return GUILayout.Button(label, button, GUILayout.Height(34f));
        }

        private int NextSize()
        {
            foreach (int option in Sizes)
            {
                if (option > size) return option;
            }
            return 0;
        }

        private static string Duty(MatchConfig config, int who)
        {
            return !config.Offensive ? "" : config.Attacker == who ? " (ataca)" : " (defiende)";
        }

        private void Begin()
        {
            long value;
            if (!long.TryParse(seed, out value)) value = 1;
            // Se lee otra vez: los ajustes de una partida no deben quedarse en la siguiente.
            scenarios = session.ListScenarios();
            if (chosen >= scenarios.Count) return;
            Scenario scenario = scenarios[chosen];
            if (size > 0) scenario.Resize(size);
            scenario.Config.Reinforcements0 = scenario.Config.Reinforcements0 * supply / 100;
            scenario.Config.Reinforcements1 = scenario.Config.Reinforcements1 * supply / 100;
            scenario.Config.Seed = value;
            session.TimeScale = 1f;
            session.StartBattle(scenario, side);
        }

        // ---- elegir soldado ------------------------------------------------

        /// <summary>Escuadras del bando con sus miembros en pie. Al pulsar uno, se pasa a controlarlo.</summary>
        private void Deployment(float width, float height)
        {
            Simulation sim = session.Sim;
            GUILayout.BeginArea(new Rect(width / 2f - 360f, 130f, 720f, height - 230f), GUI.skin.box);
            GUILayout.Label("Elige un soldado", text);
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != session.Seat.Side) continue;
                GUILayout.BeginHorizontal();
                string order = q.SectorIndex < 0 ? "" : "\nSector " + sim.World.Sectors[q.SectorIndex].Name;
                GUILayout.Label("Escuadra " + (q.Index + 1) + order, small, GUILayout.Width(100f), GUILayout.Height(40f));
                foreach (Soldier s in q.Members)
                {
                    string label = ClassName[s.Kind] + (s.Role == Role.Leader ? " ★" : "") + "\n" + (s.Alive ? (int)s.Health + " %" : "caído");
                    if (!GUILayout.Button(label, smallButton, GUILayout.Width(92f), GUILayout.Height(40f)) || !s.Alive) continue;
                    if (!session.Seat.Take(sim, s.Id)) continue;
                    session.Seat.WantedSquad = q.Index;
                    session.Seat.WantedKind = s.Kind;
                    rig.PlayAgain();
                    input.OpenDeployment(false);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            if (GUILayout.Button("Cerrar (M)", button, GUILayout.Height(34f))) input.OpenDeployment(false);
            GUILayout.EndArea();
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

        /// <summary>Con F1, qué intenta cada bot cercano. Jugando, solo se ven los del propio bando.</summary>
        private void Thoughts(float scale)
        {
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (!s.Alive || s.ControllerId != Soldier.AiController) continue;
                if (session.Seat != null && s.Side != session.Seat.Side) continue;
                Vector3 head = session.PositionOf(s.Id) + Vector3.up * 2.3f;
                Vector3 p = rig.OnScreen(head);
                if (p.z < 0f || p.z > 45f) continue;
                Small(new Rect(p.x / scale - 90f, p.y / scale - 12f, 240f, 22f), ClassName[s.Kind] + ": " + s.Mind.Reason, BattlefieldView.SideColor[s.Side] * 1.5f);
            }
        }

        private void Fighter(float width, float height)
        {
            Simulation sim = session.Sim;
            int subject = rig.Subject();
            if (rig.Mode != ViewMode.Free && subject < 0 && session.Seat != null)
            {
                int left = System.Math.Max(0, session.Seat.WaitingUntil - sim.Tick + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond;
                Line(new Rect(width / 2f - 260f, height * 0.62f, 520f, 60f), "Has caído. Tomas otro soldado en " + left + " s.\nEspacio: ahora · M: elegir", Color.white);
                return;
            }
            if (rig.Mode == ViewMode.Free || subject < 0)
            {
                string help = session.Seat == null
                    ? "Tab: seguir a un soldado · G: cámara automática" + (rig.Director ? " (activa)" : "") + " · B: vista general · F: cámara libre · V: primera o tercera persona · 1, 2, 3: velocidad · F1: IA"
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
            Line(new Rect(width - 198f, height - 78f, 190f, 60f), ammo + "\n" + me.Weapon.Name + (me.Role == Role.Leader ? ", al mando" : ""), Color.white);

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
            if (mine && me.Role == Role.Leader) Small(new Rect(12f, height - 112f, 620f, 24f), "Mandas la escuadra · T: al sector que miras · Y: conmigo · H: plan general", new Color(1f, 0.95f, 0.7f));
            if (mine && sim.Tick < 400) Small(new Rect(12f, 76f, width - 24f, 24f), "WASD · Botón derecho: apuntar · R: recargar · Mayús: correr · C: agacharse · Tab: otro soldado · M: elegir soldado · V: cámara · F: observar · F5 y F9: guardar y cargar", new Color(1f, 1f, 1f, 0.8f));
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
                if (GUILayout.Button("Repetir con la misma semilla", button, GUILayout.Height(42f))) session.Restart();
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
