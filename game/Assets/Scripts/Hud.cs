using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Interfaz de combate: marcador, sectores, brújula, minimapa, escuadra, munición, avisos,
    /// despliegue, pausa y resultados. Tres niveles: completa, reducida e inmersiva.
    /// Solo muestra lo que el soldado del jugador sabe: del enemigo, lo visto u oído.
    /// </summary>
    public sealed partial class Hud : MonoBehaviour
    {
        private sealed class Notice
        {
            public string Text;
            public Color Color;
            public float Until;
        }

        public static readonly string[] ClassName = Records.ClassNames;
        private Texture2D scopeMask;

        /// <summary>F03-034: Ingeniero junto a un anclaje de sacos sin levantar. El núcleo decide; aquí se explica.</summary>
        private static void SandbagPrompt(Simulation sim, Soldier me, float height)
        {
            Sandbags near = null;
            foreach (Sandbags b in sim.World.Sandbags)
            {
                if (!b.Built && b.DistanceTo(me.X, me.Y) <= Sandbags.Reach + 1.5) near = b;
            }
            if (near == null) return;
            bool building = me.RebuildTarget >= Simulation.SandbagTarget && me.RebuildProgress > 0;
            string text;
            if (building) text = "LEVANTANDO SACOS TERREROS…";
            else if (sim.SandbagsOccupied(near)) text = "Hay alguien en el sitio: no se pueden levantar";
            else if (near.DistanceTo(me.X, me.Y) > Sandbags.Reach) text = "Acércate más para levantar los sacos";
            else text = "[" + ToolKey(2) + "] Levantar sacos terreros (quieto, 8 s)";
            Rect box = new Rect(24f, height - 130f, 360f, 34f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, 340f, 22f), text, Look.Small, building ? Look.Gold : Look.Paper);
            if (building) Look.Bar(new Rect(box.x + 12f, box.y + 25f, 336f, 5f), me.RebuildProgress / (float)Sandbags.BuildTicks, Look.Gold);
        }
        /// <summary>Revisión 5: Ingeniero junto a un muro o valla derruido que puede rehacer.</summary>
        private static bool RepairPrompt(Simulation sim, Soldier me, float height)
        {
            Breakable near = null;
            foreach (Breakable b in sim.World.Breakables)
            {
                if (b.State >= Breakable.Partial && b.DistanceTo(me.X, me.Y) <= Breakable.RepairReach + 1.5) near = b;
            }
            if (near == null) return false;
            bool building = me.RebuildTarget >= Simulation.BreakTarget && me.RebuildProgress > 0;
            string what = near.Wall ? "el muro" : "la valla";
            string text;
            if (building) text = "REHACIENDO " + what.ToUpper() + "…";
            else if (near.RebuiltBy(me.Side)) text = "Tu bando ya rehízo " + what;
            else if (me.Supplies <= 0) text = "Sin material: pide una caja de munición al Apoyo";
            else if (sim.BreakableOccupied(near)) text = "Hay alguien en medio: no se puede rehacer";
            else if (near.DistanceTo(me.X, me.Y) > Breakable.RepairReach) text = "Acércate más para rehacer " + what;
            else text = "[" + ToolKey(2) + "] Rehacer " + what + " (quieto, 6 s · material " + me.Supplies + ")";
            Rect box = new Rect(24f, height - 130f, 360f, 34f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, 340f, 22f), text, Look.Small, building ? Look.Gold : Look.Paper);
            if (building) Look.Bar(new Rect(box.x + 12f, box.y + 25f, 336f, 5f), me.RebuildProgress / (float)Breakable.RepairTicks, Look.Gold);
            return true;
        }

        private static void RebuildPrompt(Simulation sim, Soldier me, float height)
        {
            Barricade near = null;
            foreach (Barricade b in sim.World.Barricades)
            {
                if (b.Broken && b.DistanceTo(me.X, me.Y) <= Barricade.RebuildReach + 1.5) near = b;
            }
            if (near == null) return;
            bool building = me.RebuildTarget >= 0 && me.RebuildProgress > 0;
            string text;
            if (building) text = "REHACIENDO LA BARRICADA…";
            else if (near.RebuiltBy(me.Side)) text = "Tu bando ya rehízo esta barricada";
            else if (sim.GapOccupied(near)) text = "Hay alguien en el hueco: no se puede rehacer";
            else if (near.DistanceTo(me.X, me.Y) > Barricade.RebuildReach) text = "Acércate más para rehacer la barricada";
            else text = "[" + ToolKey(2) + "] Rehacer la barricada (quieto, una vez por bando)";
            Rect box = new Rect(24f, height - 130f, 360f, 34f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, 340f, 22f), text, Look.Small, building ? Look.Gold : Look.Paper);
            if (building) Look.Bar(new Rect(box.x + 12f, box.y + 25f, 336f, 5f), me.RebuildProgress / (float)Barricade.RebuildTicks, Look.Gold);
        }

        /// <summary>
        /// F03-023: aviso de subir o bajar del camión y velocímetro. El núcleo decide si se puede; aquí solo se
        /// explica por qué sí o no. Va por encima del aviso de vendaje o barricada.
        /// </summary>
        private void TruckPrompt(Simulation sim, Soldier me, float height, float width)
        {
            string text = null;
            if (me.Riding >= 0)
            {
                Vehicle v = sim.World.Vehicles[me.Riding];
                if (Mathf.Abs((float)v.Speed) > 1.5f) text = "Frena para bajar";
                else if (sim.ExitPoint(me) == null) text = "No hay sitio para bajar";
                else text = "[" + Keys.Name(Act.Use) + "] Bajar";
                text += "  ·  [" + Keys.Name(Act.VehicleCamera) + "] cámara";
                if (me.Seat == 0) text += "  ·  conduces";
                // Velocímetro: m/s del núcleo a km/h.
                int kmh = Mathf.RoundToInt(Mathf.Abs((float)v.Speed) * 3.6f);
                Rect meter = new Rect(width / 2f - 70f, height - 150f, 140f, 54f);
                Look.Fill(meter, Look.InkSoft);
                Look.Text(new Rect(meter.x, meter.y + 2f, meter.width, 34f), kmh + " km/h" + (v.Speed < -0.1 ? " R" : ""), CenterTiny(), Look.Paper);
                Look.Bar(new Rect(meter.x + 10f, meter.y + 40f, meter.width - 20f, 6f), Mathf.Clamp01(Mathf.Abs((float)v.Speed) / (float)Vehicle.MaxSpeed), Look.Gold);
            }
            else
            {
                Vehicle near = sim.MountableBy(me);
                if (near != null) text = "[" + Keys.Name(Act.Use) + "] Subir al camión";
            }
            if (text == null) return;
            Rect box = new Rect(24f, height - 168f, 300f, 30f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, 280f, 22f), text, Look.Small, Look.Paper);
        }

        private static readonly string[] StanceName = { "De pie", "Agachado", "Cuerpo a tierra" };
        private static readonly string[] Compass = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        private GameSession session;
        private CameraRig rig;
        private PlayerInput input;
        private readonly List<Notice> notices = new List<Notice>();
        private bool diagnosis;
        /// <summary>P5-01: observador de por qué decide cada bot. Solo existe con F1 activo y solo lee la simulación.</summary>
        private BotWatch watch;
        private float hitUntil;
        private float killUntil;
        /// <summary>F03-040: vida de cada soldado en el fotograma anterior, para confirmar que un impacto hizo daño.</summary>
        private double[] seenHealth;
        private float hurtUntil;
        private Vector3 hurtFrom;
        private string shownMessage = "";
        private float messageUntil;
        /// <summary>Aviso contextual de Fighter (jefe, sin munición, primeros segundos); lo dibuja HelpBlock con el resto de la ayuda.</summary>
        private string contextHint;
        /// <summary>El aviso es la ayuda general de los primeros segundos, que repite las líneas de controles.</summary>
        private bool contextHintGeneric;
        private GUIStyle helpStyle;
        private bool settingsOpen;
        private int lastOrder = -2;
        private int lastSquad = -1;
        private Vector2 scroll;
        private float width;
        private float height;
        private float scale;

        private string[] SideName { get { return session.Scenario.Config.SideNames; } }

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            input = GetComponent<PlayerInput>();
            session.Happened += OnEvent;
            session.BattleStarted += () =>
            {
                notices.Clear();
                hitUntil = killUntil = 0f;
                seenHealth = null;
                settingsOpen = false;
                lastOrder = -2;
                lastSquad = -1;
            };
        }

        private void Update()
        {
            if (session.Sim == null || session.InMenu || session.Benchmarking) return;
            RememberHealth();
            if (Input.GetKeyDown(KeyCode.F1)) diagnosis = !diagnosis;
            if (!diagnosis) watch = null;
            else
            {
                if (watch == null || watch.Simulation != session.Sim) watch = new BotWatch(session.Sim);
                watch.Observe();
            }
            if (Keys.Down(Act.Interface))
            {
                Prefs.Hud = (Prefs.Hud + 1) % Prefs.HudNames.Length;
                Prefs.Save();
                Tell("Interfaz " + Prefs.HudNames[Prefs.Hud].ToLower(), Look.Paper);
            }
            if (session.Message != shownMessage)
            {
                shownMessage = session.Message;
                messageUntil = Time.unscaledTime + 4f;
            }
            if (!session.Paused) settingsOpen = false;
            WatchOrders();
        }

        /// <summary>Avisa cuando la escuadra del jugador recibe un objetivo nuevo del mando.</summary>
        private void WatchOrders()
        {
            int me = rig.Subject();
            if (me < 0 || session.Seat == null) return;
            Soldier s = session.Sim.Soldiers[me];
            Squad q = SquadOf(s);
            if (q == null) return;
            if (q.Index != lastSquad)
            {
                lastSquad = q.Index;
                lastOrder = q.SectorIndex;
                return;
            }
            if (q.SectorIndex == lastOrder) return;
            lastOrder = q.SectorIndex;
            if (q.SectorIndex >= 0) Tell("Orden recibida: al sector " + session.Sim.World.Sectors[q.SectorIndex].Name, Look.Gold);
        }

        private Squad SquadOf(Soldier s)
        {
            foreach (Squad q in session.Sim.Squads)
            {
                if (q.Side == s.Side && q.Index == s.SquadIndex) return q;
            }
            return null;
        }

        private float spotToldAt = -100f;

        private void RememberHealth()
        {
            Soldier[] all = session.Sim.Soldiers;
            if (seenHealth == null || seenHealth.Length != all.Length) seenHealth = new double[all.Length];
            for (int i = 0; i < all.Length; i++) seenHealth[i] = all[i].Alive ? all[i].Health : 0.0;
        }

        /// <summary>El impacto quitó vida o derribó al blanco respecto a lo visto en el fotograma anterior.</summary>
        private bool DamageConfirmed(int victimId)
        {
            Soldier victim = session.Sim.Soldiers[victimId];
            if (!victim.Alive) return true;
            if (seenHealth == null || victimId >= seenHealth.Length) return victim.Health < 100.0;
            return victim.Health < seenHealth[victimId] - 0.01;
        }

        private void OnEvent(GameEvent e)
        {
            if (session.InMenu) return;
            int me = rig.Subject();
            bool enemyHit = (e.Type == GameEvent.Hit || e.Type == GameEvent.Death)
                && me >= 0 && e.B == me && session.Sim.Soldiers[me].ControllerId == GameSession.PlayerId
                && session.Sim.Soldiers[e.A].Side != session.Sim.Soldiers[me].Side;
            if (e.Type == GameEvent.Bandaged && e.B >= 0 && e.B == me)
            {
                Tell("Has vendado a " + ClassName[session.Sim.Soldiers[e.A].Kind].ToLower(), Look.Good);
            }
            else if (e.Type == GameEvent.Bandaged && e.A == me)
            {
                Tell(e.B >= 0 ? "Te ha vendado un sanitario" : "Vendaje completado", Look.Good);
            }
            else if (e.Type == GameEvent.Spotted && me >= 0 && e.B != me && session.Sim.Soldiers[e.B].Side == session.Sim.Soldiers[me].Side
                && session.Sim.Soldiers[e.B].SquadIndex == session.Sim.Soldiers[me].SquadIndex && Time.unscaledTime - spotToldAt > 6f)
            {
                spotToldAt = Time.unscaledTime;
                Tell(ClassName[session.Sim.Soldiers[e.B].Kind] + ": ¡enemigo a la vista!", Look.Gold);
            }
            else if (e.Type == GameEvent.Resupplied && e.A == me)
            {
                Tell(e.B >= 0 ? "Munición de la caja del Apoyo" : "Recoges un cargador del caído", Look.Good);
            }
            else if (e.Type == GameEvent.AmmoBoxPlaced && e.A == me)
            {
                Tell("Caja de munición en el suelo: tus compañeros recargan a 3 m", Look.Good);
            }
            else if (e.Type == GameEvent.Hit)
            {
                // F03-040: el marcador, en el centro, solo si la vida del blanco bajó de verdad.
                if (enemyHit && DamageConfirmed(e.A)) hitUntil = Time.unscaledTime + 0.32f;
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
                if (enemyHit) killUntil = Time.unscaledTime + 0.55f;
                // Solo se anuncia lo propio y lo de la escuadra: el resto no se sabe.
                if (enemyHit) Tell("Enemigo abatido", Color.white);
                else if (e.A == me) Tell("Has caído", Look.Bad);
                else if (me >= 0 && dead.SquadIndex == session.Sim.Soldiers[me].SquadIndex && dead.Side == session.Sim.Soldiers[me].Side) Tell("Ha caído un compañero de tu escuadra", new Color(1f, 0.75f, 0.5f));
            }
            else if (e.Type == GameEvent.SectorChange)
            {
                Sector s = session.Sim.World.Sectors[e.A];
                Tell(s.Owner < 0 ? "Sector " + s.Name + " en disputa" : SideName[s.Owner] + " toman el sector " + s.Name, s.Owner < 0 ? Color.white : Look.Side[s.Owner]);
            }
            else if (e.Type == GameEvent.Secured)
            {
                Tell("Sector " + session.Sim.World.Sectors[e.A].Name + " asegurado", Color.white);
            }
            else if (e.Type == GameEvent.PhaseChange)
            {
                Tell("El frente avanza. Fase " + (e.A + 1), Look.Gold);
            }
        }

        private void Tell(string what, Color color)
        {
            notices.Add(new Notice { Text = what, Color = color, Until = Time.time + 6f });
            if (notices.Count > 6) notices.RemoveAt(0);
        }

        private void OnGUI()
        {
            if (session.Sim == null || session.InMenu) return;
            Look.Styles();
            scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            width = Screen.width / scale;
            height = 900f;
            bool waiting = session.Seat != null && session.Seat.SoldierId < 0 && rig.Mode != ViewMode.Free && !session.Sim.Finished;
            contextHint = null;
            contextHintGeneric = false;
            if (session.AwaitingDeploy)
            {
                Deployment(true);
            }
            else
            {
                bool full = Prefs.Hud == 0;
                bool reduced = Prefs.Hud == 1;
                bool peek = Prefs.Hud == 2 && Keys.Held(Act.Interface);
                if ((rig.ScopeActive || rig.BinocularsActive) && !input.Busy) DrawScope();
                if (full || reduced || peek) Score();
                if (full || reduced) CompassStrip();
                if (Prefs.Hud < 2 && !rig.ScopeActive && !rig.BinocularsActive) Markers();
                if (diagnosis) Thoughts();
                if (!waiting) Fighter();
                if (Keys.Held(Act.Scoreboard) && !input.Busy && session.Seat != null) Scoreboard();
                if (!waiting) ControlsHelp();
                if (full && !input.MapOpen) Map();
                News();
                Capture();
                if (session.Sim.Finished) Results();
                else if (session.Paused) Pause();
                else if (waiting || (input.Deploying && session.Seat != null)) Deployment(false);
                else if (input.MapOpen) TacticalMap();
                else if (session.Seat == null) SpectatorHelp();
            }
            if (Time.unscaledTime < messageUntil && !string.IsNullOrEmpty(shownMessage))
            {
                Look.Text(new Rect(width / 2f - 400f, height - 150f, 800f, 30f), shownMessage, Look.Center, Look.Gold);
            }
            Look.EndFrame();
        }

        private void DrawScope()
        {
            if (scopeMask == null)
            {
                const int size = 128;
                scopeMask = new Texture2D(size, size, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[size * size];
                for (int row = 0; row < size; row++)
                {
                    for (int col = 0; col < size; col++)
                    {
                        float dx = (col + 0.5f) * 2f / size - 1f;
                        float dy = (row + 0.5f) * 2f / size - 1f;
                        float edge = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.92f) * 24f);
                        pixels[row * size + col] = new Color(0.015f, 0.015f, 0.012f, edge);
                    }
                }
                scopeMask.SetPixels(pixels);
                scopeMask.Apply();
            }
            float x = width / 2f, y = height / 2f;
            float side = Mathf.Min(width, height) * 0.94f;
            Rect lens = new Rect(x - side / 2f, y - side / 2f, side, side);
            Color rim = new Color(0.015f, 0.015f, 0.012f);
            Look.Fill(new Rect(0f, 0f, width, lens.y), rim);
            Look.Fill(new Rect(0f, lens.yMax, width, height - lens.yMax), rim);
            Look.Fill(new Rect(0f, lens.y, lens.x, lens.height), rim);
            Look.Fill(new Rect(lens.xMax, lens.y, width - lens.xMax, lens.height), rim);
            GUI.DrawTexture(lens, scopeMask);
            if (rig.BinocularsActive)
                Look.Text(new Rect(x - 100f, lens.yMax - 48f, 200f, 20f), "PRISMÁTICOS", Look.Center, Look.Paper);
            else
            {
                Look.Fill(new Rect(x - side * 0.37f, y, side * 0.74f, 1f), rim);
                Look.Fill(new Rect(x, y - side * 0.37f, 1f, side * 0.74f), rim);
            }
        }

        // ---- marcador y objetivos -----------------------------------------

        private void Score()
        {
            Simulation sim = session.Sim;
            float cx = width / 2f;
            Rect band = new Rect(cx - 330f, 10f, 660f, 54f);
            Look.Fill(new Rect(cx - 80f, band.y, 160f, band.height), Look.InkSoft);
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                float x = left ? band.x + 12f : cx + 90f;
                int full = side == 0 ? session.Scenario.Config.Reinforcements0 : session.Scenario.Config.Reinforcements1;
                float tickets = full > 0 ? sim.Reinforcements[side] / (float)full : 0f;
                Look.Text(new Rect(x, 12f, 228f, 22f), SideName[side].ToUpper() + "  <color=#FFFFFFCC>" + sim.Reinforcements[side] + "</color>", left ? Look.Label : RightLabel(), Look.Side[side]);
                // La barra se vacía hacia el reloj, como los refuerzos de un Battlefield.
                float bw = 228f * Mathf.Clamp01(tickets);
                Look.Fill(new Rect(x, 34f, 228f, 4f), new Color(1f, 1f, 1f, 0.12f));
                Look.Fill(new Rect(left ? x + 228f - bw : x, 34f, bw, 4f), Look.Side[side]);
                Look.Text(new Rect(x, 42f, 228f, 18f), "en pie " + sim.AliveCount(side), left ? Look.Tiny : RightTiny(), Look.PaperDim);
            }
            string clock;
            string phase = "";
            if (sim.Offensive != null)
            {
                OffensiveRule rule = sim.Offensive;
                int left = (rule.Deadline - sim.Tick) / Simulation.TicksPerSecond;
                clock = left < 0 ? "PRÓRROGA" : left / 60 + ":" + (left % 60).ToString("00");
                phase = "FASE " + (rule.Current + 1) + "/" + rule.Phases.Length + " · " + (rule.Attacker == 0 ? SideName[0] : SideName[1]).ToLower() + " atacan";
            }
            else
            {
                int left = session.Scenario.Config.MaxMinutes * 60 - sim.Tick / Simulation.TicksPerSecond;
                clock = Mathf.Max(0, left) / 60 + ":" + (Mathf.Max(0, left) % 60).ToString("00");
                phase = GameSession.ModeName(session.Scenario).ToUpper();
            }
            Look.Text(new Rect(cx - 80f, 10f, 160f, 34f), clock, CenterHeading(), Look.Paper);
            Look.Text(new Rect(cx - 90f, 42f, 180f, 18f), phase, CenterTiny(), Look.Gold);
            // Fichas de los sectores, con quién los tiene y cuánto.
            int count = sim.World.Sectors.Length;
            float chip = 38f;
            float x0 = cx - (count * (chip + 6f) - 6f) / 2f;
            for (int i = 0; i < count; i++)
            {
                Sector s = sim.World.Sectors[i];
                Rect r = new Rect(x0 + i * (chip + 6f), 70f, chip, chip);
                Color c = !s.Active ? new Color(0.35f, 0.35f, 0.35f, 0.7f) : s.Owner < 0 ? new Color(0.85f, 0.85f, 0.8f, 0.85f) : Look.Side[s.Owner];
                Look.Fill(r, new Color(0f, 0f, 0f, 0.55f));
                float k = Mathf.Abs((float)s.Control);
                Color fillColor = TacticalPicture.Leaning(s) < 0 ? c : Look.Side[TacticalPicture.Leaning(s)];
                Look.Fill(new Rect(r.x + 2f, r.yMax - 2f - (chip - 4f) * k, chip - 4f, (chip - 4f) * k), new Color(fillColor.r, fillColor.g, fillColor.b, s.Active ? 0.75f : 0.3f));
                Look.Frame(r, c, 2f);
                Look.Text(r, Tag(s), CenterBold(), Color.white);
                Look.Text(new Rect(r.x - 14f, r.yMax + 1f, chip + 28f, 16f), s.Name, CenterTiny(), Look.Paper);
            }
        }

        /// <summary>Marcador (Tab mantenido): cada soldado de los dos bandos con su clase, bajas causadas y caídas.</summary>
        private void Scoreboard()
        {
            Simulation sim = session.Sim;
            Rect box = new Rect(width / 2f - 460f, 90f, 920f, Mathf.Min(height - 180f, 640f));
            Look.Panel(box);
            int mine = session.Seat.SoldierId;
            for (int side = 0; side < 2; side++)
            {
                float x = box.x + 24f + side * 450f;
                float y = box.y + 16f;
                Look.Text(new Rect(x, y, 420f, 28f), SideName[side].ToUpper() + " · refuerzos " + sim.Reinforcements[side] + " · sectores " + sim.SectorsOwned(side), Look.Small, Look.Side[side]);
                y += 30f;
                Look.Text(new Rect(x, y, 420f, 20f), "ESC.   CLASE                    ABATIDOS   CAÍDAS", Look.Tiny, Look.PaperDim);
                y += 22f;
                float row = Mathf.Min(22f, (box.yMax - y - 12f) / 24f);
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side != side || y > box.yMax - row) continue;
                    Color c = s.Id == mine ? Look.Gold : s.Alive ? Look.Paper : Look.PaperDim;
                    if (s.Id == mine) Look.Fill(new Rect(x - 4f, y, 424f, row), new Color(1f, 1f, 1f, 0.06f));
                    Look.Text(new Rect(x, y, 50f, row), (s.SquadIndex + 1).ToString(), Look.Tiny, c);
                    Look.Text(new Rect(x + 50f, y, 220f, row), ClassName[s.Kind] + (s.Role == Role.Leader ? " ★" : "") + (s.ControllerId == GameSession.PlayerId ? " (tú)" : ""), Look.Tiny, c);
                    Look.Text(new Rect(x + 280f, y, 60f, row), s.Kills.ToString(), Look.Tiny, c);
                    Look.Text(new Rect(x + 360f, y, 60f, row), s.Deaths.ToString(), Look.Tiny, c);
                    y += row;
                }
            }
        }

        /// <summary>Tecla de la ranura de equipo y cómo se usa, para los avisos.</summary>
        public static string ToolKey(int slot)
        {
            return Keys.Name(slot == 1 ? Act.Gadget1 : Act.Gadget2) + " y clic";
        }

        /// <summary>
        /// X de impacto centrada en (x, y). Antes se giraba con GUIUtility.RotateAroundPivot, que toma el
        /// pivote en píxeles de pantalla mientras el HUD dibuja con la matriz escalada a 900 de alto: la X
        /// solo quedaba centrada a 900 px. Ahora cada brazo se traza en diagonal, sin girar la matriz.
        /// </summary>
        public static void HitMark(float x, float y, Color c)
        {
            const float inner = 7f, outer = 17f, step = 1.5f;
            for (int pass = 0; pass < 2; pass++)
            {
                float size = pass == 0 ? 4.5f : 2.5f;
                Color color = pass == 0 ? new Color(0f, 0f, 0f, 0.8f) : c;
                for (float d = inner; d <= outer; d += step)
                {
                    Look.Fill(new Rect(x + d - size / 2f, y + d - size / 2f, size, size), color);
                    Look.Fill(new Rect(x - d - size / 2f, y + d - size / 2f, size, size), color);
                    Look.Fill(new Rect(x + d - size / 2f, y - d - size / 2f, size, size), color);
                    Look.Fill(new Rect(x - d - size / 2f, y - d - size / 2f, size, size), color);
                }
            }
        }

        /// <summary>Letra del sector para casillas pequeñas: la inicial, o dos letras si otra empieza igual.</summary>
        public static string Tag(Sector s)
        {
            if (string.IsNullOrEmpty(s.Name)) return "?";
            return s.Name.Length <= 2 ? s.Name.ToUpper() : s.Name.Substring(0, 1).ToUpper();
        }

        private GUIStyle centerHeading;
        private GUIStyle centerTiny;
        private GUIStyle centerBold;
        private GUIStyle rightSmall;
        private GUIStyle rightTiny;

        private GUIStyle CenterHeading()
        {
            if (centerHeading == null) centerHeading = new GUIStyle(Look.Heading) { alignment = TextAnchor.MiddleCenter };
            return centerHeading;
        }

        private GUIStyle CenterTiny()
        {
            if (centerTiny == null) centerTiny = new GUIStyle(Look.Tiny) { alignment = TextAnchor.MiddleCenter };
            return centerTiny;
        }

        private GUIStyle CenterBold()
        {
            if (centerBold == null) centerBold = new GUIStyle(Look.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            return centerBold;
        }

        private GUIStyle rightLabel;

        private GUIStyle RightLabel()
        {
            if (rightLabel == null) rightLabel = new GUIStyle(Look.Label) { alignment = TextAnchor.UpperRight };
            return rightLabel;
        }

        private GUIStyle RightSmall()
        {
            if (rightSmall == null) rightSmall = new GUIStyle(Look.Small) { alignment = TextAnchor.UpperRight };
            return rightSmall;
        }

        private GUIStyle RightTiny()
        {
            if (rightTiny == null) rightTiny = new GUIStyle(Look.Tiny) { alignment = TextAnchor.UpperRight };
            return rightTiny;
        }

        /// <summary>Brújula con rumbos y la dirección de cada sector activo.</summary>
        private void CompassStrip()
        {
            float cx = width / 2f;
            const float span = 560f;
            const float fov = 140f;
            // Debajo de las fichas y de sus nombres.
            float top = 130f;
            Look.Fill(new Rect(cx - span / 2f, top, span, 24f), new Color(0f, 0f, 0f, 0.35f));
            float yaw = rig.Mode == ViewMode.Free || rig.Subject() < 0 ? rig.CameraTransform.eulerAngles.y : rig.Yaw;
            for (int d = 0; d < 360; d += 15)
            {
                float delta = Mathf.DeltaAngle(yaw, d);
                if (Mathf.Abs(delta) > fov / 2f) continue;
                float x = cx + delta / fov * span;
                bool major = d % 45 == 0;
                Look.Fill(new Rect(x - 1f, top + (major ? 2f : 12f), 2f, major ? 8f : 6f), Look.PaperDim);
                if (major) Look.Text(new Rect(x - 20f, top + 6f, 40f, 18f), Compass[d / 45], CenterTiny(), Look.Paper);
            }
            Look.Fill(new Rect(cx - 1f, top - 3f, 2f, 30f), Look.Gold);
            Vector3 from = rig.CameraTransform.position;
            foreach (Sector s in session.Sim.World.Sectors)
            {
                if (!s.Active) continue;
                Vector3 d = session.ToWorld(s.X, s.Y) - from;
                float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float delta = Mathf.DeltaAngle(yaw, bearing);
                if (Mathf.Abs(delta) > fov / 2f) continue;
                float x = cx + delta / fov * span;
                Color c = s.Owner < 0 ? Look.Neutral : Look.Side[s.Owner];
                Look.Text(new Rect(x - 12f, top + 22f, 24f, 20f), Tag(s), CenterBold(), c);
            }
        }

        /// <summary>Rombo con la letra y la distancia de cada objetivo; y quién es de tu escuadra.</summary>
        private void Markers()
        {
            int subject = rig.Subject();
            Vector3 eye = rig.CameraTransform.position;
            foreach (Sector s in session.Sim.World.Sectors)
            {
                if (!s.Active) continue;
                Vector3 at = session.ToWorld(s.X, s.Y) + Vector3.up * 10f;
                Vector3 p = rig.OnScreen(at);
                if (p.z < 0f) continue;
                float x = p.x / scale;
                float y = Mathf.Clamp(p.y / scale, 150f, height - 200f);
                Color c = s.Owner < 0 ? Look.Neutral : Look.Side[s.Owner];
                Rect r = new Rect(x - 13f, y - 13f, 26f, 26f);
                Look.Fill(r, new Color(0f, 0f, 0f, 0.5f));
                Look.Frame(r, c, 2f);
                Look.Text(r, Tag(s), CenterBold(), c);
                string below = s.Name + (subject >= 0 ? " · " + (int)Vector3.Distance(eye, at) + " m" : "");
                Look.Text(new Rect(x - 60f, y + 14f, 120f, 18f), below, CenterTiny(), Look.PaperDim);
            }
            if (subject < 0 || session.Seat == null) return;
            Soldier me = session.Sim.Soldiers[subject];
            // Revisión 5: enemigos marcados por tu bando (por ti, tu escuadra o un francotirador).
            foreach (SpotMark k in session.Sim.Spots)
            {
                if (k.Side != me.Side) continue;
                Soldier e = session.Sim.Soldiers[k.Target];
                if (!e.Alive) continue;
                Vector3 p = rig.OnScreen(session.PositionOf(e.Id) + Vector3.up * (e.Prone ? 0.9f : 2.3f));
                if (p.z < 0f) continue;
                float sx = p.x / scale, sy = p.y / scale;
                Rect d = new Rect(sx - 8f, sy - 8f, 16f, 16f);
                Look.Fill(d, new Color(0f, 0f, 0f, 0.45f));
                Look.Frame(d, Look.Bad, 2f);
                Look.Text(new Rect(sx - 60f, sy - 26f, 120f, 18f), ClassName[e.Kind] + " · " + (int)Vector3.Distance(eye, session.PositionOf(e.Id)) + " m", CenterTiny(), Look.Bad);
            }
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (!s.Alive || s.Id == subject || s.Side != me.Side) continue;
                Vector3 head = session.PositionOf(s.Id) + Vector3.up * (s.Prone ? 0.8f : 2.1f);
                float distance = Vector3.Distance(eye, head);
                if (distance > 90f) continue;
                Vector3 p = rig.OnScreen(head);
                if (p.z < 0f) continue;
                bool mate = s.SquadIndex == me.SquadIndex;
                Color c = mate ? new Color(0.55f, 0.9f, 0.5f, 0.9f) : new Color(Look.Side[me.Side].r, Look.Side[me.Side].g, Look.Side[me.Side].b, 0.7f);
                float size = mate ? 9f : 6f;
                Look.Fill(new Rect(p.x / scale - size / 2f, p.y / scale - size / 2f, size, size), c);
                if (mate && me.IsMedic && s.Health < 60.0 && distance < 40f)
                {
                    // Cruz roja sobre el compañero herido de la escuadra.
                    float cx = p.x / scale;
                    float cy = p.y / scale - 40f;
                    Color cross = new Color(0.9f, 0.15f, 0.12f, 0.95f);
                    Look.Fill(new Rect(cx - 3f, cy - 9f, 6f, 18f), cross);
                    Look.Fill(new Rect(cx - 9f, cy - 3f, 18f, 6f), cross);
                }
                if (mate && distance < 30f) Look.Text(new Rect(p.x / scale - 50f, p.y / scale - 26f, 100f, 18f), ClassName[s.Kind] + (s.Role == Role.Leader ? " · jefe" : ""), CenterTiny(), c);
            }
        }

        /// <summary>Con F1, qué intenta cada bot cercano y si está parado, dando vueltas o agrupado (P5-01). Jugando, solo se ven los del propio bando.</summary>
        private void Thoughts()
        {
            foreach (Soldier s in session.Sim.Soldiers)
            {
                if (!s.Alive || s.ControllerId != Soldier.AiController) continue;
                if (session.Seat != null && s.Side != session.Seat.Side) continue;
                Vector3 p = rig.OnScreen(session.PositionOf(s.Id) + Vector3.up * 2.5f);
                if (p.z < 0f || p.z > 45f) continue;
                string line = watch != null ? watch.Short(s) : s.Mind.Reason;
                Look.Text(new Rect(p.x / scale - 110f, p.y / scale - 12f, 420f, 20f), ClassName[s.Kind] + " " + s.Id + " · " + line, Look.Tiny, Look.Side[s.Side]);
            }
        }

        // ---- el soldado ---------------------------------------------------

        private void Fighter()
        {
            Simulation sim = session.Sim;
            int subject = rig.Subject();
            if (rig.Mode == ViewMode.Free || subject < 0) return;
            Soldier me = sim.Soldiers[subject];
            bool mine = me.ControllerId == GameSession.PlayerId;
            bool onFoot = me.Riding < 0;
            bool immersive = Prefs.Hud == 2;
            float x = width / 2f;
            float y = height / 2f;

            // Salud, aliento y postura.
            float health = (float)me.Health / 100f;
            if (!immersive || health < 0.99f)
            {
                // Abajo a la izquierda, sin caja: clase y postura, salud en número grande y dos barras finas.
                Rect panel = new Rect(28f, height - 96f, 300f, 72f);
                Look.FadeRight(new Rect(0f, panel.y - 18f, 420f, 110f), 0.55f);
                string stance = !onFoot ? (me.Seat == 0 ? "Conduciendo" : "Pasajero")
                    : mine ? StanceName[input.Stance] : me.Prone ? StanceName[2] : me.Crouched ? StanceName[1] : StanceName[0];
                Look.Text(new Rect(panel.x, panel.y, 300f, 20f), ClassName[me.Kind].ToUpper() + (me.Role == Role.Leader ? "  ★" : "") + "   <color=#FFFFFF80>" + stance.ToUpper() + "</color>", Look.Label, Look.Paper);
                Look.Text(new Rect(panel.x, panel.y + 18f, 90f, 40f), Mathf.CeilToInt((float)me.Health).ToString(), Look.Mid(Look.Title), health > 0.35f ? Look.Paper : Look.Bad);
                Look.Bar(new Rect(panel.x + 78f, panel.y + 36f, 220f, 5f), health, health > 0.35f ? Look.Paper : Look.Bad);
                Look.Bar(new Rect(panel.x + 78f, panel.y + 46f, 220f, 2f), 1f - (float)me.Fatigue, me.Winded ? Look.Bad : new Color(0.6f, 0.75f, 0.92f));
                if (me.Winded) Look.Text(new Rect(panel.x + 78f, panel.y + 50f, 220f, 18f), "SIN ALIENTO", Look.Label, Look.Bad);
            }
            // Vendaje propio, o de un compañero si el jugador es sanitario (misma barra, su duración).
            Soldier patient = mine && onFoot ? sim.RevivalPatient(me) ?? sim.Patient(me) : null;
            if (patient != null)
            {
                bool other = patient != me;
                bool bandaging = me.BandageProgress > 0;
                bool reviving = !patient.Alive;
                int duration = reviving ? Simulation.ReviveDuration : me.IsMedic ? Soldier.MedicDuration : Soldier.BandageDuration;
                Rect bandage = new Rect(24f, height - 130f, 300f, 34f);
                Look.Fill(bandage, Look.InkSoft);
                string text = reviving ? (bandaging ? "REANIMANDO…" : "[" + ToolKey(1) + "] Reanimar (quieto)") : other
                    ? (bandaging ? "VENDANDO A " + ClassName[patient.Kind].ToUpper() + "…" : "[" + ToolKey(1) + "] Vendar a " + ClassName[patient.Kind].ToLower() + " (quieto)")
                    : (bandaging ? "VENDANDO…" : "HERIDO · " + ToolKey(1) + " (mantén) sin moverte");
                Look.Text(new Rect(bandage.x + 12f, bandage.y + 4f, 275f, 22f), text, Look.Small, bandaging ? Look.Gold : Look.Paper);
                if (bandaging) Look.Bar(new Rect(bandage.x + 12f, bandage.y + 25f, 276f, 5f),
                    me.BandageProgress / (float)duration, Look.Gold);
            }
            if (mine) TruckPrompt(sim, me, height, width);
            if (mine && sim.CanPlaceAid(me))
                Look.Text(new Rect(30f, height - 157f, 290f, 22f), "[" + Keys.Name(Act.Gadget2) + " y clic, o " + Keys.Name(Act.Grenade) + "] Dejar caja de curas (quieto)", Look.Small, Look.Paper);
            // F03-021: Apoyo junto a una barricada rota. El núcleo decide; aquí solo se explica por qué sí o no.
            if (mine && onFoot && patient == null && me.Kind == Barricade.BuilderKind) RebuildPrompt(sim, me, height);
            if (mine && onFoot && me.PrimaryDry)
                Look.Text(new Rect(width / 2f - 300f, height / 2f + 60f, 600f, 22f),
                    "SIN MUNICIÓN · " + (me.HasSidearm ? Keys.Name(Act.Sidearm) + ": pistola · " : "") + "busca una caja del Apoyo o recoge de un caído",
                    CenterTiny(), Look.Bad);
            else if (mine && onFoot && me.Kind == Barricade.BuilderKind && input.Gadget == 2)
                Look.Text(new Rect(30f, height - 157f, 360f, 22f), sim.CanPlaceAmmo(me)
                    ? "[clic] Dejar caja de munición · mantén junto a una barricada rota para rehacerla"
                    : "Caja de munición en camino: otra en " + Mathf.CeilToInt((me.AmmoReadyTick - sim.Tick) / (float)Simulation.TicksPerSecond) + " s",
                    Look.Small, Look.Paper);
            if (mine && onFoot && patient == null && me.Kind == Arsenal.Engineer && !RepairPrompt(sim, me, height)) SandbagPrompt(sim, me, height);
            // Munición.
            bool reloading = me.ReloadUntil > 0;
            bool low = me.Rounds <= me.MagazineSize() / 4;
            if (onFoot && (!immersive || reloading || low))
            {
                // Abajo a la derecha, sin caja: silueta del arma, cartuchos en grande, reserva y modo de fuego.
                float extra = me.HasSidearm ? 18f : 0f;
                Rect ammo = new Rect(width - 330f, height - 128f - extra, 302f, 106f + extra);
                Look.Image(new Rect(ammo.x + 60f, ammo.y, 242f, 38f), Look.WeaponIcon(me.Weapon.Name), new Color(1f, 1f, 1f, 0.55f));
                // Revisión 5: a la derecha, la reserva del arma larga. La pistola no gasta reserva.
                string reserve = me.Slot == 1 ? "—" : me.Reserve.ToString();
                Look.Text(new Rect(ammo.xMax - 70f, ammo.y + 44f, 70f, 40f), reserve, Look.RightMid(Look.Heading), me.Slot == 0 && me.Reserve == 0 ? Look.Bad : Look.PaperDim);
                Look.Text(new Rect(ammo.x, ammo.y + 34f, ammo.width - 78f, 60f), reloading ? "··" : me.Rounds.ToString(), Look.Big, low ? Look.Bad : Look.Paper);
                string weaponLabel = me.Weapon.Name.ToUpper() + (me.Weapon.Automatic() ? (input.SemiAuto ? "   TIRO A TIRO" : "   RÁFAGA") : "");
                if (input.Gadget != 0) weaponLabel = "EN LA MANO: " + PlayerInput.GadgetName(session.Sim, me, input.Gadget).ToUpper();
                Look.Text(new Rect(ammo.x, ammo.y + 88f, ammo.width, 18f), reloading ? "RECARGANDO…" : weaponLabel, Look.RightMid(Look.Label), reloading ? Look.Accent : Look.PaperDim);
                // F03-033: la otra arma y sus cartuchos, pequeño, debajo.
                if (me.HasSidearm)
                {
                    Weapon other = me.Slot == 1 ? me.Primary : me.Secondary;
                    Look.Text(new Rect(ammo.x, ammo.y + 106f, ammo.width, 18f), Keys.Name(me.Slot == 1 ? Act.Primary : Act.Sidearm) + "  " + other.Name + "  " + me.OtherRounds, Look.RightMid(Look.Tiny), Look.PaperDim);
                }
            }
            if (onFoot && (me.Kind == Arsenal.Assault || (me.Kind == Arsenal.Engineer && sim.FieldKits))
                && (me.Grenades > 0 || !immersive)) Grenades(me, mine, immersive);
            if (Prefs.Hud == 0) SquadPanel(me);

            if (mine && onFoot && !rig.BinocularsActive && Prefs.Crosshair < 2 && !(rig.Aiming && rig.Mode == ViewMode.FirstPerson))
            {
                if (Prefs.Crosshair == 1) Look.Fill(new Rect(x - 2f, y - 2f, 4f, 4f), new Color(1f, 1f, 1f, reloading ? 0.3f : 0.9f));
                else
                {
                    // La mira se abre con la dispersión real del arma.
                    float gap = 5f + 26f * (float)(1.0 - me.Steady) + 30f * (float)me.Suppression + (me.Speed > 0.5 ? 12f : 0f);
                    // Recargando no se puede disparar: la mira se atenúa.
                    Color c = new Color(1f, 1f, 1f, reloading ? 0.3f : 0.85f);
                    Look.Fill(new Rect(x - gap - 10f, y - 1f, 10f, 2f), c);
                    Look.Fill(new Rect(x + gap, y - 1f, 10f, 2f), c);
                    Look.Fill(new Rect(x - 1f, y + gap, 2f, 10f), c);
                    Look.Fill(new Rect(x - 1f, y - 1f, 2f, 2f), c);
                }
            }
            bool killed = Time.unscaledTime < killUntil;
            if (mine && !input.Busy && (killed || Time.unscaledTime < hitUntil))
            {
                HitMark(x, y, killed ? Look.Bad : Color.white);
            }
            if (Time.time < hurtUntil) Hurt(subject, x, y);
            float pain = Mathf.Clamp01((0.45f - health) / 0.45f);
            if (me.Suppression > 0.15 || pain > 0f)
            {
                // Bajo fuego o malherido, los bordes se oscurecen y enrojecen.
                Color dark = new Color(0.25f * pain, 0f, 0f, Mathf.Max((float)me.Suppression * 0.45f, pain * 0.4f));
                Look.Fill(new Rect(0f, 0f, width, height * 0.08f), dark);
                Look.Fill(new Rect(0f, height * 0.92f, width, height * 0.08f), dark);
                Look.Fill(new Rect(0f, 0f, width * 0.06f, height), dark);
                Look.Fill(new Rect(width * 0.94f, 0f, width * 0.06f, height), dark);
            }
            if (diagnosis && !mine)
            {
                // P5-01: ficha completa del bot que sigue la cámara: estado, último cambio, orden, percepción y atasco.
                if (watch != null) Look.Text(new Rect(24f, height - 236f, 900f, 130f), watch.Describe(me), Look.Tiny, Color.yellow);
                else Look.Text(new Rect(24f, height - 124f, 600f, 22f), "IA: " + me.Mind.Reason, Look.Small, Color.yellow);
            }
            if (!mine || !Prefs.Hints) return;
            string hint = null;
            if (session.Sim.Tick < 30 * Simulation.TicksPerSecond)
            {
                hint = Keys.Name(Act.Forward) + Keys.Name(Act.Left) + Keys.Name(Act.Back) + Keys.Name(Act.Right) + " moverse · botón derecho: apuntar · " + Keys.Name(Act.Run) + ": correr · "
                     + Keys.Name(Act.Crouch) + ": agacharse · " + Keys.Name(Act.Prone) + ": cuerpo a tierra · " + Keys.Name(Act.Jump) + ": saltar · " + Keys.Name(Act.Reload) + ": recargar · " + Keys.Name(Act.TacticalMap) + ": mapa · Esc: pausa";
            }
            else if (me.Role == Role.Leader)
            {
                hint = "Mandas la escuadra · " + Keys.Name(Act.OrderSector) + ": al sector que miras · " + Keys.Name(Act.OrderFollow) + ": conmigo · " + Keys.Name(Act.OrderHold) + ": cubríos aquí · " + Keys.Name(Act.OrderPlan) + ": plan general";
            }
            else if (me.Rounds == 0 && !reloading) hint = "Sin munición en el arma: " + Keys.Name(Act.Reload) + " para recargar";
            // Se dibuja en HelpBlock, apilado con las líneas de controles para que no se pisen.
            contextHint = hint;
            contextHintGeneric = hint != null && session.Sim.Tick < 30 * Simulation.TicksPerSecond;
        }

        /// <summary>Miembros de la escuadra con clase, salud y quién manda.</summary>
        private void SquadPanel(Soldier me)
        {
            Squad q = SquadOf(me);
            if (q == null) return;
            float rows = q.Members.Length;
            Rect panel = new Rect(24f, height - 112f - rows * 22f - 34f, 300f, rows * 22f + 30f);
            Look.Fill(panel, Look.InkSoft);
            string order = q.SectorIndex < 0 ? "sin objetivo" : "objetivo: sector " + session.Sim.World.Sectors[q.SectorIndex].Name;
            if (q.Following) order = "siguen a su jefe";
            Look.Text(new Rect(panel.x + 12f, panel.y + 4f, 280f, 20f), "ESCUADRA " + (q.Index + 1) + " · " + order, Look.Tiny, Look.Gold);
            for (int i = 0; i < q.Members.Length; i++)
            {
                Soldier s = q.Members[i];
                float y = panel.y + 26f + i * 22f;
                bool self = s.Id == me.Id;
                Color c = !s.Alive ? Look.Pending : self ? Look.Gold : Look.Paper;
                string label = (self ? "Tú · " : "") + ClassName[s.Kind] + (s.Role == Role.Leader ? " ★" : "");
                Look.Text(new Rect(panel.x + 12f, y, 174f, 20f), label, Look.Small, c);
                if (s.Alive) Look.Bar(new Rect(panel.x + 190f, y + 6f, 96f, 8f), (float)s.Health / 100f, s.Health > 35 ? Look.Good : Look.Bad);
                else Look.Text(new Rect(panel.x + 190f, y, 96f, 20f), "caído", Look.Tiny, Look.Pending);
            }
        }

        /// <summary>Marca de qué lado llegó el disparo.</summary>
        private void Hurt(int subject, float x, float y)
        {
            Vector3 d = hurtFrom - session.PositionOf(subject);
            float angle = Mathf.Atan2(d.x, d.z) - rig.Yaw * Mathf.Deg2Rad;
            float alpha = Mathf.Clamp01((hurtUntil - Time.time) / 1.2f);
            for (int i = -2; i <= 2; i++)
            {
                float a = angle + i * 0.06f;
                Look.Fill(new Rect(x + Mathf.Sin(a) * 130f - 5f, y - Mathf.Cos(a) * 130f - 5f, 10f, 10f), new Color(0.9f, 0.15f, 0.1f, 0.85f * alpha));
            }
        }

        /// <summary>Barra de captura cuando el soldado está dentro de un sector activo.</summary>
        private void Capture()
        {
            int subject = rig.Subject();
            if (subject < 0 || rig.Mode == ViewMode.Free) return;
            Soldier me = session.Sim.Soldiers[subject];
            foreach (Sector s in session.Sim.World.Sectors)
            {
                if (!s.Active || !s.Contains(me.X, me.Y)) continue;
                float control = (float)s.Control;
                bool ours = TacticalPicture.Leaning(s) == me.Side;
                string state = s.Owner == me.Side && Mathf.Abs(control) > 0.99f ? "Defendiendo" : ours || s.Owner < 0 ? "Capturando" : "Neutralizando";
                Rect r = new Rect(width / 2f - 160f, height * 0.7f, 320f, 46f);
                Look.Fill(r, Look.InkSoft);
                Look.Text(new Rect(r.x, r.y + 2f, r.width, 22f), state.ToUpper() + " SECTOR " + s.Name, CenterTiny(), Look.Paper);
                Look.Bar(new Rect(r.x + 14f, r.y + 28f, r.width - 28f, 10f), Mathf.Abs(control), LeaningColor(s));
                return;
            }
        }

        // ---- minimapa ------------------------------------------------------

        private void Map()
        {
            World world = session.Sim.World;
            const float size = 250f;
            float k = size / (float)world.Width;
            float left = width - size - 24f;
            const float top = 16f;
            Rect frame = new Rect(left - 4f, top - 4f, size + 8f, (float)world.Height * k + 8f);
            Look.Fill(frame, new Color(0.35f, 0.3f, 0.22f, 0.75f));
            Look.Frame(frame, new Color(0f, 0f, 0f, 0.6f), 2f);
            int subject = rig.Subject();
            int side = session.Seat == null ? -1 : session.Seat.Side;
            Plan(new PlanView { Area = new Rect(left, top, size, (float)world.Height * k), K = k, Large = false, Side = side, Subject = subject, Hover = -1 });
            if (subject >= 0 && rig.Mode != ViewMode.Free)
            {
                // Hacia dónde mira el jugador.
                Soldier me = session.Sim.Soldiers[subject];
                for (int i = 1; i <= 4; i++) Dot(left + (float)(me.X + me.LookX * i * 3.0) * k, top + (float)(me.Y + me.LookY * i * 3.0) * k, 2f, Look.Gold);
            }
            // Leyenda común, compacta, y cómo abrir el mapa grande.
            float below = frame.yMax + 6f;
            Look.Fill(new Rect(frame.x, below, frame.width, 20f), Look.InkSoft);
            Look.Text(new Rect(frame.x + 6f, below + 1f, frame.width - 12f, 18f), Keys.Name(Act.TacticalMap) + ": mapa táctico" + (session.Seat != null ? " y órdenes" : ""), Look.Tiny, Look.Gold);
            Rect legend = new Rect(frame.x + 6f, below + 26f, frame.width - 12f, 200f);
            Look.Fill(new Rect(frame.x, below + 22f, frame.width, Legend(legend, side, 2, false) + 8f), Look.InkSoft);
            Legend(legend, side, 2, true);
        }

        private static void Dot(float x, float y, float size, Color color)
        {
            Look.Fill(new Rect(x - size / 2f, y - size / 2f, size, size), color);
        }

        private void News()
        {
            for (int i = notices.Count - 1; i >= 0; i--)
            {
                if (Time.time > notices[i].Until) notices.RemoveAt(i);
            }
            float top = height * 0.3f;
            for (int i = 0; i < notices.Count; i++)
            {
                float fade = Mathf.Clamp01(notices[i].Until - Time.time);
                Color c = notices[i].Color;
                Look.Fill(new Rect(24f, top + i * 26f, 6f, 20f), new Color(c.r, c.g, c.b, fade));
                Look.Text(new Rect(38f, top + i * 26f, 460f, 24f), notices[i].Text, Look.Small, new Color(c.r, c.g, c.b, fade));
            }
        }

        /// <summary>
        /// Ayuda de controles con las teclas reales (reasignables). Completa: dos líneas; Reducida: una corta;
        /// Inmersiva: nada. La tecla de interfaz cambia entre los tres modos. El aviso contextual de Fighter
        /// se apila encima en el mismo bloque (HelpBlock), también en Inmersiva.
        /// </summary>
        private void ControlsHelp()
        {
            bool controls = !input.Busy && Prefs.Hud < 2 && session.Seat != null && session.Seat.SoldierId >= 0 && rig.Mode != ViewMode.Free
                            && session.Sim.Soldiers[session.Seat.SoldierId].Alive;
            // La ayuda general de los primeros segundos repite las líneas de controles: con ellas en pantalla, sobra.
            string hint = controls && contextHintGeneric ? null : contextHint;
            if (!controls)
            {
                HelpBlock(hint, null, null, null);
                return;
            }
            Soldier me = session.Sim.Soldiers[session.Seat.SoldierId];
            // Montado, la postura no cuenta (Ctrl izq. mantenido ya no debe decir «Agachado»): lo mismo que el panel de salud.
            string state = (me.Riding >= 0 ? (me.Seat == 0 ? "Conduciendo" : "Pasajero") : StanceName[input.Stance])
                + (me.Riding < 0 && Keys.Held(Act.Run) && me.Speed > 3.5 ? " · corriendo" : "")
                + (rig.Aiming ? " · apuntando" : "")
                + (me.Winded ? " · sin aliento" : "");
            string line1;
            string line2 = null;
            bool riding = me.Riding >= 0;
            string grenade = me.Kind == Arsenal.Assault ? " · " + Keys.Name(Act.Grenade) + ": granada (mira arriba = más lejos)" : "";
            if (riding)
            {
                // Montado: conducir o ir de pasajero. Sin disparar ni correr.
                bool driver = me.Seat == 0;
                line1 = (driver
                    ? "Conducir " + Keys.Name(Act.Forward) + ": acelerar · " + Keys.Name(Act.Back) + ": frenar y marcha atrás · " + Keys.Name(Act.Left) + "/" + Keys.Name(Act.Right) + ": girar"
                    : "Vas de pasajero")
                    + " · " + Keys.Name(Act.Use) + ": bajar (con el camión casi parado)";
                if (Prefs.Hud != 1) line2 = Keys.Name(Act.VehicleCamera) + ": cámara de cabina o de fuera · " + Keys.Name(Act.NextSoldier) + ": otro soldado · " + Keys.Name(Act.Interface) + ": ocultar o reducir esta ayuda";
            }
            else if (Prefs.Hud == 1)
            {
                line1 = Keys.Name(Act.Run) + ": correr · " + Keys.Name(Act.Crouch) + ": agacharse · " + Keys.Name(Act.Prone) + ": tumbarse · " + Keys.Name(Act.Jump) + ": saltar · botón der.: apuntar · "
                      + Keys.Name(Act.Interface) + ": interfaz" + (me.Kind == Arsenal.Assault ? " · " + Keys.Name(Act.Grenade) + ": granada" : "");
            }
            else
            {
                line1 = "Moverse " + Keys.Name(Act.Forward) + Keys.Name(Act.Left) + Keys.Name(Act.Back) + Keys.Name(Act.Right) + " · " + Keys.Name(Act.Run) + ": correr · "
                      + Keys.Name(Act.Crouch) + ": agacharse · " + Keys.Name(Act.Prone) + ": tumbarse · botón der.: apuntar · botón izq.: disparar · "
                      + Keys.Name(Act.Jump) + ": saltar o franquear · " + Keys.Name(Act.Reload) + ": recargar · " + Keys.Name(Act.Primary) + (me.HasSidearm ? "/" + Keys.Name(Act.Sidearm) : "") + ": armas · "
                      + Keys.Name(Act.Gadget1) + (PlayerInput.GadgetName(session.Sim, me, 2) != "" ? "/" + Keys.Name(Act.Gadget2) : "") + ": equipo (" + PlayerInput.GadgetName(session.Sim, me, 1).ToLower()
                      + (PlayerInput.GadgetName(session.Sim, me, 2) != "" ? ", " + PlayerInput.GadgetName(session.Sim, me, 2).ToLower() : "") + ") y clic para usarlo";
                line2 = Keys.Name(Act.TacticalMap) + ": mapa · " + Keys.Name(Act.Mark) + ": marcar (mantener: órdenes) · " + Keys.Name(Act.Scoreboard) + ": marcador · "
                      + Keys.Name(Act.FireMode) + ": modo de disparo · " + Keys.Name(Act.View) + ": primera o tercera persona · " + Keys.Name(Act.NextSoldier) + ": otro soldado · "
                      + Keys.Name(Act.Interface) + ": ayuda" + grenade
                      + " · " + Keys.Name(Act.Use) + ": usar y subir al camión";
            }
            HelpBlock(hint, state.ToUpper(), line1, line2);
        }

        /// <summary>
        /// Ayuda inferior en un solo bloque, apilado de abajo arriba: aviso, estado y controles.
        /// El texto salta de línea dentro de la franja libre entre los paneles de la izquierda (hasta x = 324)
        /// y la munición (desde width - 264), y lleva fondo oscuro para leerse sobre suelo claro y en sombra.
        /// </summary>
        private void HelpBlock(string hint, string state, string line1, string line2)
        {
            if (hint == null && line1 == null) return;
            if (helpStyle == null) helpStyle = new GUIStyle(Look.Tiny) { wordWrap = true, alignment = TextAnchor.UpperCenter };
            float w = Mathf.Clamp(width - 680f, 300f, 1000f);
            float x = (width - w) / 2f;
            string[] texts = { hint, state, line1, line2 };
            Color[] colors = { Look.Gold, Look.Gold, Look.Paper, Look.Paper };
            float[] heights = new float[texts.Length];
            float total = 0f;
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                heights[i] = helpStyle.CalcHeight(new GUIContent(texts[i]), w);
                total += heights[i] + 2f;
            }
            float y = height - 14f - total;
            Look.Fill(new Rect(x - 12f, y - 6f, w + 24f, total + 10f), Look.InkSoft);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                Look.Text(new Rect(x, y, w, heights[i]), texts[i], helpStyle, colors[i]);
                y += heights[i] + 2f;
            }
        }

        /// <summary>Contador de granadas junto a la munición y, apuntando, marca en el suelo de dónde caería la que se lanza.</summary>
        private void Grenades(Soldier me, bool mine, bool immersive)
        {
            bool ready = session.Sim.CanThrow(me);
            Rect box = new Rect(width - 264f, height - 122f - (me.HasSidearm ? 18f : 0f), 240f, 26f);
            Look.Fill(box, Look.InkSoft);
            string text = "Granadas: " + me.Grenades + (mine && me.Grenades > 0 ? "  [" + Keys.Name(Act.Grenade) + "]" : "");
            Look.Text(new Rect(box.x + 12f, box.y + 3f, 220f, 20f), text, Look.Small, me.Grenades == 0 ? Look.Bad : ready ? Look.Paper : Look.PaperDim);
            if (!mine || !rig.Aiming || me.Grenades <= 0 || rig.Mode == ViewMode.Free) return;
            // Mismo cálculo que el núcleo: la distancia pedida, recortada por el primer muro alto.
            double wanted = System.Math.Max(Grenade.MinThrow, System.Math.Min(Grenade.MaxThrow, PlayerInput.GrenadeDistance(rig.Pitch)));
            double wall = session.Sim.World.Reach(me.X, me.Y, me.LookX, me.LookY, wanted);
            double d = wall < wanted ? System.Math.Max(0.5, wall - 1.0) : wanted;
            Vector3 land = session.ToWorld(me.X + me.LookX * d, me.Y + me.LookY * d);
            Vector3 p = rig.OnScreen(land);
            if (p.z <= 0f) return;
            Color c = ready ? new Color(1f, 0.85f, 0.4f, 0.9f) : new Color(1f, 1f, 1f, 0.35f);
            Look.Frame(new Rect(p.x / scale - 9f, p.y / scale - 9f, 18f, 18f), c, 2f);
            Look.Text(new Rect(p.x / scale - 40f, p.y / scale + 10f, 80f, 16f), ((int)d) + " m", CenterTiny(), c);
        }

        private void SpectatorHelp()
        {
            string help = Keys.Name(Act.NextSoldier) + ": seguir a otro soldado · G: cámara automática" + (rig.Director ? " (activa)" : "") + " · B: vista general · "
                        + Keys.Name(Act.Spectate) + ": cámara libre · " + Keys.Name(Act.View) + ": primera o tercera persona · 1, 2, 3: velocidad (" + session.TimeScale + "×) · F1: IA · Esc: pausa";
            Look.Text(new Rect(24f, height - 40f, width - 48f, 22f), help, Look.Tiny, new Color(1f, 1f, 1f, 0.75f));
        }

        // ---- despliegue -----------------------------------------------------

        /// <summary>
        /// Pantalla de despliegue: mapa táctico con las escuadras propias y lista de soldados.
        /// first: antes de entrar en la batalla, que espera; si no, tras caer o con la tecla de despliegue.
        /// </summary>
        /// <summary>
        /// Despliegue, al estilo de los shooters de escuadras: a la izquierda el mapa con las escuadras y debajo
        /// sus plazas; a la derecha las clases con su retrato y sus plazas libres, el equipo de la elegida con la
        /// silueta del arma, y el botón de desplegar (o Espacio).
        /// </summary>
        private void Deployment(bool first)
        {
            Simulation sim = session.Sim;
            int side = session.Seat.Side;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.02f, 0.022f, 0.02f, first ? 0.7f : 0.55f));
            MatchConfig config = session.Scenario.Config;

            // Cabecera.
            Look.Text(new Rect(48f, 22f, 600f, 54f), "DESPLIEGUE", Look.Title, Look.Paper);
            string goal = config.Training
                ? "Despliega con el jefe (★) si quieres practicar órdenes."
                : config.Offensive
                ? (config.Attacker == side ? "Atacáis: tomad los sectores de cada fase antes de que se acabe el tiempo." : "Defendéis: aguantad los sectores hasta que el enemigo se quede sin tiempo o sin refuerzos.")
                : "Conquista: tomad y mantened más sectores que el enemigo hasta agotar sus refuerzos.";
            Look.Text(new Rect(50f, 74f, 1100f, 20f), "<color=" + Look.Hex(Look.Side[side]) + ">" + SideName[side].ToUpper() + "</color>   " + GameSession.MapName(session.Scenario).ToUpper() + "   ·   " + goal, Look.Small, Look.PaperDim);
            if (!first && session.Seat.SoldierId < 0)
            {
                int left = Mathf.Max(0, session.Seat.WaitingUntil - sim.Tick + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond;
                Look.Text(new Rect(width - 548f, 22f, 500f, 30f), "HAS CAÍDO", Look.RightMid(Look.Label), Look.Bad);
                Look.Text(new Rect(width - 548f, 40f, 500f, 50f), "REAPARICIÓN EN " + left + " s", Look.RightMid(Look.Heading), Look.Paper);
            }

            const float column = 440f;
            float colX = width - column - 48f;

            // Mapa táctico.
            World world = sim.World;
            float mapWidth = Mathf.Min(colX - 48f - 32f, 900f);
            float k = mapWidth / (float)world.Width;
            float maxMap = height - 116f - 330f;
            if ((float)world.Height * k > maxMap) k = maxMap / (float)world.Height;
            Rect map = new Rect(48f, 116f, (float)world.Width * k, (float)world.Height * k);
            Look.Fill(new Rect(map.x - 4f, map.y - 4f, map.width + 8f, map.height + 8f), Look.Ink);
            // F03-031: la misma planta que el minimapa y el mapa táctico.
            Plan(new PlanView { Area = map, K = k, Large = true, Side = side, Subject = session.Seat.SoldierId, Hover = -1 });
            Look.Corners(new Rect(map.x - 4f, map.y - 4f, map.width + 8f, map.height + 8f), Look.LineStrong, 14f, 2f);
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != side || q.AliveCount == 0) continue;
                float qx = map.x + (float)q.CenterX * k;
                float qy = map.y + (float)q.CenterY * k;
                bool chosen = session.WantedSquad == q.Index;
                Rect marker = new Rect(qx - 14f, qy - 14f, 28f, 28f);
                bool over = marker.Contains(Event.current.mousePosition);
                Look.Fill(marker, chosen ? Look.Accent : over ? Look.Paper : new Color(0.05f, 0.05f, 0.05f, 0.85f));
                Look.Frame(marker, chosen ? Look.Accent : Look.Side[side], 2f);
                Look.Text(marker, (q.Index + 1).ToString(), CenterBold(), chosen || over ? Look.Ink : Look.Paper);
                if (GUI.Button(marker, "", GUIStyle.none))
                {
                    session.WantedSquad = chosen ? -1 : q.Index;
                    session.ApplyDeploymentPreferences();
                    Look.PlayClick();
                }
            }

            // Escuadras y sus soldados, en tarjetas debajo del mapa.
            Rect strip = new Rect(48f, map.yMax + 22f, colX - 48f - 32f, height - 96f - map.yMax - 22f);
            Look.Section(new Rect(strip.x, strip.y, strip.width, 20f), "Escuadras · pulsa una plaza para entrar en ella");
            SquadStrip(sim, side, first, new Rect(strip.x, strip.y + 28f, strip.width, strip.height - 28f));

            // Clases.
            List<int> classes = new List<int> { -1 };
            foreach (Soldier slot in sim.Soldiers)
            {
                if (slot.Side == side && !classes.Contains(slot.Kind)) classes.Add(slot.Kind);
            }
            int kind = classes.Contains(session.WantedKind) ? session.WantedKind : -1;
            Look.Section(new Rect(colX, 116f, column, 20f), "Clase");
            float rowH = Mathf.Min(54f, (height - 116f - 28f - 330f) / classes.Count);
            float ry = 144f;
            foreach (int c in classes)
            {
                if (ClassRow(sim, side, c, c == kind, new Rect(colX, ry, column, rowH - 4f)))
                {
                    session.WantedKind = c;
                    if (c > 0) session.WantLeader = c == Arsenal.Officer;
                    session.ApplyDeploymentPreferences();
                }
                ry += rowH;
            }

            // Equipo de la clase elegida.
            Rect gear = new Rect(colX, ry + 10f, column, height - 96f - ry - 10f - 10f);
            Loadout(sim, side, kind, gear);

            // Despliegue.
            string label2 = session.WantedSquad >= 0 ? "Desplegar · escuadra " + (session.WantedSquad + 1) : "Desplegar";
            if (!first && session.Seat.SoldierId >= 0 && !config.Training) label2 = "Guardar para reaparecer";
            if (Look.Primary(new Rect(colX, height - 78f, column, 56f), label2, Keys.Name(Act.Jump))) Join(first, -1);
            // Como en Battlefield: Espacio despliega desde esta pantalla (también tras caer).
            Event key = Event.current;
            if (key.type == EventType.KeyDown && key.keyCode == Prefs.Keys[(int)Act.Jump] && !SettingsPanel.Capturing)
            {
                key.Use();
                Join(first, -1);
            }
            float bx = 48f;
            if (first && Look.Button(new Rect(bx, height - 70f, 200f, 44f), "‹  Volver al menú", false, false, Look.Small)) session.EndBattle();
            if (!first && session.Seat.SoldierId >= 0 && Look.Button(new Rect(bx, height - 70f, 200f, 44f), "‹  Cerrar (Esc)", false, false, Look.Small)) input.OpenDeployment(false);
            Look.Text(new Rect(bx + 220f, height - 70f, colX - bx - 250f, 44f), SlotSummary(sim, side), Look.Mid(Look.Tiny), Look.PaperDim);
        }

        /// <summary>Fila de la lista de clases: retrato, nombre, arma y plazas libres. Devuelve true al pulsarla.</summary>
        private bool ClassRow(Simulation sim, int side, int kind, bool selected, Rect r)
        {
            bool over = r.Contains(Event.current.mousePosition);
            Look.Fill(r, selected ? Look.Paper : over ? new Color(1f, 1f, 1f, 0.12f) : new Color(0.04f, 0.044f, 0.042f, 0.78f));
            if (!selected) Look.Frame(r, over ? Look.LineStrong : Look.Line, 1f);
            Color ink = selected ? new Color(0.06f, 0.06f, 0.058f) : Look.Paper;
            Color dim = selected ? new Color(0.06f, 0.06f, 0.058f, 0.65f) : Look.PaperDim;
            float tx = r.x + 14f;
            if (kind >= 0)
            {
                Texture2D portrait = Look.Icon("Clases/" + ClassName[kind]);
                if (portrait != null)
                {
                    Rect pr = new Rect(r.x + 4f, r.y + 2f, r.height * 0.9f, r.height - 4f);
                    Color before = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, before.a);
                    GUI.DrawTextureWithTexCoords(pr, portrait, new Rect(0.18f, 0.62f, 0.64f, 0.36f));
                    GUI.color = before;
                    tx = pr.xMax + 12f;
                }
            }
            string name = kind < 0 ? "Cualquiera" : ClassName[kind];
            string weapon = kind < 0 ? "Donde haya plaza" : sim.Arsenal.Get(side, kind).Name;
            Look.Text(new Rect(tx, r.y + 4f, r.width - tx + r.x - 80f, r.height * 0.55f), name.ToUpperInvariant(), Look.Mid(ClassStyle()), ink);
            Look.Text(new Rect(tx, r.y + r.height * 0.52f, r.width - tx + r.x - 80f, r.height * 0.42f), weapon, Look.Mid(Look.Tiny), dim);
            if (kind >= 0)
            {
                int free = 0, total = 0;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side != side || s.Kind != kind) continue;
                    total++;
                    if (s.Alive && s.ControllerId == Soldier.AiController) free++;
                }
                Look.Text(new Rect(r.xMax - 84f, r.y, 70f, r.height), free + "/" + total, Look.RightMid(ClassStyle()), free > 0 ? ink : (selected ? new Color(0.6f, 0.15f, 0.1f) : Look.Bad));
            }
            if (selected) Look.Fill(new Rect(r.x, r.y, 4f, r.height), Look.Accent);
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed) Look.PlayClick();
            return pressed;
        }

        private GUIStyle classStyle;

        private GUIStyle ClassStyle()
        {
            if (classStyle == null) classStyle = new GUIStyle(Look.Heading) { fontSize = 21 };
            return classStyle;
        }

        /// <summary>Tarjetas de escuadra con sus plazas. Una plaza libre se pulsa para entrar con ese soldado.</summary>
        private void SquadStrip(Simulation sim, int side, bool first, Rect area)
        {
            const float cardW = 210f;
            float slotH = 30f;
            int count = 0;
            foreach (Squad q in sim.Squads) if (q.Side == side) count++;
            float contentW = count * (cardW + 10f);
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0f, 0f, Mathf.Max(area.width - 4f, contentW), area.height - 18f));
            float x = 0f;
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != side) continue;
                bool chosen = session.WantedSquad == q.Index;
                Rect card = new Rect(x, 0f, cardW, area.height - 20f);
                Look.Fill(card, new Color(0.04f, 0.044f, 0.042f, 0.8f));
                Look.Frame(card, chosen ? Look.Accent : Look.Line, chosen ? 2f : 1f);
                Rect head = new Rect(card.x, card.y, card.width, 44f);
                if (head.Contains(Event.current.mousePosition)) Look.Fill(head, new Color(1f, 1f, 1f, 0.06f));
                Look.Text(new Rect(card.x + 12f, card.y + 4f, card.width - 24f, 22f), "ESCUADRA " + (q.Index + 1), Look.Mid(Look.Label), chosen ? Look.Accent : Look.Paper);
                Look.Text(new Rect(card.x + 12f, card.y + 22f, card.width - 24f, 18f), TacticalPicture.OrderText(sim, q) + " · " + q.AliveCount + " en pie", Look.Tiny, Look.PaperDim);
                if (GUI.Button(head, "", GUIStyle.none))
                {
                    session.WantedSquad = chosen ? -1 : q.Index;
                    session.ApplyDeploymentPreferences();
                    Look.PlayClick();
                }
                slotH = Mathf.Clamp((card.height - 50f) / Mathf.Max(1, q.Members.Length), 16f, 30f);
                for (int i = 0; i < q.Members.Length; i++)
                {
                    Soldier s = q.Members[i];
                    Rect b = new Rect(card.x + 6f, card.y + 48f + i * slotH, card.width - 12f, slotH - 3f);
                    bool free = s.Alive && s.ControllerId == Soldier.AiController;
                    bool over = free && b.Contains(Event.current.mousePosition);
                    Look.Fill(b, over ? new Color(1f, 1f, 1f, 0.14f) : new Color(1f, 1f, 1f, 0.035f));
                    Color c = !s.Alive ? Look.Pending : s.ControllerId != Soldier.AiController ? Look.Gold : Look.Paper;
                    Look.Text(new Rect(b.x + 8f, b.y, b.width - 70f, b.height), ClassName[s.Kind] + (s.Role == Role.Leader ? "  ★" : "") + (s.ControllerId == GameSession.PlayerId ? "  (tú)" : ""), Look.Mid(Look.Small), c);
                    if (s.Alive) Look.Bar(new Rect(b.xMax - 56f, b.y + b.height / 2f - 2f, 48f, 4f), (float)s.Health / 100f, s.Health > 35 ? Look.Good : Look.Bad);
                    else Look.Text(new Rect(b.xMax - 60f, b.y, 52f, b.height), "caído", Look.RightMid(Look.Tiny), Look.Pending);
                    if (free && GUI.Button(b, "", GUIStyle.none))
                    {
                        Look.PlayClick();
                        session.WantedSquad = q.Index;
                        session.WantedKind = s.Kind;
                        session.WantLeader = s.Role == Role.Leader;
                        Join(first, s.Id);
                    }
                }
                x += cardW + 10f;
            }
            GUI.EndScrollView();
        }

        /// <summary>Función de cada clase en una línea, en el orden de Arsenal.</summary>
        private static readonly string[] ClassRole =
        {
            "Combatiente principal: ocupa y sostiene el terreno",
            "Fuego de cobertura con ametralladora y munición para la escuadra",
            "Combate cercano: entra en patios y casas",
            "Cura, reanima y mantiene en pie a la escuadra",
            "Fortifica: levanta sacos terreros en los anclajes",
            "Precisión a distancia y aviso de amenazas",
            "Manda la escuadra: órdenes y objetivos",
        };

        private static readonly string[] ClassSpecial =
        {
            "Más cargadores de reserva que nadie",
            "Caja de munición (ranura 4) que reparte cargadores y granadas; rehace barricadas",
            "Granadas; el subfusil manda a menos de 40 m",
            "Caja de curas (ranura 4) y una reanimación por vida",
            "Sacos terreros y una granada de mano",
            "Visor y prismáticos; marca a su escuadra lo que ve",
            "Órdenes con Q mantenida o el mapa (M); prismáticos",
        };

        /// <summary>
        /// Equipo de la clase elegida: silueta grande del arma principal (con su alternativa, si la hay), pistola,
        /// ranuras 3 y 4, granadas y lo que la hace especial. Debajo, la función (fila o jefe) y si hay plaza.
        /// </summary>
        private void Loadout(Simulation sim, int side, int kind, Rect r)
        {
            if (r.height < 60f) return;
            Look.Panel(r);
            float x = r.x + 18f, w = r.width - 36f, y = r.y + 14f;
            if (kind < 0)
            {
                Look.Section(new Rect(x, y, w, 20f), "Equipo");
                Look.Text(new Rect(x, y + 30f, w, 60f), "Entras donde haya plaza, con la escuadra elegida. Elige una clase para ver su equipo.", Look.Small, Look.PaperDim);
                RoleAndSlot(sim, side, kind, new Rect(x, r.yMax - 52f, w, 40f));
                return;
            }
            Soldier sample = null;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side == side && s.Kind == kind) { sample = s; break; }
            }
            if (sample == null) return;
            Look.Section(new Rect(x, y, w, 20f), ClassName[kind] + " · " + ClassRole[kind], Look.Gold);
            y += 28f;

            // Arma principal, con la silueta del modelo y el selector de alternativa.
            Weapon alternative = sim.Arsenal.GetAlternative(side, kind);
            Weapon primary = session.WantedVariant == 1 && alternative != null ? alternative : sim.Arsenal.Get(side, kind);
            float iconH = Mathf.Clamp(r.height * 0.22f, 40f, 96f);
            Look.Image(new Rect(x, y, w, iconH), Look.WeaponIcon(primary.Name), new Color(1f, 1f, 1f, 0.92f));
            y += iconH + 2f;
            Look.Text(new Rect(x, y, w - 150f, 24f), primary.Name.ToUpperInvariant(), Look.Mid(ClassStyle()), Look.Paper);
            Look.Text(new Rect(x + w - 150f, y, 150f, 24f), Simulation.SpareMagazines(kind) + " cargadores de reserva", Look.RightMid(Look.Tiny), Look.PaperDim);
            y += 26f;
            if (alternative != null && r.height > 260f)
            {
                int step = Look.Stepper(new Rect(x, y, w, 34f), "Arma principal", primary.Name);
                if (step != 0) session.WantedVariant = 1 - session.WantedVariant;
                y += 40f;
            }

            // Resto del equipo, en ranuras numeradas como en el juego.
            string tool1 = PlayerInput.GadgetName(sim, sample, 1);
            string tool2 = PlayerInput.GadgetName(sim, sample, 2);
            // Si el panel es bajo (pantallas 16:10 o 4:3), las ranuras se ponen en dos columnas.
            List<string[]> slots = new List<string[]> { new[] { "2", sample.HasSidearm ? sample.Secondary.Name : "—" } };
            if (!string.IsNullOrEmpty(tool1)) slots.Add(new[] { "3", tool1 });
            if (!string.IsNullOrEmpty(tool2)) slots.Add(new[] { "4", tool2 });
            if (sample.Grenades > 0) slots.Add(new[] { Keys.Name(Act.Grenade), "Granadas × " + sample.Grenades });
            bool two = y + slots.Count * 30f > r.yMax - 56f;
            float sw = two ? (w - 8f) / 2f : w;
            for (int i = 0; i < slots.Count; i++)
            {
                float sx = two && i % 2 == 1 ? x + sw + 8f : x;
                float sy = two ? y + (i / 2) * 30f : y + i * 30f;
                if (sy + 26f > r.yMax - 54f) break;
                GearSlot(sx, sy, sw, slots[i][0], slots[i][1]);
            }
            y += (two ? (slots.Count + 1) / 2 : slots.Count) * 30f;
            if (y + 40f < r.yMax - 56f) Look.Text(new Rect(x, y + 4f, w, 36f), ClassSpecial[kind], Look.Tiny, Look.PaperDim);
            RoleAndSlot(sim, side, kind, new Rect(x, r.yMax - 52f, w, 40f));
        }

        private static float GearSlot(float x, float y, float w, string key, string what)
        {
            Look.Fill(new Rect(x, y, w, 26f), new Color(1f, 1f, 1f, 0.035f));
            Look.Key(x + 4f, y + 2f, key);
            Look.Text(new Rect(x + 44f, y, w - 50f, 26f), what, Look.Mid(Look.Small), Look.Paper);
            return y + 30f;
        }

        /// <summary>Función (fila o jefe) y qué pasará al pedir esta clase.</summary>
        private void RoleAndSlot(Simulation sim, int side, int kind, Rect r)
        {
            float half = r.width * 0.5f;
            GUI.enabled = session.WantedKind <= 0;
            int roleStep = Look.Stepper(new Rect(r.x, r.y, half - 6f, r.height), "Función", session.WantLeader ? "Jefe" : "Fila");
            GUI.enabled = true;
            if (roleStep != 0)
            {
                session.WantLeader = !session.WantLeader;
                session.ApplyDeploymentPreferences();
            }
            string note = kind < 0 ? "Cualquier plaza libre" : SlotState(sim, side, kind);
            Look.Text(new Rect(r.x + half + 6f, r.y, half - 6f, r.height), note, Look.Mid(Look.Tiny), note.StartsWith("Libre") ? Look.Good : Look.Gold);
        }

        /// <summary>Resumen de plazas libres por clase, en el orden de la plantilla.</summary>
        private static string SlotSummary(Simulation sim, int side)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder("Plazas libres: ");
            for (int kind = 0; kind < ClassName.Length; kind++)
            {
                int total = 0, free = 0;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side != side || s.Kind != kind) continue;
                    total++;
                    if (s.Alive && s.ControllerId == Soldier.AiController) free++;
                }
                if (total == 0) continue;
                if (text.Length > 15) text.Append(" · ");
                text.Append(ClassName[kind]).Append(' ').Append(free).Append('/').Append(total);
            }
            return text.ToString();
        }

        /// <summary>Qué pasará al pedir esta clase: si hay plaza, en qué escuadra; si no, por qué.</summary>
        private static string SlotState(Simulation sim, int side, int kind)
        {
            int free = 0, fallen = 0, total = 0, squad = -1;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side != side || s.Kind != kind) continue;
                total++;
                if (!s.Alive) fallen++;
                else if (s.ControllerId == Soldier.AiController)
                {
                    free++;
                    if (squad < 0) squad = s.SquadIndex;
                }
            }
            if (free > 0) return "Libre: " + ClassName[kind] + " en la escuadra " + (squad + 1) + (total == 1 ? " (plaza única)" : "");
            if (fallen > 0) return ClassName[kind] + ": plaza caída, vuelve a estar libre al reaparecer";
            return ClassName[kind] + ": plaza ocupada por otro jugador; entrarás con otra clase";
        }

        private void Join(bool first, int soldierId)
        {
            // En el entrenamiento se cambia de clase al momento, sin esperar a caer.
            if (!first && soldierId < 0 && session.Seat.SoldierId >= 0 && session.Scenario.Config.Training) session.Redeploy();
            else if (first || session.Seat.SoldierId < 0 || soldierId >= 0) session.Deploy(soldierId);
            input.OpenDeployment(false);
            input.Resume();
        }

        // ---- pausa y resultados ----------------------------------------------

        private void Pause()
        {
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.04f, 0.035f, 0.03f, 0.6f));
            if (settingsOpen)
            {
                Rect panel = new Rect(width / 2f - 460f, 90f, 920f, 720f);
                Look.Panel(panel);
                Look.Text(new Rect(panel.x + 24f, panel.y + 16f, 400f, 34f), "CONFIGURACIÓN", Look.Heading, Look.Paper);
                SettingsPanel.Draw(new Rect(panel.x + 24f, panel.y + 64f, panel.width - 48f, panel.height - 140f));
                if (Look.Button(new Rect(panel.x + 24f, panel.yMax - 64f, 240f, 44f), "‹ Volver")) settingsOpen = false;
                return;
            }
            Rect box = new Rect(width / 2f - 220f, height / 2f - 280f, 440f, 560f);
            Look.Panel(box);
            Look.Text(new Rect(box.x + 30f, box.y + 20f, 380f, 50f), "PAUSA", Look.Title, Look.Paper);
            Look.Text(new Rect(box.x + 32f, box.y + 72f, 380f, 22f), GameSession.MapName(session.Scenario) + " · " + GameSession.ModeName(session.Scenario), Look.Small, Look.Gold);
            float y = box.y + 110f;
            float w = box.width - 60f;
            if (Look.Primary(new Rect(box.x + 30f, y, w, 46f), "Continuar", "Esc")) input.Resume();
            y += 54f;
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Configuración")) settingsOpen = true;
            y += 50f;
            if (session.Seat != null && Look.Button(new Rect(box.x + 30f, y, w, 42f), "Cambiar de clase o escuadra"))
            {
                input.Resume();
                input.OpenDeployment(true);
            }
            if (session.Seat != null) y += 50f;
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Guardar la batalla (F5)")) session.SaveBattle();
            y += 50f;
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Cargar la batalla (F9)", false, !GameSession.HasSave())) session.LoadBattle();
            y += 50f;
            if (session.Seat == null)
            {
                if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Velocidad: " + session.TimeScale + "×")) session.TimeScale = session.TimeScale >= 4f ? 1f : session.TimeScale * 2f;
                y += 50f;
            }
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Reiniciar con la misma semilla")) session.Restart();
            y += 50f;
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Abandonar y volver al menú")) session.EndBattle();
        }

        private void Results()
        {
            Simulation sim = session.Sim;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.04f, 0.035f, 0.03f, 0.7f));
            int side = session.Seat == null ? -1 : session.Seat.Side;
            string title;
            Color color;
            if (sim.Winner < 0) { title = "EMPATE"; color = Look.Paper; }
            else if (side < 0) { title = "VENCEN LOS " + SideName[sim.Winner].ToUpper(); color = Look.Side[sim.Winner]; }
            else if (sim.Winner == side) { title = "VICTORIA"; color = Look.Gold; }
            else { title = "DERROTA"; color = Look.Bad; }
            Rect box = new Rect(width / 2f - 480f, 90f, 960f, 700f);
            Look.Panel(box);
            Look.Text(new Rect(box.x + 40f, box.y + 24f, 880f, 90f), title, Look.Huge, color);
            int seconds = sim.Tick / Simulation.TicksPerSecond;
            Look.Text(new Rect(box.x + 44f, box.y + 120f, 880f, 26f), "Motivo: " + sim.EndReason + " · duración " + Records.Duration(seconds) + " · " + GameSession.MapName(session.Scenario) + " (" + GameSession.ModeName(session.Scenario).ToLower() + ")", Look.Body, Look.PaperDim);

            float y = box.y + 180f;
            // Bajas de cada bando.
            for (int s = 0; s < 2; s++)
            {
                float x = box.x + 44f + s * 440f;
                Look.Text(new Rect(x, y, 400f, 26f), SideName[s].ToUpper(), Look.Heading, Look.Side[s]);
                Look.Text(new Rect(x, y + 34f, 400f, 24f), "Bajas: " + session.Tally.Fallen[s] + " · refuerzos restantes: " + sim.Reinforcements[s] + " · sectores: " + sim.SectorsOwned(s), Look.Small, Look.Paper);
            }
            y += 90f;
            Tally t = session.Tally;
            if (side >= 0)
            {
                Look.Fill(new Rect(box.x + 40f, y, 880f, 2f), Look.Accent);
                y += 14f;
                Look.Text(new Rect(box.x + 44f, y, 880f, 26f), "TU ACTUACIÓN", Look.Small, Look.Gold);
                y += 30f;
                float accuracy = t.Shots > 0 ? t.Hits * 100f / t.Shots : 0f;
                string[] labels = { "Enemigos abatidos", "Caídas", "Disparos", "Precisión" };
                string[] values = { t.Kills.ToString(), t.Deaths.ToString(), t.Shots.ToString(), accuracy.ToString("0") + " %" };
                for (int i = 0; i < labels.Length; i++)
                {
                    float x = box.x + 44f + i * 220f;
                    Look.Text(new Rect(x, y, 210f, 20f), labels[i], Look.Small, Look.PaperDim);
                    Look.Text(new Rect(x, y + 20f, 210f, 44f), values[i], Look.Title, Look.Paper);
                }
                y += 86f;
                if (t.Record != null)
                {
                    Look.Text(new Rect(box.x + 44f, y, 880f, 26f), "+" + t.Record.Experience + " de experiencia · rango: " + Records.Rank() + " (" + Records.Experience + ")", Look.Body, Look.Gold);
                    Look.Bar(new Rect(box.x + 44f, y + 32f, 500f, 10f), Records.RankProgress(), Look.Accent);
                    if (t.Record.Medals != "") Look.Text(new Rect(box.x + 44f, y + 50f, 880f, 26f), "Nueva condecoración: " + t.Record.Medals, Look.Body, Look.Good);
                }
            }
            else
            {
                Look.Text(new Rect(box.x + 44f, y, 880f, 26f), "Batalla observada: no se anota en el historial.", Look.Body, Look.PaperDim);
            }
            float by = box.yMax - 76f;
            if (Look.Primary(new Rect(box.x + 40f, by, 280f, 50f), "Revancha")) session.Restart();
            if (Look.Button(new Rect(box.x + 340f, by, 280f, 50f), "Volver al menú")) session.EndBattle();
        }
    }
}
