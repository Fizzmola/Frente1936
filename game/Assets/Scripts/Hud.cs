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
                if (v.Flying) text = "[" + Keys.Name(Act.Use) + "] Saltar en paracaídas";
                else if (Mathf.Abs((float)v.Speed) > 1.5f) text = "Frena para bajar";
                else if (sim.ExitPoint(me) == null) text = "No hay sitio para bajar";
                else text = "[" + Keys.Name(Act.Use) + "] Bajar";
                text += "  ·  [" + Keys.Name(Act.VehicleCamera) + "] cámara";
                if (me.Seat == 0) text += v.Model.Flies ? "  ·  pilotas" : v.Model.Fixed ? "  ·  apuntas" : v.Model.Engine ? "  ·  conduces" : "  ·  pedaleas";
                if (v.Model.Armed) ArmedPanel(sim, me, v);
                // Velocímetro: m/s del núcleo a km/h. En el tanque y el avión va con lo demás, sin tapar la mira.
                if (!v.Model.Armed)
                {
                int kmh = Mathf.RoundToInt(Mathf.Abs((float)v.Speed) * 3.6f);
                Rect meter = new Rect(width / 2f - 70f, height - 150f, 140f, 54f);
                Look.Fill(meter, Look.InkSoft);
                Look.Text(new Rect(meter.x, meter.y + 2f, meter.width, 34f), kmh + " km/h" + (v.Speed < -0.1 ? " R" : ""), CenterTiny(), Look.Paper);
                Look.Bar(new Rect(meter.x + 10f, meter.y + 40f, meter.width - 20f, 6f), Mathf.Clamp01(Mathf.Abs((float)v.Speed) / (float)v.Model.MaxSpeed), Look.Gold);
                }
            }
            else
            {
                foreach (double[] z in sim.World.SafeZones)
                    if ((int)z[3] != me.Side && (me.X - z[0]) * (me.X - z[0]) + (me.Y - z[1]) * (me.Y - z[1]) < (z[2] + 8.0) * (z[2] + 8.0)) text = "Salida del enemigo: no se puede pasar";
                Vehicle near = sim.MountableBy(me);
                if (near != null) text = "[" + Keys.Name(Act.Use) + "] Subir " + near.Model.To;
            }
            if (text == null) return;
            Rect box = new Rect(24f, height - 168f, me.Riding >= 0 && sim.World.Vehicles[me.Riding].Flying ? 420f : 320f, 30f);
            Look.Fill(box, Look.InkSoft);
            Look.Text(new Rect(box.x + 12f, box.y + 4f, box.width - 20f, 22f), text, Look.Small, Look.Paper);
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
        /// <summary>Tarjeta de controles abierta con la tecla de interfaz.</summary>
        private bool showControls;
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
            // Diagnóstico de la IA: Ctrl + D (sin teclas de función).
            if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.D)) diagnosis = !diagnosis;
            if (!diagnosis) watch = null;
            else
            {
                if (watch == null || watch.Simulation != session.Sim) watch = new BotWatch(session.Sim);
                watch.Observe();
            }
            // La tecla de interfaz abre y cierra la tarjeta de controles; el modo de interfaz se elige en Opciones.
            if (Keys.Down(Act.Interface)) showControls = !showControls;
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
            if (session.Sim.Modern) Calls(e);
            if (session.InMenu) return;
            int me = rig.Subject();
            bool enemyHit = (e.Type == GameEvent.Hit || e.Type == GameEvent.Death || e.Type == GameEvent.Headshot)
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
            else if (e.Type == GameEvent.Surrendered)
            {
                Soldier gone = session.Sim.Soldiers[e.A];
                if (me >= 0 && gone.SquadIndex == session.Sim.Soldiers[me].SquadIndex && gone.Side == session.Sim.Soldiers[me].Side) Tell("Un compañero de tu escuadra se ha entregado", new Color(1f, 0.75f, 0.5f));
            }
            else if (e.Type == GameEvent.Headshot)
            {
                if (enemyHit) Tell("Tiro en la cabeza", Look.Gold);
                else if (e.A == me) Tell("Tiro en la cabeza · no te pueden reanimar", Look.Bad);
            }
            else if (e.Type == GameEvent.Revived && e.A == me)
            {
                Tell(session.Sim.Modern ? "Un compañero te ha levantado" : "Un sanitario te ha reanimado", Look.Good);
            }
            else if (e.Type == GameEvent.Revived && e.B == me)
            {
                Tell("Compañero reanimado", Look.Good);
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
            else if (e.Type == GameEvent.GunTaken)
            {
                Vehicle gun = session.Sim.World.Vehicles[e.A];
                Tell(SideName[e.B] + " tienen el cañón" + (gun.Flag >= 0 ? " · " + session.Sim.World.Sectors[gun.Flag].Name : ""), Look.Side[e.B]);
            }
            else if (OnModern(e, me)) { }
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
            // El tamaño elegido vale para el combate; los mapas y paneles a pantalla completa van siempre al suyo.
            bool panels = session.AwaitingDeploy || input.Busy || session.Paused || session.Sim.Finished || (session.Seat != null && session.Seat.SoldierId < 0 && session.Seat.HandOverTick < 0);
            float zoom = panels ? 1f : Prefs.HudScale;
            scale = Screen.height / 900f * zoom;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            width = Screen.width / scale;
            height = 900f / zoom;
            bool waiting = session.Seat != null && session.Seat.SoldierId < 0 && rig.Mode != ViewMode.Free && !session.Sim.Finished && session.Seat.HandOverTick < 0;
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
                HandOver();
                if (Keys.Held(Act.Scoreboard) && !input.Busy && session.Seat != null) Scoreboard();
                if (!waiting) ControlsHelp();
                if (full && !input.MapOpen && !input.FireMapOpen) Map();
                News();
                Capture();
                if (session.Sim.Finished) Results();
                else if (session.Paused) Pause();
                else if (waiting || (input.Deploying && session.Seat != null)) Deployment(false);
                else if (input.MapOpen) TacticalMap();
                else if (input.FireMapOpen && input.Controlling()) MortarMap();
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
            Look.Glass(new Rect(cx - 80f, band.y, 160f, band.height), 12f, 0.6f);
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
            // Con nombres largos, las fichas se separan para que no se pisen.
            float gap = count > 5 ? 24f : 6f, x0 = cx - (count * (chip + gap) - gap) / 2f;
            for (int i = 0; i < count; i++)
            {
                Sector s = sim.World.Sectors[i];
                Rect r = new Rect(x0 + i * (chip + gap), 70f, chip, chip);
                Color c = !s.Active ? new Color(0.35f, 0.35f, 0.35f, 0.7f) : s.Owner < 0 ? new Color(0.85f, 0.85f, 0.8f, 0.85f) : Look.Side[s.Owner];
                Look.Round(r, new Color(0f, 0f, 0f, 0.55f), 10f);
                float k = Mathf.Abs((float)s.Control);
                Color fillColor = TacticalPicture.Leaning(s) < 0 ? c : Look.Side[TacticalPicture.Leaning(s)];
                float fh = (chip - 6f) * k;
                if (fh >= 2f) Look.Round(new Rect(r.x + 3f, r.yMax - 3f - fh, chip - 6f, fh), new Color(fillColor.r, fillColor.g, fillColor.b, s.Active ? 0.75f : 0.3f), 7f);
                Look.Outline(r, c, 10f);
                Look.Outline(new Rect(r.x + 0.5f, r.y + 0.5f, r.width - 1f, r.height - 1f), c, 10f);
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
            return Keys.Name(PlayerInput.GadgetKey(slot)) + " y clic";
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
        private string Tag(Sector s)
        {
            return s.Tag(session.Sim.World.Sectors);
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
            Look.Pill(new Rect(cx - span / 2f, top, span, 24f), new Color(0f, 0f, 0f, 0.35f));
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
                Look.Text(new Rect(x - 20f, top + 22f, 40f, 20f), Tag(s), CenterBold(), c);
            }
        }

        /// <summary>Rombo con la letra y la distancia de cada objetivo; y quién es de tu escuadra.</summary>
        private void Markers()
        {
            int subject = rig.Subject();
            Vector3 eye = rig.CameraTransform.position;
            edges.Clear();
            foreach (Sector s in session.Sim.World.Sectors)
            {
                if (!s.Active) continue;
                Vector3 at = session.ToWorld(s.X, s.Y) + Vector3.up * 10f;
                Vector3 p = rig.OnScreen(at);
                if (p.z < 0f) continue;
                float x = p.x / scale;
                float y = Mathf.Clamp(p.y / scale, 150f, height - 200f);
                Color c = s.Owner < 0 ? Look.Neutral : Look.Side[s.Owner];
                // Cerca de donde se mira, entero; a los lados, pequeño y sin nombre. Los que caen encima de otro no se dibujan.
                bool covered = false;
                foreach (Vector2 q in edges) covered |= Mathf.Abs(q.x - x) < 30f && Mathf.Abs(q.y - y) < 40f;
                if (covered) continue;
                edges.Add(new Vector2(x, y));
                bool looked = Mathf.Abs(x - width / 2f) < width * 0.13f;
                float size = looked ? 13f : 9f, far = Mathf.Clamp(Vector3.Distance(eye, at) / 600f, 0f, 1f), alpha = (looked ? 0.95f : 0.6f) - 0.25f * far;
                c.a = alpha;
                Look.Disc(x, y, size, new Color(0f, 0f, 0f, 0.5f * alpha));
                Look.Ring(x, y, size, c);
                Rect r = new Rect(x - 15f, y - 13f, 30f, 26f);
                Look.Text(r, Tag(s), looked ? CenterBold() : CenterTiny(), c);
                if (!looked) continue;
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
                // Punto pequeño que se apaga con la distancia y, tras una pared, apenas se insinúa.
                bool seen = distance < 60f && session.Sim.World.LineOfSight(me.X, me.Y, s.X, s.Y);
                c.a *= (seen ? 1f : 0.35f) * Mathf.Lerp(1f, 0.45f, distance / 90f);
                if (!seen && !mate) continue;
                Look.Disc(p.x / scale, p.y / scale, mate ? 4f : 3f, new Color(0f, 0f, 0f, c.a * 0.6f));
                Look.Disc(p.x / scale, p.y / scale, mate ? 3f : 2.2f, c);
                if (mate && me.IsMedic && s.Health < 60.0 && distance < 40f)
                {
                    // Cruz roja sobre el compañero herido de la escuadra.
                    float cx = p.x / scale;
                    float cy = p.y / scale - 40f;
                    Color cross = new Color(0.9f, 0.15f, 0.12f, 0.95f);
                    Look.Fill(new Rect(cx - 3f, cy - 9f, 6f, 18f), cross);
                    Look.Fill(new Rect(cx - 9f, cy - 3f, 18f, 6f), cross);
                }
                if (mate && seen && distance < 30f) Look.Text(new Rect(p.x / scale - 50f, p.y / scale - 26f, 100f, 18f), ClassName[s.Kind] + (s.Role == Role.Leader ? " · jefe" : ""), CenterTiny(), c);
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
                // Abajo a la izquierda, bajo el minimapa (como en Battlefield): salud en número y barra, aliento debajo.
                float hy = height - 46f;
                Look.FadeUp(new Rect(0f, height - 300f, 640f, 300f), 0.5f, false, true);
                // El ancho del número se mide: con «100» la barra no lo pisa, sea cual sea la letra del sistema.
                string hp = Mathf.CeilToInt((float)me.Health).ToString();
                float nw = Mathf.Max(48f, Look.Title.CalcSize(new GUIContent("100")).x + 8f);
                Look.Text(new Rect(MiniX, hy - 8f, nw, 40f), hp, Look.Mid(Look.Title), health > 0.35f ? Look.Paper : Look.Bad);
                Look.Bar(new Rect(MiniX + nw, hy + 6f, MiniSize - nw, 6f), health, health > 0.35f ? Look.Paper : Look.Bad);
                Look.Bar(new Rect(MiniX + nw, hy + 17f, MiniSize - nw, 2f), 1f - (float)me.Fatigue, me.Winded ? Look.Bad : new Color(0.6f, 0.75f, 0.92f));
                string stance = !onFoot ? (session.Sim.World.Vehicles[me.Riding].Model.Fixed ? "Al cañón" : me.Seat == 0 ? "Conduciendo" : "Pasajero")
                    : mine ? StanceName[input.Stance] : me.Prone ? StanceName[2] : me.Crouched ? StanceName[1] : StanceName[0];
                Look.Text(new Rect(MiniX + nw, hy - 14f, MiniSize - nw, 18f), (me.Winded ? "<color=" + Look.Hex(Look.Bad) + ">SIN ALIENTO</color>   " : "") + stance.ToUpper(), Look.RightMid(Look.Label), Look.PaperDim);
            }
            // Vendaje propio, o de un compañero si el jugador es sanitario (misma barra, su duración).
            Soldier patient = mine && onFoot ? sim.RevivalPatient(me) ?? sim.Patient(me) : null;
            if (patient != null)
            {
                bool other = patient != me;
                bool bandaging = me.BandageProgress > 0;
                bool reviving = !patient.Alive;
                int duration = reviving ? sim.ReviveTicks(me) : me.IsMedic ? Soldier.MedicDuration : Soldier.BandageDuration;
                Rect bandage = new Rect(24f, height - LeftStack - 40f, 300f, 34f);
                Look.Fill(bandage, Look.InkSoft);
                string text = reviving ? bandaging ? "REANIMANDO…" : sim.Modern ? "[" + Keys.Name(Act.Use) + "] mantén: levantar · [" + Keys.Name(Act.Drag) + "] arrastrar" : ("[" + ToolKey(2) + "] Jeringuilla: reanimar (quieto · quedan " + me.Syringes + ")") : other
                    ? (bandaging ? "VENDANDO A " + ClassName[patient.Kind].ToUpper() + "…" : "[" + ToolKey(1) + "] Vendar a " + ClassName[patient.Kind].ToLower() + " (quieto)")
                    : (bandaging ? "VENDANDO…" : "HERIDO · " + ToolKey(1) + " (mantén) sin moverte");
                Look.Text(new Rect(bandage.x + 12f, bandage.y + 4f, 275f, 22f), text, Look.Small, bandaging ? Look.Gold : Look.Paper);
                if (bandaging) Look.Bar(new Rect(bandage.x + 12f, bandage.y + 25f, 276f, 5f),
                    me.BandageProgress / (float)duration, Look.Gold);
            }
            if (mine) TruckPrompt(sim, me, height - LeftStack + 110f, width);
            if (mine && onFoot && me.Alive && !input.Busy) SupportPrompt(sim, me);
            if (mine && onFoot && patient == null && me.Alive && me.Health < 60.0 && me.Bandages <= 0)
            {
                Rect none = new Rect(24f, height - LeftStack - 40f, 300f, 34f);
                Look.Fill(none, Look.InkSoft);
                Look.Text(new Rect(none.x + 12f, none.y + 4f, 275f, 22f), "SIN VENDAS · busca un sanitario o una caja del Apoyo", Look.Small, Look.Bad);
            }
            if (mine && onFoot && me.Kind == Arsenal.Engineer && input.Gadget == 3)
                Look.Text(new Rect(30f, height - LeftStack - 66f, 360f, 22f), me.Mines <= 0 ? "Sin minas: las repones al reaparecer" : sim.CanMine(me) ? "Clic: enterrar una mina antitanque aquí" : "Para poner la mina, quieto y en la calle", Look.Small, Look.Paper);
            if (mine && sim.CanPlaceAid(me) && input.Gadget == 3)
                Look.Text(new Rect(30f, height - LeftStack - 66f, 290f, 22f), "Clic: dejar la caja de curas aquí (quieto)", Look.Small, Look.Paper);
            // F03-021: Apoyo junto a una barricada rota. El núcleo decide; aquí solo se explica por qué sí o no.
            if (mine && onFoot && patient == null && me.Kind == Barricade.BuilderKind) RebuildPrompt(sim, me, height - LeftStack + 110f);
            if (mine && onFoot && me.PrimaryDry)
                Look.Text(new Rect(width / 2f - 300f, height / 2f + 60f, 600f, 22f),
                    "SIN MUNICIÓN · " + (me.HasSidearm ? Keys.Name(Act.Sidearm) + (me.Secondary.Rocket ? ": lanzacohetes · " : ": pistola · ") : "") + "busca una caja del Apoyo o recoge de un caído",
                    CenterTiny(), Look.Bad);
            else if (mine && onFoot && me.Kind == Barricade.BuilderKind && input.Gadget == 2)
                Look.Text(new Rect(30f, height - LeftStack - 66f, 360f, 22f), sim.CanPlaceAmmo(me)
                    ? "[clic] Dejar caja de munición · mantén junto a una barricada rota para rehacerla"
                    : "Caja de munición en camino: otra en " + Mathf.CeilToInt((me.AmmoReadyTick - sim.Tick) / (float)Simulation.TicksPerSecond) + " s",
                    Look.Small, Look.Paper);
            if (mine && onFoot && patient == null && me.Kind == Arsenal.Engineer && !RepairPrompt(sim, me, height - LeftStack + 110f)) SandbagPrompt(sim, me, height - LeftStack + 110f);
            // Munición.
            bool reloading = me.ReloadUntil > 0;
            bool low = me.Rounds <= me.MagazineSize() / 4;
            if (onFoot && (!immersive || reloading || low))
            {
                // Abajo a la derecha, como en Battlefield: cartuchos en grande con la reserva al lado, el arma y su modo
                // encima, y debajo las ranuras con su tecla (la que está en la mano, resaltada).
                Look.FadeUp(new Rect(width - 640f, height - 300f, 640f, 300f), 0.5f, true, false);
                float right = width - 32f;
                float ay = height - 180f;
                if (input.Gadget == 0) Look.Image(new Rect(right - 250f, ay - 6f, 250f, 40f), Look.WeaponIcon(PictureName(me.Weapon, Gunsmith.ModelOf(me))), new Color(1f, 1f, 1f, 0.6f));
                string weaponLabel = me.Weapon.Name.ToUpper();
                string fire = me.Weapon.Automatic() ? (input.SemiAuto ? "TIRO A TIRO" : "RÁFAGA") : me.Weapon.Pellets > 1 ? "POSTAS" : "TIRO A TIRO";
                fire = SupportMode(me.Weapon) ?? fire;
                if (input.Gadget != 0) { weaponLabel = PlayerInput.GadgetName(session.Sim, me, input.Gadget).ToUpper(); fire = "EN LA MANO"; }
                Look.Text(new Rect(right - 360f, ay + 36f, 360f, 20f), weaponLabel + "   <color=#FFFFFF80>" + fire + "</color>", Look.RightMid(Look.Label), Look.Paper);
                if (input.Gadget != 0)
                {
                    // Con una herramienta en la mano, lo que queda de ella y no las balas del arma guardada.
                    int quedan = PlayerInput.GadgetCount(me, input.Gadget);
                    if (quedan >= 0) Look.Text(new Rect(right - 214f, ay + 50f, 214f, 60f), quedan.ToString(), Look.Big, quedan == 0 ? Look.Bad : Look.Paper);
                    Slots(sim, me, right, height - 30f);
                }
                else
                {
                    // Revisión 5: la reserva del arma larga. La pistola no gasta reserva.
                    string reserve = me.Slot == 1 ? (me.Secondary.Rocket ? me.Rockets.ToString() : "∞") : me.Reserve.ToString();
                    Look.Text(new Rect(right - 70f, ay + 64f, 70f, 34f), reserve, Look.Mid(Look.Heading), me.Slot == 0 && me.Reserve == 0 ? Look.Bad : Look.PaperDim);
                    Look.Fill(new Rect(right - 78f, ay + 70f, 2f, 26f), Look.LineStrong);
                    Look.Text(new Rect(right - 300f, ay + 50f, 214f, 60f), reloading ? "··" : me.Rounds.ToString(), Look.Big, low ? Look.Bad : Look.Paper);
                    // Cargador en tramos, como en BattleBit: se ve de un vistazo cuánto queda sin leer el número.
                    int size = Mathf.Max(1, me.MagazineSize());
                    if (size <= 40) Look.Pips(new Rect(right - 300f, ay + 108f, 214f, 4f), me.Rounds, size, low ? Look.Bad : Look.Paper);
                    if (reloading) Look.Text(new Rect(right - 360f, ay + 112f, 360f, 18f), "RECARGANDO…", Look.RightMid(Look.Label), Look.Accent);
                    Slots(sim, me, right, height - 30f);
                }
            }
            if (onFoot && (me.Kind == Arsenal.Assault || (me.Kind == Arsenal.Engineer && sim.FieldKits))
                && (me.Grenades > 0 || !immersive)) Grenades(me, mine, immersive);
            if (Prefs.Hud == 0 || input.Choosing) SquadPanel(me);
            if (sim.Modern && mine && onFoot) ModernPrompts(sim, me);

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
            if (sim.Modern) Pressure((float)me.Suppression, pain);
            else if (me.Suppression > 0.15 || pain > 0f)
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
            else if (me.Role == Role.Leader || sim.Modern)
            {
                hint = "Mandas la escuadra · " + Keys.Name(Act.OrderSector) + ": al sector que miras · " + Keys.Name(Act.OrderFollow) + ": conmigo · " + Keys.Name(Act.OrderHold) + ": cubríos aquí · " + Keys.Name(Act.OrderPlan) + ": plan general";
            }
            else if (me.Rounds == 0 && !reloading) hint = "Sin munición en el arma: " + Keys.Name(Act.Reload) + " para recargar";
            // Se dibuja en HelpBlock, apilado con las líneas de controles para que no se pisen.
            contextHint = hint;
            contextHintGeneric = hint != null && session.Sim.Tick < 30 * Simulation.TicksPerSecond;
        }

        // Bloque inferior izquierdo: minimapa cuadrado, salud debajo y la escuadra a su derecha.
        private const float MiniX = 28f;
        private const float MiniSize = 220f;
        /// <summary>Metros de lado que enseña el minimapa en los mapas grandes.</summary>
        private const float MiniMetres = 150f;
        private readonly List<Vector2> edges = new List<Vector2>();
        private const float LeftStack = 300f;

        /// <summary>Fila de ranuras con su tecla: arma principal, pistola, útiles y granadas. La que está en la mano, en blanco.</summary>
        private void Slots(Simulation sim, Soldier me, float right, float y)
        {
            List<string[]> slots = new List<string[]>();
            List<bool> active = new List<bool>();
            slots.Add(new[] { Keys.Name(Act.Primary), me.Primary.Name }); active.Add(input.Gadget == 0 && me.Slot == 0);
            if (me.HasSidearm) { slots.Add(new[] { Keys.Name(Act.Sidearm), me.Secondary.Name + " " + (me.Slot == 1 ? me.Rounds : me.OtherRounds) }); active.Add(input.Gadget == 0 && me.Slot == 1); }
            for (int t = 1; t <= 3; t++)
            {
                string g = PlayerInput.GadgetName(sim, me, t);
                if (string.IsNullOrEmpty(g)) continue;
                int n = PlayerInput.GadgetCount(me, t);
                slots.Add(new[] { Keys.Name(PlayerInput.GadgetKey(t)), n >= 0 && (t != 3 || me.Kind == Arsenal.Engineer) ? g + " × " + n : g });
                active.Add(input.Gadget == t);
            }
            if (me.Grenades > 0 || me.Kind == Arsenal.Assault) { slots.Add(new[] { Keys.Name(Act.Grenade), "Granada × " + me.Grenades }); active.Add(false); }
            float x = right;
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                Vector2 size = Look.Tiny.CalcSize(new GUIContent(slots[i][1].ToUpperInvariant()));
                // La tecla puede ser larga («3 y clic»): su ancho cuenta en la píldora.
                float kw = Mathf.Max(18f, Look.KeyCap.CalcSize(new GUIContent(slots[i][0].ToUpperInvariant())).x + 12f);
                float w = size.x + kw + 22f;
                x -= w;
                Rect r = new Rect(x, y - 22f, w, 22f);
                Look.Pill(r, active[i] ? new Color(1f, 1f, 1f, 0.2f) : new Color(0f, 0f, 0f, 0.38f));
                if (active[i]) Look.Outline(r, new Color(1f, 1f, 1f, 0.5f), 11f);
                Look.Key(r.x + 3f, r.y + 2f, slots[i][0], 18f);
                Look.Text(new Rect(r.x + kw + 10f, r.y, w - kw - 14f, 22f), slots[i][1].ToUpperInvariant(), Look.Mid(Look.Tiny), active[i] ? Color.white : Look.PaperDim);
                x -= 4f;
            }
        }

        /// <summary>
        /// Tanque y avión: blindaje, munición y, en el aire, altura y gas. La cruz es a dónde se quiere apuntar; el aro, a dónde
        /// daría el arma ahora mismo, que tarda en llegar.
        /// </summary>
        private void ArmedPanel(Simulation sim, Soldier me, Vehicle v)
        {
            float right = width - 32f, y = height - 200f;
            Look.FadeUp(new Rect(width - 640f, height - 300f, 640f, 300f), 0.5f, true, false);
            Look.Text(new Rect(right - 360f, y, 360f, 26f), VehicleLabel(v.Model).ToUpper(), Look.RightMid(Look.Heading), Look.Paper);
            float health = Mathf.Clamp01((float)(v.Health / v.Model.MaxHealth));
            Look.Text(new Rect(right - 360f, y + 28f, 360f, 18f), (v.Model.Fixed ? "ESTADO " : v.Model.Armoured ? "BLINDAJE " : "FUSELAJE ") + Mathf.CeilToInt(health * 100f) + " %", Look.RightMid(Look.Label), health > 0.35f ? Look.PaperDim : Look.Bad);
            Look.Bar(new Rect(right - 260f, y + 48f, 260f, 6f), health, health > 0.35f ? Look.Paper : Look.Bad);
            List<string> rows = new List<string>();
            bool plane = v.Model.Flies;
            if (plane)
            {
                rows.Add("Clic izq.  ametralladoras  " + v.Belt);
                rows.Add("Clic der.  bombas  " + v.Shells + (v.Shells > 0 && v.Lift < 8.0 ? "  (sube más)" : ""));
                rows.Add("Altura  " + Mathf.RoundToInt((float)v.Lift) + " m     Gas  " + Mathf.RoundToInt((float)v.Throttle * 100f) + " %");
            }
            else if (me.Seat == 0)
            {
                int wait = v.NextShellTick - sim.Tick;
                rows.Add("Clic izq.  cañón  " + v.Shells + (wait > 0 && v.Shells > 0 ? "  · cargando" : ""));
                rows.Add(v.Model.Fixed ? "Clic der.  apuntar en recto" : "Clic der.  ametralladora");
                if (v.Model.Fixed) rows.Add(v.Seats[1] >= 0 ? "Con cargador: dispara antes" : "Sin cargador: tarda más");
                if (wait > 0 && v.Shells > 0) Look.Bar(new Rect(right - 260f, y + 58f, 260f, 3f), 1f - Mathf.Clamp01(wait / (float)Simulation.ReloadOf(v)), Look.Gold);
            }
            else rows.Add(v.Model.Fixed ? "Cargas el cañón: el apuntador dispara antes" : "Clic izq.  ametralladora");
            if (!v.Model.Fixed) rows.Add("Velocidad  " + Mathf.RoundToInt(Mathf.Abs((float)v.Speed) * 3.6f) + " km/h" + (v.Speed < -0.1 ? " atrás" : ""));
            for (int i = 0; i < rows.Count; i++) Look.Text(new Rect(right - 400f, y + 66f + i * 22f, 400f, 20f), rows[i], Look.RightMid(Look.Small), Look.Paper);
            if (plane)
            {
                string aviso = !v.Flying && v.Throttle < 0.9 ? "Mantén " + Keys.Name(Act.Forward) + " para dar gas; al coger velocidad, mira hacia arriba"
                    : !v.Flying && v.Speed < Simulation.TakeOffSpeed ? "Cogiendo velocidad…"
                    : v.Flying && v.Speed < Simulation.StallSpeed + 3.0 ? "¡PÉRDIDA! Baja el morro y da gas" : null;
                if (aviso != null) Look.Text(new Rect(width / 2f - 300f, height / 2f + 90f, 600f, 22f), aviso, CenterTiny(), v.Flying ? Look.Bad : Look.Paper);
            }
            float x = width / 2f, cy = height / 2f;
            Color c = new Color(1f, 1f, 1f, 0.85f);
            Look.Fill(new Rect(x - 14f, cy - 1f, 9f, 2f), c);
            Look.Fill(new Rect(x + 5f, cy - 1f, 9f, 2f), c);
            Look.Fill(new Rect(x - 1f, cy + 5f, 2f, 9f), c);
            if (v.Model.Fixed && me.Seat != 0) return;
            Vector3 boca, hacia;
            if (FiguraAnimada.Vista == null || !FiguraAnimada.Vista.BocaVehiculo(v.Id, me.Seat, out boca, out hacia)) return;
            float lejos = Mathf.Max(15f, input.VehicleReach);
            Vector3 punto = boca + hacia * lejos;
            if (!plane && me.Seat == 0 && !Input.GetMouseButton(1))
            {
                float t = lejos / (float)v.Model.ShellSpeed;
                punto.y -= 4.905f * t * t;
            }
            Vector3 p = rig.OnScreen(punto);
            if (p.z <= 0f) return;
            p /= scale;
            Look.Ring(p.x, p.y, 13f, Vector2.Distance(new Vector2(p.x, p.y), new Vector2(x, cy)) < 12f ? Look.Good : Look.Gold);
        }

        /// <summary>Escuadra a la derecha del minimapa: clase, salud y quién manda, de abajo arriba.</summary>
        private void SquadPanel(Soldier me)
        {
            Squad q = SquadOf(me);
            if (q == null) return;
            float x = Prefs.Hud == 0 ? MiniX + MiniSize + 18f : MiniX;
            float rowH = 22f;
            float bottom = height - 30f;
            float top = bottom - q.Members.Length * rowH;
            string order = q.SectorIndex < 0 ? "sin objetivo" : "a " + session.Sim.World.Sectors[q.SectorIndex].Name;
            if (q.Following) order = "con su jefe";
            Look.Text(new Rect(x, top - 22f, 240f, 20f), SquadName(q) + "  <color=#FFFFFF80>" + order.ToUpper() + "</color>", Look.Label, Look.Gold);
            for (int i = 0; i < q.Members.Length; i++)
            {
                Soldier s = q.Members[i];
                float y = top + i * rowH;
                bool self = s.Id == me.Id;
                Color c = !s.Alive ? Look.Pending : self ? Look.Gold : Look.Paper;
                Texture2D icon = Look.Icon("Iconos/" + ClassName[s.Kind]);
                Look.Image(new Rect(x, y + 1f, 20f, 20f), icon, !s.Alive ? new Color(1f, 1f, 1f, 0.3f) : self ? Look.Gold : Color.white);
                string label = ClassName[s.Kind] + (s.Role == Role.Leader ? " ★" : "") + (self ? "  (tú)" : "");
                if (session.Sim.Modern) label = (i + 1) + "  " + label;
                Look.Text(new Rect(x + 26f, y, 150f, rowH), label, Look.Mid(Look.Small), c);
                if (s.Alive) Look.Bar(new Rect(x + 180f, y + rowH / 2f - 2f, 56f, 4f), (float)s.Health / 100f, s.Health > 35 ? Look.Paper : Look.Bad);
                else Look.Text(new Rect(x + 180f, y, 56f, rowH), "CAÍDO", Look.Mid(Look.Tiny), Look.Bad);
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

        /// <summary>Minimapa abajo a la izquierda, como en Battlefield: cuadrado, centrado en el mapa entero y con la tecla del táctico.</summary>
        private void Map()
        {
            World world = session.Sim.World;
            float size = MiniSize;
            // Los mapas grandes no caben: se ven unos 150 m alrededor de quien se sigue. El mapa entero está en el táctico.
            float fit = Mathf.Min(size / (float)world.Width, size / (float)world.Height), k = Mathf.Max(fit, size / MiniMetres);
            float w = (float)world.Width * k, h = (float)world.Height * k;
            Rect box = new Rect(MiniX, height - 62f - size, size, size);
            Look.Glass(new Rect(box.x - 6f, box.y - 6f, box.width + 12f, box.height + 12f), 14f, 0.66f);
            int subject = rig.Subject();
            int side = session.Seat == null ? -1 : session.Seat.Side;
            Soldier me = subject >= 0 && rig.Mode != ViewMode.Free ? session.Sim.Soldiers[subject] : null;
            Vector3 eye = rig.CameraPosition;
            double cx = me != null ? me.X : eye.x, cy = me != null ? me.Y : world.Height - eye.z;
            // Sin salirse por los bordes del mapa; si un lado cabe entero, queda centrado.
            float left = w <= size ? (size - w) / 2f : Mathf.Clamp(size / 2f - (float)cx * k, size - w, 0f);
            float top = h <= size ? (size - h) / 2f : Mathf.Clamp(size / 2f - (float)cy * k, size - h, 0f);
            GUI.BeginGroup(box);
            Plan(new PlanView { Area = new Rect(left, top, w, h), K = k, Large = false, Side = side, Subject = subject, Hover = -1, Window = size });
            EdgeSectors(left, top, k, size, size);
            GUI.EndGroup();
            if (me != null)
            {
                float x = box.x + left + (float)me.X * k, y = box.y + top + (float)me.Y * k, heading = Mathf.Atan2((float)me.LookX, -(float)me.LookY) * Mathf.Rad2Deg;
                Look.Cone(x, y, 38f, heading, new Color(1f, 0.93f, 0.7f, 0.6f));
                Look.Arrow(x, y, 10f, heading, Look.Ink);
                Look.Arrow(x, y, 7.5f, heading, Look.Gold);
            }
            // Norte y escala.
            Look.Text(new Rect(box.x + 5f, box.y + 2f, 14f, 18f), "N", Look.Tiny, Look.Paper);
            float bar = 50f * k;
            if (bar < size * 0.6f)
            {
                Look.Fill(new Rect(box.x + 7f, box.yMax - 7f, bar, 2f), Look.Paper);
                Look.Text(new Rect(box.x + 7f, box.yMax - 24f, 50f, 16f), "50 m", Look.Mid(Look.Tiny), Look.Paper);
            }
            Look.Key(box.xMax - 26f, box.y + 4f, Keys.Name(Act.TacticalMap), 20f);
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
            // Arriba a la derecha, como el registro de bajas de Battlefield: lo nuevo abajo, cada línea en su franja.
            float top = 86f;
            for (int i = 0; i < notices.Count; i++)
            {
                float fade = Mathf.Clamp01(notices[i].Until - Time.time);
                Color c = notices[i].Color;
                float tw = Mathf.Min(530f, Look.Small.CalcSize(new GUIContent(notices[i].Text)).x + 40f);
                Rect r = new Rect(width - 28f - tw, top + i * 28f, tw, 24f);
                Look.Pill(r, new Color(0f, 0f, 0f, 0.42f * fade));
                Look.Round(new Rect(r.xMax - 16f, r.y + 8f, 8f, 8f), new Color(c.r, c.g, c.b, fade), 4f);
                Look.Text(new Rect(r.x + 10f, r.y, tw - 28f, 24f), notices[i].Text, Look.RightMid(Look.Small), new Color(c.r, c.g, c.b, fade));
            }
        }

        /// <summary>
        /// Ayuda de controles. En pantalla solo queda lo imprescindible: el aviso del momento y, abajo, una pista
        /// discreta con la tecla que abre la tarjeta de controles. La tarjeta, con las teclas reales (reasignables),
        /// se abre y cierra con la tecla de interfaz.
        /// </summary>
        private void ControlsHelp()
        {
            bool controls = !input.Busy && Prefs.Hud < 2 && session.Seat != null && session.Seat.SoldierId >= 0 && rig.Mode != ViewMode.Free
                            && session.Sim.Soldiers[session.Seat.SoldierId].Alive;
            string hint = contextHintGeneric ? null : contextHint;
            HelpBlock(hint, null, null, null);
            if (!controls) return;
            Soldier me = session.Sim.Soldiers[session.Seat.SoldierId];
            if (showControls) ControlsCard(me);
            else
            {
                // Pista mínima, centrada bajo la fila de ranuras: tecla + «controles».
                string key = Keys.Name(Act.Interface);
                float kw = Mathf.Max(18f, Look.KeyCap.CalcSize(new GUIContent(key.ToUpperInvariant())).x + 12f);
                float w = kw + 84f;
                Rect r = new Rect((width - w) / 2f, height - 30f, w, 20f);
                Look.Pill(r, new Color(0f, 0f, 0f, 0.28f));
                Look.Key(r.x + 2f, r.y + 1f, key, 18f);
                Look.Text(new Rect(r.x + kw + 8f, r.y, w - kw - 10f, 20f), "CONTROLES", Look.Mid(Look.Tiny), Look.PaperDim);
            }
        }

        /// <summary>Tarjeta de controles: dos columnas de tecla y acción, sobre un panel de cristal en el centro.</summary>
        private void ControlsCard(Soldier me)
        {
            List<string[]> left = new List<string[]>();
            List<string[]> right = new List<string[]>();
            bool riding = me.Riding >= 0;
            if (riding)
            {
                left.Add(new[] { Keys.Name(Act.Forward) + " " + Keys.Name(Act.Back), "Acelerar · frenar" });
                left.Add(new[] { Keys.Name(Act.Left) + " " + Keys.Name(Act.Right), "Girar" });
                VehicleModel model = session.Sim.World.Vehicles[me.Riding].Model;
                left.Add(new[] { Keys.Name(Act.Use), model.Flies ? "Bajar · en el aire, paracaídas" : "Bajar (casi parado)" });
                if (model.Armed)
                {
                    left.Add(new[] { "RATÓN", model.Flies ? "El avión va a donde miras" : "Apuntar la torre" });
                    left.Add(new[] { "CLIC IZQ.", model.Flies || me.Seat == 1 ? "Ametralladora" : "Cañón" });
                    if (me.Seat == 0) left.Add(new[] { "CLIC DER.", model.Flies ? "Soltar bomba" : "Ametralladora" });
                }
                right.Add(new[] { Keys.Name(Act.VehicleCamera), "Cámara de cabina o de fuera" });
                right.Add(new[] { Keys.Name(Act.NextSoldier), "Otro soldado" });
            }
            else
            {
                left.Add(new[] { Keys.Name(Act.Forward) + Keys.Name(Act.Left) + Keys.Name(Act.Back) + Keys.Name(Act.Right), "Moverse" });
                left.Add(new[] { Keys.Name(Act.Run), "Correr" });
                left.Add(new[] { Keys.Name(Act.Crouch), "Agacharse" });
                left.Add(new[] { Keys.Name(Act.Prone), "Cuerpo a tierra" });
                left.Add(new[] { Keys.Name(Act.Jump), "Saltar o franquear" });
                left.Add(new[] { "CLIC DER.", "Apuntar" });
                left.Add(new[] { "CLIC IZQ.", "Disparar · usar equipo" });
                left.Add(new[] { Keys.Name(Act.Reload), "Recargar" });
                left.Add(new[] { Keys.Name(Act.FireMode), "Modo de disparo" });
                if (Simulation.CarriesHeavy(me)) left.Add(new[] { Keys.Name(Act.Mount), "Montar o desmontar el arma" });
                right.Add(new[] { Keys.Name(Act.Primary) + (me.HasSidearm ? " " + Keys.Name(Act.Sidearm) : ""), me.HasSidearm ? (me.Secondary.Rocket ? "Arma principal · lanzacohetes" : "Arma principal · pistola") : "Arma principal" });
                for (int t = 1; t <= 3; t++)
                {
                    string g = PlayerInput.GadgetName(session.Sim, me, t);
                    if (!string.IsNullOrEmpty(g)) right.Add(new[] { Keys.Name(PlayerInput.GadgetKey(t)), g });
                }
                if (me.Grenades > 0 || me.Kind == Arsenal.Assault) right.Add(new[] { Keys.Name(Act.Grenade), "Granada (mira arriba: más lejos)" });
                right.Add(new[] { Keys.Name(Act.Use), "Usar · subir al camión" });
                right.Add(new[] { Keys.Name(Act.Mark), "Marcar · mantener: órdenes" });
                right.Add(new[] { Keys.Name(Act.TacticalMap), "Mapa" });
                right.Add(new[] { Keys.Name(Act.Scoreboard), "Marcador" });
                right.Add(new[] { Keys.Name(Act.View), "Primera o tercera persona" });
                right.Add(new[] { Keys.Name(Act.NextSoldier), session.Sim.Modern ? "Otro soldado · con 1-9, ese" : "Otro soldado" });
                if (session.Sim.Modern)
                {
                    left.Add(new[] { Keys.Name(Act.Run) + " " + Keys.Name(Act.Crouch), "Deslizarse" });
                    right.Add(new[] { Keys.Name(Act.Drag), "Arrastrar a un caído" });
                    right.Add(new[] { Keys.Name(Act.Rally), "Construir punto de reunión" });
                }
            }
            const float rowH = 26f, colW = 300f, pad = 22f;
            int rows = Mathf.Max(left.Count, right.Count);
            float w = colW * 2f + pad * 3f, h = rows * rowH + 74f;
            Rect card = new Rect((width - w) / 2f, (height - h) / 2f, w, h);
            Look.Glass(card, 16f, 0.82f);
            Look.Text(new Rect(card.x + pad, card.y + 14f, w - pad * 2f, 26f), "CONTROLES", Look.Label, Look.Gold);
            Look.Text(new Rect(card.x + pad, card.y + 14f, w - pad * 2f, 26f), Keys.Name(Act.Interface) + ": cerrar", Look.RightMid(Look.Tiny), Look.PaperDim);
            for (int c = 0; c < 2; c++)
            {
                List<string[]> col = c == 0 ? left : right;
                float x = card.x + pad + c * (colW + pad);
                for (int i = 0; i < col.Count; i++)
                {
                    float y = card.y + 50f + i * rowH;
                    float kw = Look.Key(x, y + 2f, col[i][0], 20f);
                    Look.Text(new Rect(x + Mathf.Max(kw, 64f) + 10f, y, colW - 80f, rowH), col[i][1], Look.Mid(Look.Small), Look.Paper);
                }
            }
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
            // Entre la escuadra (abajo a la izquierda) y la munición (abajo a la derecha).
            float w = Mathf.Clamp(width - 1100f, 300f, 760f);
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
            // Por encima de la fila de ranuras del arma (height - 52), que no tapa.
            float y = height - 60f - total;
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
            // El contador va en la fila de ranuras (Slots); aquí solo la marca de caída.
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
                        + Keys.Name(Act.Spectate) + ": cámara libre · " + Keys.Name(Act.View) + ": primera o tercera persona · 1, 2, 3: velocidad (" + session.TimeScale + "×) · Ctrl+D: IA · Esc: pausa";
            // Bajo la brújula: abajo pisaba el minimapa, la escuadra, la salud y las ranuras del arma.
            Look.Text(new Rect(24f, 186f, width - 48f, 20f), help, CenterTiny(), new Color(1f, 1f, 1f, 0.7f));
        }

        // ---- despliegue -----------------------------------------------------

        /// <summary>
        /// Pantalla de despliegue: mapa táctico con las escuadras propias y lista de soldados.
        /// first: antes de entrar en la batalla, que espera; si no, tras caer o con la tecla de despliegue.
        /// </summary>
        /// <summary>
        /// Despliegue con la disposición de Battlefield: escuadras a la izquierda, mapa en el centro, el soldado de la
        /// clase elegida a la derecha y, en la franja inferior, las clases con su icono, las tarjetas de equipo con
        /// la imagen del arma y sus valores, y el botón de desplegar (o Espacio).
        /// </summary>
        private void Deployment(bool first)
        {
            Simulation sim = session.Sim;
            int side = session.Seat.Side;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.02f, 0.022f, 0.02f, first ? 0.72f : 0.58f));
            MatchConfig config = session.Scenario.Config;

            // Cabecera.
            Look.Text(new Rect(48f, 18f, 600f, 54f), "DESPLIEGUE", Look.Title, Look.Paper);
            string goal = config.Training
                ? "Despliega con el jefe (★) si quieres practicar órdenes."
                : config.Offensive
                ? (config.Attacker == side ? "Atacáis: tomad cada sector antes de que acabe el tiempo." : "Defendéis: aguantad cada sector hasta que acabe el tiempo.")
                : "Conquista: tomad y mantened más sectores que el enemigo hasta agotar sus refuerzos.";
            Look.Text(new Rect(50f, 70f, width - 600f, 20f), "<color=" + Look.Hex(Look.Side[side]) + ">" + SideName[side].ToUpper() + "</color>   " + GameSession.MapName(session.Scenario).ToUpper() + "   ·   " + goal, Look.Small, Look.PaperDim);
            if (!first && session.Seat.SoldierId < 0)
            {
                int left = Mathf.Max(0, session.Seat.WaitingUntil - sim.Tick + Simulation.TicksPerSecond - 1) / Simulation.TicksPerSecond;
                Look.Text(new Rect(width - 548f, 20f, 500f, 30f), "HAS CAÍDO", Look.RightMid(Look.Label), Look.Bad);
                Look.Text(new Rect(width - 548f, 38f, 500f, 50f), "REAPARICIÓN EN " + left + " s", Look.RightMid(Look.Heading), Look.Paper);
            }

            float bottom = height - 300f;
            const float heroW = 300f;
            float heroX = width - 48f - heroW;
            List<int> classes = new List<int> { -1 };
            foreach (Soldier slot in sim.Soldiers)
            {
                if (slot.Side == side && !classes.Contains(slot.Kind)) classes.Add(slot.Kind);
            }
            int kind = classes.Contains(session.WantedKind) ? session.WantedKind : -1;

            // Escuadras, en columna a la izquierda.
            Rect squads = new Rect(48f, 108f, 290f, bottom - 108f - 14f);
            Look.Section(new Rect(squads.x, squads.y, squads.width, 20f), "Escuadras");
            SquadColumn(sim, side, first, new Rect(squads.x, squads.y + 26f, squads.width, squads.height - 26f));

            // Mapa táctico en el centro.
            World world = sim.World;
            Rect mapArea = new Rect(squads.xMax + 24f, 108f, heroX - squads.xMax - 48f, bottom - 108f - 14f);
            // Vehículos del bando, bajo el mapa: se elige uno y se sale ya dentro.
            if (world.Vehicles.Length > 0 && !config.Training)
            {
                mapArea.height -= 92f;
                VehicleTiles(sim, side, new Rect(mapArea.x - 8f, mapArea.yMax + 16f, mapArea.width + 16f, 78f));
            }
            float k;
            // Se abre sobre las escuadras propias, que es donde se puede salir; «Todo» enseña el mapa entero.
            double midX = 0.0, midY = 0.0;
            int alive = 0;
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != side || q.AliveCount == 0) continue;
                midX += q.CenterX;
                midY += q.CenterY;
                alive++;
            }
            Rect map = Lens("despliegue", mapArea, alive > 0 ? DeployMetres : 0f, alive > 0 ? midX / alive : world.Width / 2.0, alive > 0 ? midY / alive : world.Height / 2.0, out k);
            Look.Glass(new Rect(mapArea.x - 8f, mapArea.y - 8f, mapArea.width + 16f, mapArea.height + 16f), 14f, 0.85f);
            GUI.BeginGroup(mapArea);
            // F03-031: la misma planta que el minimapa y el mapa táctico.
            Plan(new PlanView { Area = map, K = k, Large = true, Side = side, Subject = session.Seat.SoldierId, Hover = -1, View = mapArea.size });
            EdgeSectors(map.x, map.y, k, mapArea.width, mapArea.height);
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != side || q.AliveCount == 0) continue;
                float qx = map.x + (float)q.CenterX * k;
                float qy = map.y + (float)q.CenterY * k;
                bool chosen = session.WantedSquad == q.Index;
                Rect marker = new Rect(qx - 15f, qy - 15f, 30f, 30f);
                bool over = marker.Contains(Event.current.mousePosition);
                Look.Disc(qx, qy, chosen ? 17f : 15f, chosen ? Look.Accent : Look.Side[side]);
                Look.Disc(qx, qy, 12f, chosen ? Look.Accent : over ? Look.Paper : new Color(0.06f, 0.06f, 0.06f, 0.95f));
                Look.Text(marker, (q.Index + 1).ToString(), CenterBold(), chosen || over ? Look.Ink : Look.Paper);
                if (GUI.Button(marker, "", GUIStyle.none))
                {
                    session.WantedSquad = chosen ? -1 : q.Index;
                    session.ApplyDeploymentPreferences();
                    Look.PlayClick();
                }
            }
            GUI.EndGroup();
            LensButtons(mapArea, false);

            // El soldado de la clase elegida, de cuerpo entero a la derecha.
            Rect hero = new Rect(heroX, 96f, heroW, bottom - 96f + 40f);
            Texture2D heroImage = Look.Icon(Records.Portrait(kind < 0 ? 0 : kind, side));
            Look.Glow(new Rect(heroX - 120f, 120f, heroW + 240f, bottom - 60f), new Color(1f, 0.72f, 0.42f, 0.2f));
            Look.Image(hero, heroImage, kind < 0 ? new Color(0.45f, 0.45f, 0.43f, 0.7f) : Color.white);
            Look.FadeUp(new Rect(heroX - 20f, bottom - 80f, heroW + 40f, 140f), 0.95f, true, true);
            string heroName = kind < 0 ? "CUALQUIERA" : ClassName[kind].ToUpper();
            Look.Text(new Rect(heroX, bottom - 66f, heroW, 44f), heroName, Look.Fit(Look.RightMid(Look.Title), heroName, heroW), Look.Paper);
            string role = kind < 0 ? "Entras donde haya plaza" : ClassRole[kind];
            Look.Text(new Rect(heroX, bottom - 24f, heroW, 20f), role, Look.Fit(Look.RightMid(Look.Small), role, heroW), Look.Gold);

            // Franja inferior.
            Look.Glass(new Rect(30f, bottom + 2f, heroX - 30f - 16f, height - bottom - 16f), 16f, 0.82f);

            // Clases, en fichas con su icono.
            float tx = 48f;
            float ty = bottom + 18f;
            // Las fichas y la función caben en la franja, que acaba antes de la columna del soldado.
            float tileW = Mathf.Min(100f, (heroX - 48f - 46f - 300f) / classes.Count - 6f);
            foreach (int c in classes)
            {
                if (ClassTile(sim, side, c, c == kind, new Rect(tx, ty, tileW, 80f)))
                {
                    session.WantedKind = c;
                    if (c > 0) session.WantLeader = c == Arsenal.Officer;
                    session.ApplyDeploymentPreferences();
                }
                tx += tileW + 6f;
            }
            // Función y plaza, a la derecha de las clases.
            float roleW = heroX - 46f - tx - 30f;
            // Las plazas libres ya van en cada ficha: aquí, la función y qué pasará con la clase pedida.
            RoleAndSlot(sim, side, kind, new Rect(tx + 14f, ty + 2f, roleW, 80f));

            // Equipo de la clase elegida.
            Loadout(sim, side, kind, new Rect(48f, bottom + 112f, heroX - 48f - 24f, height - bottom - 112f - 22f));

            // Desplegar.
            string label2 = session.WantedVehicle >= 0 ? "Desplegar · " + VehicleLabel(world.Vehicles[session.WantedVehicle].Model) : session.WantedSquad >= 0 ? "Desplegar · " + (session.WantedSquad + 1) : "Desplegar";
            if (!first && session.Seat.SoldierId >= 0 && !config.Training) label2 = "Guardar";
            if (Look.Primary(new Rect(heroX, height - 92f, heroW, 66f), label2, Keys.Name(Act.Jump))) Join(first, -1);
            // Como en Battlefield: Espacio despliega desde esta pantalla (también tras caer).
            Event key = Event.current;
            if (key.type == EventType.KeyDown && key.keyCode == Prefs.Keys[(int)Act.Jump] && !SettingsPanel.Capturing)
            {
                key.Use();
                Join(first, -1);
            }
            if (first && Look.Button(new Rect(heroX, height - 140f, heroW, 38f), "‹  Volver al menú", false, false, Look.Small)) session.EndBattle();
            if (!first && session.Seat.SoldierId >= 0 && Look.Button(new Rect(heroX, height - 140f, heroW, 38f), "‹  Cerrar (Esc)", false, false, Look.Small)) input.OpenDeployment(false);
        }

        /// <summary>Una ficha por clase de vehículo, con los que hay libres. Pulsar la elegida vuelve a salir a pie.</summary>
        private void VehicleTiles(Simulation sim, int side, Rect r)
        {
            List<VehicleModel> models = new List<VehicleModel>();
            foreach (Vehicle v in sim.World.Vehicles) if (v.Side == side && !models.Contains(v.Model)) models.Add(v.Model);
            // Los de combate, primero.
            models.Sort((a, b) => (b.Armed ? 1 : 0) - (a.Armed ? 1 : 0));
            VehicleModel wanted = session.WantedVehicle >= 0 ? sim.World.Vehicles[session.WantedVehicle].Model : null;
            if (wanted != null && (sim.World.Vehicles[session.WantedVehicle].Side != side || sim.VehicleFor(side, session.WantedVehicle).Length > 0))
            {
                // El suyo ya no está: otro igual si lo hay; si no, a pie.
                session.WantedVehicle = FreeVehicle(sim, side, wanted);
                if (session.WantedVehicle < 0) wanted = null;
            }
            float w = Mathf.Min(168f, (r.width - (models.Count) * 8f) / (models.Count + 1)), x = r.x;
            for (int i = -1; i < models.Count; i++)
            {
                VehicleModel m = i < 0 ? null : models[i];
                int free = 0, total = 0;
                string why = "";
                foreach (Vehicle v in sim.World.Vehicles)
                {
                    if (m == null || v.Side != side || v.Model != m) continue;
                    total++;
                    string no = sim.VehicleFor(side, v.Id);
                    if (no.Length == 0) free++;
                    else if (why.Length == 0 || no.StartsWith("vuelve")) why = no;
                }
                bool can = m == null || free > 0, selected = m == wanted;
                Rect t = new Rect(x, r.y, w, r.height);
                bool over = can && t.Contains(Event.current.mousePosition);
                Look.Round(t, selected ? Look.Paper : over ? new Color(1f, 1f, 1f, 0.16f) : new Color(0.05f, 0.05f, 0.048f, 0.82f), 12f);
                if (!selected) Look.Outline(t, over ? new Color(1f, 1f, 1f, 0.28f) : new Color(1f, 1f, 1f, 0.1f), 12f);
                Color ink = selected ? new Color(0.06f, 0.06f, 0.058f) : can ? Look.Paper : Look.Pending;
                string name = m == null ? "A PIE" : VehicleLabel(m).ToUpperInvariant();
                Look.Text(new Rect(t.x, t.y + 12f, t.width, 28f), name, Look.Fit(CenterBold(), name, t.width - 14f), ink);
                string note = m == null ? "con tu escuadra" : free > 0 ? free + " de " + total + (total == 1 ? " libre" : " libres") : why;
                Look.Text(new Rect(t.x, t.y + 42f, t.width, 20f), note, Look.Fit(CenterTiny(), note, t.width - 10f), selected ? ink : free > 0 || m == null ? Look.PaperDim : Look.Bad);
                if (can && GUI.Button(t, "", GUIStyle.none))
                {
                    session.WantedVehicle = m == null || selected ? -1 : FreeVehicle(sim, side, m);
                    Look.PlayClick();
                }
                x += w + 8f;
            }
        }

        /// <summary>«el tanque» → «tanque».</summary>
        private static string VehicleLabel(VehicleModel m) { return m.Name.Substring(m.Name.IndexOf(' ') + 1); }

        private static int FreeVehicle(Simulation sim, int side, VehicleModel m)
        {
            foreach (Vehicle v in sim.World.Vehicles) if (v.Side == side && v.Model == m && sim.VehicleFor(side, v.Id).Length == 0) return v.Id;
            return -1;
        }

        /// <summary>Ficha de clase: icono, nombre y plazas libres. Elegida, en blanco hueso con raya ámbar.</summary>
        private bool ClassTile(Simulation sim, int side, int kind, bool selected, Rect r)
        {
            bool over = r.Contains(Event.current.mousePosition);
            Look.Round(r, selected ? Look.Paper : over ? new Color(1f, 1f, 1f, 0.12f) : new Color(1f, 1f, 1f, 0.045f), 12f);
            if (!selected) Look.Outline(r, over ? new Color(1f, 1f, 1f, 0.28f) : new Color(1f, 1f, 1f, 0.08f), 12f);
            else Look.Pill(new Rect(r.center.x - 12f, r.yMax - 7f, 24f, 4f), Look.Accent);
            Color ink = selected ? new Color(0.06f, 0.06f, 0.058f) : Look.Paper;
            if (kind >= 0)
            {
                Texture2D icon = Look.Icon("Iconos/" + ClassName[kind]);
                Look.Image(new Rect(r.x + r.width / 2f - 20f, r.y + 8f, 40f, 40f), icon, selected ? new Color(0.1f, 0.1f, 0.1f) : Color.white);
                int free = 0, total = 0;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Side != side || s.Kind != kind) continue;
                    total++;
                    if (s.Alive && s.ControllerId == Soldier.AiController) free++;
                }
                Look.Text(new Rect(r.x, r.y + 2f, r.width - 6f, 16f), free + "/" + total, Look.RightMid(Look.Tiny), free > 0 ? (selected ? ink : Look.PaperDim) : Look.Bad);
            }
            else Look.Text(new Rect(r.x, r.y + 8f, r.width, 40f), "?", Look.Mid(CenterTitle()), ink);
            string label = (kind < 0 ? "Cualquiera" : kind == Arsenal.Heavy ? "Pesadas" : ClassName[kind]).ToUpperInvariant();
            Look.Text(new Rect(r.x, r.y + 52f, r.width, 22f), label, Look.Fit(Look.Mid(CenterLabel()), label, r.width - 10f), ink);
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed) Look.PlayClick();
            return pressed;
        }

        private GUIStyle centerLabelD;
        private GUIStyle centerTitleD;
        private GUIStyle classStyle;

        private GUIStyle CenterLabel()
        {
            if (centerLabelD == null) centerLabelD = new GUIStyle(Look.Label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            return centerLabelD;
        }

        private GUIStyle CenterTitle()
        {
            if (centerTitleD == null) centerTitleD = new GUIStyle(Look.Title) { alignment = TextAnchor.MiddleCenter, fontSize = 34 };
            return centerTitleD;
        }

        private GUIStyle ClassStyle()
        {
            if (classStyle == null) classStyle = new GUIStyle(Look.Heading) { fontSize = 22 };
            return classStyle;
        }

        /// <summary>Escuadras en columna, con sus plazas. Una plaza libre se pulsa para entrar con ese soldado.</summary>
        private void SquadColumn(Simulation sim, int side, bool first, Rect area)
        {
            const float rowH = 22f;
            float contentH = 0f;
            foreach (Squad q in sim.Squads) if (q.Side == side) contentH += 44f + q.Members.Length * rowH + 10f;
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0f, 0f, area.width - 18f, Mathf.Max(area.height, contentH)));
            float y = 0f;
            float w = area.width - (contentH > area.height ? 18f : 0f);
            foreach (Squad q in sim.Squads)
            {
                if (q.Side != side) continue;
                bool chosen = session.WantedSquad == q.Index;
                Rect card = new Rect(0f, y, w, 44f + q.Members.Length * rowH + 2f);
                Look.Glass(card, 12f, 0.8f);
                if (chosen) Look.Outline(card, new Color(0.96f, 0.63f, 0.2f, 0.8f), 12f);
                Rect head = new Rect(card.x, card.y, card.width, 40f);
                if (head.Contains(Event.current.mousePosition)) Look.Round(new Rect(head.x + 3f, head.y + 3f, head.width - 6f, head.height - 4f), new Color(1f, 1f, 1f, 0.06f), 10f);
                Look.Text(new Rect(card.x + 12f, card.y + 3f, card.width - 24f, 22f), SquadName(q), Look.Mid(Look.Label), chosen ? Look.Accent : Look.Paper);
                Look.Text(new Rect(card.x + 12f, card.y + 21f, card.width - 24f, 18f), TacticalPicture.OrderText(sim, q) + " · " + q.AliveCount + " en pie", Look.Tiny, Look.PaperDim);
                if (GUI.Button(head, "", GUIStyle.none))
                {
                    session.WantedSquad = chosen ? -1 : q.Index;
                    session.ApplyDeploymentPreferences();
                    Look.PlayClick();
                }
                for (int i = 0; i < q.Members.Length; i++)
                {
                    Soldier s = q.Members[i];
                    Rect b = new Rect(card.x + 4f, card.y + 42f + i * rowH, card.width - 8f, rowH - 2f);
                    bool free = s.Alive && s.ControllerId == Soldier.AiController;
                    bool over = free && b.Contains(Event.current.mousePosition);
                    if (over) Look.Round(b, new Color(1f, 1f, 1f, 0.14f), 6f);
                    Color c = !s.Alive ? Look.Pending : s.ControllerId != Soldier.AiController ? Look.Gold : Look.Paper;
                    Look.Image(new Rect(b.x + 4f, b.y + 1f, 18f, 18f), Look.Icon("Iconos/" + ClassName[s.Kind]), s.Alive ? Color.white : new Color(1f, 1f, 1f, 0.3f));
                    Look.Text(new Rect(b.x + 28f, b.y, b.width - 96f, b.height), ClassName[s.Kind] + (s.Role == Role.Leader ? "  ★" : "") + (s.ControllerId == GameSession.PlayerId ? "  (tú)" : ""), Look.Mid(Look.Small), c);
                    if (s.Alive) Look.Bar(new Rect(b.xMax - 58f, b.y + b.height / 2f - 2f, 50f, 4f), (float)s.Health / 100f, s.Health > 35 ? Look.Paper : Look.Bad);
                    else Look.Text(new Rect(b.xMax - 62f, b.y, 54f, b.height), "CAÍDO", Look.RightMid(Look.Tiny), Look.Bad);
                    if (over && GUI.Button(b, "", GUIStyle.none))
                    {
                        Look.PlayClick();
                        session.WantedSquad = q.Index;
                        session.WantedKind = s.Kind;
                        session.WantLeader = s.Role == Role.Leader;
                        Join(first, s.Id);
                    }
                }
                y += card.height + 10f;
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
            "Contra vehículos: lanzacohetes, minas y sacos terreros",
            "Precisión a distancia y aviso de amenazas",
            "Manda la escuadra: órdenes y objetivos",
            "Plaza única: arma pesada escoltada por dos fusileros",
        };

        private static readonly string[] ClassSpecial =
        {
            "Más cargadores de reserva que nadie y una granada de mano",
            "Caja de munición (4) y barricadas",
            "Dos granadas; el subfusil manda a menos de 40 m",
            "Cura a otros; la jeringuilla reanima salvo tiro en la cabeza",
            "Lanzacohetes, minas antitanque, sacos terreros y una granada",
            "Visor, prismáticos (4) y pistola. Con el fusil antitanque (cambia de arma con ›) perfora blindajes",
            "Órdenes con Q mantenida o el mapa (M); prismáticos (4) y pistola",
            "Con ‹ › eliges ametralladora con trípode, mortero o lanzallamas. Si caes, la plaza tarda 3 min en volver",
        };

        /// <summary>
        /// Tarjetas de equipo, como en Battlefield: el arma principal con su imagen y cuatro barras comparadas con
        /// el resto del arsenal (con ‹ › si tiene alternativa), la pistola, y los útiles y granadas con su tecla.
        /// </summary>
        private void Loadout(Simulation sim, int side, int kind, Rect r)
        {
            if (r.height < 60f) return;
            if (kind < 0)
            {
                Look.Text(new Rect(r.x, r.y + 10f, r.width, 40f), "Elige una clase para ver su equipo. Con «Cualquiera» entras en la primera plaza libre de la escuadra elegida.", Look.Small, Look.PaperDim);
                return;
            }
            Soldier sample = null;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side == side && s.Kind == kind) { sample = s; break; }
            }
            if (sample == null) return;
            float gap = 10f;
            float w1 = r.width * 0.54f, w2 = r.width * 0.2f, w3 = r.width - w1 - w2 - 2f * gap;

            // Arma principal.
            int count = sim.Arsenal.LongCount(side, kind);
            int chosen = session.WantedVariants[kind] % count;
            Weapon primary = sim.Arsenal.Long(side, kind, chosen);
            Rect c1 = new Rect(r.x, r.y, w1, r.height);
            Card(c1, "Arma principal");
            float imgW = c1.width * 0.6f;
            Look.Image(new Rect(c1.x + 10f, c1.y + 26f, imgW - 10f, c1.height - 64f), WeaponPicture(primary, Gunsmith.ModelFor(side, kind, sample.Id)), Color.white);
            string wname = primary.Name.ToUpperInvariant();
            float nameW = imgW - (count > 1 ? 124f : 0f);
            Look.Text(new Rect(c1.x + 14f, c1.yMax - 36f, nameW, 30f), wname, Look.Fit(Look.Mid(ClassStyle()), wname, nameW), Look.Paper);
            if (count > 1)
            {
                Rect prev = new Rect(c1.x + imgW - 64f, c1.yMax - 36f, 28f, 28f);
                Rect next = new Rect(c1.x + imgW - 32f, c1.yMax - 36f, 28f, 28f);
                Look.Text(new Rect(c1.x + imgW - 110f, c1.yMax - 36f, 42f, 28f), (chosen + 1) + "/" + count, Look.Mid(Look.Tiny), Look.PaperDim);
                if (Look.Button(prev, "‹", false, false, Look.Body)) session.WantedVariants[kind] = (chosen + count - 1) % count;
                if (Look.Button(next, "›", false, false, Look.Body)) session.WantedVariants[kind] = (chosen + 1) % count;
            }
            float sx = c1.x + imgW + 14f, sw = c1.xMax - sx - 14f;
            float[] stats = Stats(sim, primary);
            string[] names = { "DAÑO", "CADENCIA", "ALCANCE", "PRECISIÓN" };
            for (int i = 0; i < 4; i++)
            {
                float y = c1.y + 30f + i * ((c1.height - 40f) / 4f);
                Look.Text(new Rect(sx, y, sw, 16f), names[i], Look.Tiny, Look.PaperDim);
                Look.Pips(new Rect(sx, y + 17f, sw, 5f), Mathf.RoundToInt(stats[i] * 10f), 10, Look.Paper);
            }
            Look.Text(new Rect(sx, c1.y + 4f, sw, 18f), primary.Rounds + " + " + Simulation.SparesFor(primary, kind) + "×" + primary.Rounds, Look.RightMid(Look.Tiny), Look.PaperDim);

            // Pistola.
            Rect c2 = new Rect(c1.xMax + gap, r.y, w2, r.height);
            Card(c2, (sample.HasSidearm && sample.Secondary.Rocket ? "Antitanque · " : "Pistola · ") + Keys.Name(Act.Sidearm));
            if (sample.HasSidearm)
            {
                Look.Image(new Rect(c2.x + 14f, c2.y + 34f, c2.width - 28f, c2.height - 76f), Look.Icon("ArmasColor/" + IconKey(sample.Secondary.Name)) ?? Look.WeaponIcon(sample.Secondary.Name), Color.white);
                Look.Text(new Rect(c2.x + 14f, c2.yMax - 36f, c2.width - 28f, 30f), sample.Secondary.Name.ToUpperInvariant(), Look.Fit(Look.Mid(ClassStyle()), sample.Secondary.Name.ToUpperInvariant(), c2.width - 28f), Look.Paper);
            }
            else Look.Text(new Rect(c2.x + 14f, c2.y + 40f, c2.width - 28f, 30f), "—", Look.Mid(ClassStyle()), Look.PaperDim);

            // Útiles, granadas y lo propio de la clase.
            Rect c3 = new Rect(c2.xMax + gap, r.y, w3, r.height);
            Card(c3, "Equipo");
            float y3 = c3.y + 30f;
            for (int t = 1; t <= 3; t++)
            {
                string tool = PlayerInput.GadgetName(sim, sample, t);
                if (string.IsNullOrEmpty(tool)) continue;
                int n = t == 3 && kind == Arsenal.Engineer ? Simulation.MinesPerLife : t == 1 ? sample.MaxBandages : t == 2 && sample.IsMedic ? Soldier.SyringesPerLife : -1;
                y3 = GearSlot(c3.x + 10f, y3, c3.width - 20f, Keys.Name(PlayerInput.GadgetKey(t)), n > 0 ? tool + " × " + n : tool);
            }
            if (sample.Grenades > 0) y3 = GearSlot(c3.x + 10f, y3, c3.width - 20f, Keys.Name(Act.Grenade), "Granadas × " + sample.Grenades);
            if (y3 + 30f < c3.yMax) Look.Text(new Rect(c3.x + 12f, y3 + 2f, c3.width - 24f, c3.yMax - y3 - 6f), ClassSpecial[kind], WrapTiny(), Look.PaperDim);
        }

        private static GUIStyle wrapTiny;

        private static GUIStyle WrapTiny()
        {
            if (wrapTiny == null) wrapTiny = new GUIStyle(Look.Tiny) { wordWrap = true };
            return wrapTiny;
        }

        private static void Card(Rect r, string label)
        {
            Look.Round(r, new Color(1f, 1f, 1f, 0.05f), 12f);
            Look.Outline(r, new Color(1f, 1f, 1f, 0.08f), 12f);
            Look.Text(new Rect(r.x + 12f, r.y + 6f, r.width - 24f, 18f), label.ToUpperInvariant(), Look.Label, Look.PaperDim);
        }

        /// <summary>
        /// Imagen del arma: la suya si existe y, si no (las armas del catálogo de Blender), la de su familia.
        /// </summary>
        private static Texture2D WeaponPicture(Weapon w, int model)
        {
            Texture2D t = Look.Icon("ArmasColor/" + IconKey(PictureName(w, model)));
            if (t == null && (w.Mortar || w.Flame)) return Look.WeaponIcon(w.Name);
            if (t != null || string.IsNullOrEmpty(w.Model)) return t ?? Look.WeaponIcon(w.Name);
            int m = Gunsmith.Closest(w.Model);
            string family = m == Gunsmith.Degtyarev || m == Gunsmith.Zb26 ? "fusil_ametrallador"
                : m == Gunsmith.Naranjero || m == Gunsmith.Mp28 ? "subfusil"
                : m == Gunsmith.Mosqueton ? "mosqueton"
                : m == Gunsmith.Pistol ? "pistola"
                : m == Gunsmith.ScopedRifle ? "fusil_con_visor"
                : m == Gunsmith.LeverCarbine ? "carabina_de_palanca"
                : m == Gunsmith.Shotgun ? "escopeta_de_corredera"
                : "fusil";
            return Look.Icon("ArmasColor/" + family) ?? Look.WeaponIcon(w.Name);
        }

        /// <summary>El fusil ametrallador republicano lleva plato encima y el nacional, cargador: cada uno con su imagen.</summary>
        private static string PictureName(Weapon w, int model)
        {
            return string.IsNullOrEmpty(w.Model) && model == Gunsmith.Degtyarev ? "Fusil ametrallador de plato" : w.Name;
        }

        private static string IconKey(string weaponName)
        {
            return weaponName.ToLowerInvariant().Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u').Replace('ñ', 'n').Replace(' ', '_');
        }

        private Simulation statsFor;
        private float[] statsMax;

        /// <summary>Daño, cadencia, alcance y precisión de 0 a 1, comparados con las armas de esta partida.</summary>
        private float[] Stats(Simulation sim, Weapon w)
        {
            if (statsFor != sim || statsMax == null)
            {
                statsFor = sim;
                statsMax = new float[4];
                foreach (Soldier s in sim.Soldiers)
                {
                    Accumulate(s.Primary);
                    for (int v = 1; v < sim.Arsenal.LongCount(s.Side, s.Kind); v++) Accumulate(sim.Arsenal.Long(s.Side, s.Kind, v));
                }
            }
            float[] raw = Raw(w);
            float[] result = new float[4];
            for (int i = 0; i < 4; i++) result[i] = statsMax[i] > 0f ? Mathf.Clamp01(raw[i] / statsMax[i]) : 0f;
            return result;
        }

        private void Accumulate(Weapon w)
        {
            if (w == null) return;
            float[] raw = Raw(w);
            for (int i = 0; i < 4; i++) statsMax[i] = Mathf.Max(statsMax[i], raw[i]);
        }

        private static float[] Raw(Weapon w)
        {
            int interval = w.PlayerIntervalTicks > 0 ? w.PlayerIntervalTicks : w.IntervalTicks;
            // Las automáticas se comparan por su cadencia real (disparos por minuto).
            float rate = w.Automatic() && w.Rpm > 0.0 ? (float)(w.Rpm / (Simulation.TicksPerSecond * 60.0)) : 1f / Mathf.Max(1, interval);
            return new[]
            {
                (float)(w.DamageMax * w.Pellets),
                rate,
                (float)w.Range,
                1f / ((float)w.Spread + 0.004f),
            };
        }

        private static float GearSlot(float x, float y, float w, string key, string what)
        {
            Look.Round(new Rect(x, y, w, 26f), new Color(1f, 1f, 1f, 0.05f), 6f);
            Look.Key(x + 3f, y + 2f, key);
            // La tecla puede ser larga («3 Y CLIC»): el texto empieza donde acaba.
            float kw = Mathf.Max(18f, Look.KeyCap.CalcSize(new GUIContent(key)).x + 12f);
            float tx = x + 3f + kw + 10f;
            Look.Text(new Rect(tx, y, x + w - tx - 6f, 26f), what, Look.Fit(Look.Mid(Look.Small), what, x + w - tx - 6f), Look.Paper);
            return y + 30f;
        }

        /// <summary>Función (fila o jefe) y qué pasará al pedir esta clase.</summary>
        private void RoleAndSlot(Simulation sim, int side, int kind, Rect r)
        {
            GUI.enabled = session.WantedKind <= 0;
            int roleStep = Look.Stepper(new Rect(r.x, r.y, r.width, 36f), "Función", session.WantLeader ? "Jefe" : "Fila");
            GUI.enabled = true;
            if (roleStep != 0)
            {
                session.WantLeader = !session.WantLeader;
                session.ApplyDeploymentPreferences();
            }
            string note = kind < 0 ? "Cualquier plaza libre" : SlotState(sim, side, kind);
            Look.Text(new Rect(r.x + 4f, r.y + 42f, r.width - 4f, r.height - 42f), note, Look.Small, note.StartsWith("Libre") ? Look.Good : Look.Gold);
        }

        private static string SquadName(Squad q)
        {
            return q.Heavy ? "ARMAS PESADAS" : "ESCUADRA " + (q.Index + 1);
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
            int free = 0, fallen = 0, total = 0, squad = -1, back = int.MaxValue;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side != side || s.Kind != kind) continue;
                total++;
                if (!s.Alive)
                {
                    fallen++;
                    back = Mathf.Min(back, s.RespawnTick - sim.Tick);
                }
                else if (s.ControllerId == Soldier.AiController)
                {
                    free++;
                    if (squad < 0) squad = s.SquadIndex;
                }
            }
            if (free > 0) return "Libre: " + ClassName[kind] + " en la escuadra " + (squad + 1) + (total == 1 ? " (plaza única)" : "");
            if (fallen > 0 && kind == Arsenal.Heavy && back > 0) return "Armas pesadas: el especialista ha caído; otro llega en " + Mathf.CeilToInt(back / (float)Simulation.TicksPerSecond) + " s";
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
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Guardar la batalla")) session.SaveBattle();
            y += 50f;
            if (Look.Button(new Rect(box.x + 30f, y, w, 42f), "Cargar la batalla", false, !GameSession.HasSave())) session.LoadBattle();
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
