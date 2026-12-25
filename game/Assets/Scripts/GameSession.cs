using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Recuento de la partida del jugador, para el resultado y el historial.</summary>
    public sealed class Tally
    {
        public int Kills;
        public int Deaths;
        public int Shots;
        public int Hits;
        public readonly int[] Fallen = new int[2];
        /// <summary>Lo mismo, repartido por la clase del soldado que se llevaba en cada momento.</summary>
        public readonly ClassTally ByClass = new ClassTally();
        /// <summary>Pasos de simulación con cada clase; se pasan a segundos al anotar la batalla.</summary>
        public readonly int[] ClassTicks = new int[Arsenal.Classes.Length];
        public bool Recorded;
        public BattleRecord Record;

        /// <summary>Todas las cifras en fila, para el guardado. Las que se añadan van al final.</summary>
        public int[] Pack()
        {
            List<int> all = new List<int> { Kills, Deaths, Shots, Hits, Fallen[0], Fallen[1] };
            foreach (int[] row in Rows()) all.AddRange(row);
            return all.ToArray();
        }

        /// <summary>Recupera lo de Pack. Un guardado anterior, sin cifras, empieza la cuenta de cero.</summary>
        public void Unpack(int[] all)
        {
            int[][] rows = Rows();
            // Un guardado de cuando había menos clases trae filas más cortas: las que faltan quedan a cero.
            int width = (all.Length - 6) / rows.Length;
            if (width <= 0 || width > Arsenal.Classes.Length || all.Length != 6 + rows.Length * width) return;
            Kills = all[0];
            Deaths = all[1];
            Shots = all[2];
            Hits = all[3];
            Fallen[0] = all[4];
            Fallen[1] = all[5];
            for (int r = 0; r < rows.Length; r++) Array.Copy(all, 6 + r * width, rows[r], 0, width);
        }

        private int[][] Rows()
        {
            return new[] { ByClass.Kills, ByClass.Deaths, ByClass.Shots, ByClass.Hits, ClassTicks };
        }
    }

    /// <summary>
    /// Une el núcleo con Unity. Se crea sola al arrancar, incluso en una escena vacía.
    /// La simulación avanza a su paso fijo; la vista solo interpola y nunca decide.
    /// </summary>
    public sealed class GameSession : MonoBehaviour
    {
        public const int PlayerId = 1;
        private const float StepTime = 1f / Simulation.TicksPerSecond;

        public Simulation Sim { get; private set; }
        public PlayerSeat Seat { get; private set; }
        public Scenario Scenario { get; private set; }
        public bool Paused;
        public float TimeScale = 1f;
        public bool Benchmarking { get; private set; }
        /// <summary>Fracción entre el paso anterior y el actual.</summary>
        public float Blend { get; private set; }
        public Vector3[] Previous { get; private set; }
        /// <summary>Último aviso para el jugador: guardado, error de escenario...</summary>
        public string Message { get; private set; }
        /// <summary>Sucesos nuevos del núcleo, en orden. Los usan la vista, el sonido y el marcador.</summary>
        public event Action<GameEvent> Happened;
        public event Action BattleStarted;

        /// <summary>La batalla de fondo del menú principal: solo bots, nadie la juega.</summary>
        public bool InMenu { get; private set; }
        /// <summary>El jugador aún no ha elegido dónde desplegar: la batalla espera.</summary>
        public bool AwaitingDeploy { get; private set; }
        public Tally Tally { get; private set; }
        /// <summary>Órdenes aceptadas por la escuadra del jugador; el instructor lo usa para su lista.</summary>
        public int OrdersGiven;
        /// <summary>Quiere mandar la escuadra al desplegar.</summary>
        public bool WantLeader;

        /// <summary>Preferencias del jugador para su soldado; -1 si da igual.</summary>
        public int WantedSquad = -1;
        public int WantedKind = -1;
        /// <summary>F03-040: 0 el arma larga de la clase; 1 la alternativa (carabina de palanca o escopeta).</summary>
        /// <summary>Arma larga elegida para cada clase al desplegar (0 la de la clase).</summary>
        public readonly int[] WantedVariants = new int[Arsenal.Classes.Length];
        /// <summary>Vehículo de su bando en el que quiere salir esta vez, o -1 a pie. Se gasta al desplegar.</summary>
        public int WantedVehicle = -1;
        private int armedSoldier = -1;
        private int armedDeaths = -1;
        private const int RespawnDelay = 5 * Simulation.TicksPerSecond;
        private int playedSide;
        private float pending;
        private int seenEvents;
        private float menuRestart;
        private BattlefieldView view;
        private CameraRig rig;
        public CameraRig Rig { get { return rig; } }
        private PlayerInput input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            Prefs.Load();
            Records.Load();
            GameObject root = new GameObject("Frente 1936");
            GameSession session = root.AddComponent<GameSession>();
            FrameBenchmark benchmark = root.AddComponent<FrameBenchmark>();
            benchmark.Setup(session);
            session.Benchmarking = benchmark.Requested;
            Prefs.Apply(applyDisplay: !session.Benchmarking);
            Look.Prepare(root);
            session.Message = "";
            session.Tally = new Tally();
            session.view = root.AddComponent<BattlefieldView>();
            session.rig = root.AddComponent<CameraRig>();
            session.input = root.AddComponent<PlayerInput>();
            session.rig.Setup(session);
            session.input.Setup(session, session.rig);
            root.AddComponent<BattleAudio>().Setup(session, session.rig);
            root.AddComponent<HeldWeapon>().Setup(session, session.rig);
            root.AddComponent<Hud>().Setup(session, session.rig);
            root.AddComponent<TrainingCoach>().Setup(session);
            root.AddComponent<MainMenu>().Setup(session, session.rig);
            root.AddComponent<MapPhotos>().Setup(session);
            root.AddComponent<Pantallazos>().Setup(session);
            root.AddComponent<RevisionCombate>().Setup(session);
            if (!benchmark.Requested) session.StartBackground();
        }

        private static string ScenarioFolder()
        {
            return Path.Combine(Application.streamingAssetsPath, "Scenarios");
        }

        private static string SavePath()
        {
            return Path.Combine(Application.persistentDataPath, "batalla.guardado");
        }

        public static bool HasSave()
        {
            // P6-06: también un .nuevo que quedó sin renombrar al cerrarse el juego; la carga lo recupera.
            return SaveFile.Exists(SavePath());
        }

        /// <summary>Lee un escenario de disco y sus plantas relativas, sin permitir salidas de su carpeta.</summary>
        private static ScenarioResult ReadScenario(string path)
        {
            string folder = Path.GetFullPath(Path.GetDirectoryName(path));
            return Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.GetFullPath(Path.Combine(folder, relative))));
        }

        /// <summary>Escenarios válidos de la carpeta de datos. Los que fallan se avisan y se omiten.</summary>
        public List<Scenario> ListScenarios()
        {
            List<Scenario> found = new List<Scenario>();
            if (!Directory.Exists(ScenarioFolder()))
            {
                Message = "No se encuentra la carpeta de escenarios.";
                return found;
            }
            string[] files = Directory.GetFiles(ScenarioFolder(), "*.scenario");
            Array.Sort(files, string.CompareOrdinal);
            foreach (string file in files)
            {
                ScenarioResult read = ReadScenario(file);
                // El campo de entrenamiento tiene su propia entrada en el menú.
                if (read.Scenario != null && read.Scenario.Config.Training) continue;
                if (read.Scenario != null) found.Add(read.Scenario);
                else Message = Path.GetFileName(file) + ": " + read.Error;
            }
            // Primero los mapas para jugar, luego los históricos y al final los de pruebas; dentro, por archivo.
            List<Scenario> sorted = new List<Scenario>();
            for (int rank = 0; rank <= Scenario.Purposes.Length; rank++)
                foreach (Scenario s in found) if (PurposeRank(s) == rank) sorted.Add(s);
            return sorted;
        }

        /// <summary>Posición de la clase del mapa en los menús; sin clase, al final.</summary>
        public static int PurposeRank(Scenario s)
        {
            int rank = Array.IndexOf(Scenario.Purposes, s.Purpose);
            return rank < 0 ? Scenario.Purposes.Length : rank;
        }

        public static readonly string[] PurposeNames = { "Principales", "Históricos", "Experimentales", "Entrenamiento", "Galerías", "Antiguos", "Sin clasificar" };

        /// <summary>Escenario del campo de entrenamiento, o null si falta o no es válido.</summary>
        public Scenario TrainingScenario()
        {
            return TrainingScenario("training.scenario");
        }

        /// <summary>L0-01: el campo de pruebas plano es otro escenario en modo entrenamiento.</summary>
        public const string FlatRangeFile = "campo_de_pruebas.scenario";

        /// <summary>Un escenario en modo entrenamiento de la carpeta de datos, o null si falta o no es válido.</summary>
        public Scenario TrainingScenario(string name)
        {
            string file = Path.Combine(ScenarioFolder(), name);
            if (!File.Exists(file))
            {
                Message = "Falta " + name + " en la carpeta de escenarios.";
                return null;
            }
            ScenarioResult read = ReadScenario(file);
            if (read.Scenario == null) Message = name + ": " + read.Error;
            return read.Scenario;
        }

        public const string SectorAssault = "Asalto por sectores";

        /// <summary>Conquista, Asalto por sectores (varias fases), Asalto (una sola) o Entrenamiento.</summary>
        public static string ModeName(Scenario s)
        {
            if (s.Config.Training) return "Entrenamiento";
            if (!s.Config.Offensive) return "Conquista";
            return s.Phases.Count <= 1 ? "Asalto" : SectorAssault;
        }

        /// <summary>Nombre del mapa sin el tamaño. Todos los mapas actuales son provisionales.</summary>
        public static string MapName(Scenario s)
        {
            // Revisión 6: la orden 'map' del escenario agrupa sus modos bajo un mismo mapa.
            if (!string.IsNullOrEmpty(s.MapName)) return s.MapName;
            string name = s.Name;
            int cut = name.IndexOf(" contra ");
            if (cut > 0)
            {
                int space = name.LastIndexOf(' ', cut - 1);
                if (space > 0) name = name.Substring(0, space);
            }
            if (name == "Conquista") return "Campo de pruebas";
            if (name == "Ofensiva") return "Cerros de pruebas";
            if (name == "Asalto") return "Granja de pruebas";
            if (name == "Frente") return "Línea del frente";
            return name;
        }

        public static bool MainVillage(Scenario s)
        {
            return s.Name.StartsWith("Pueblo de la Vega", System.StringComparison.Ordinal);
        }

        public static bool MediterraneanVillage(Scenario scenario)
        {
            return scenario.MapName == "Pueblo Mediterráneo" && !scenario.Config.Offensive;
        }

        private const int MenuSoldiers = 12;

        /// <summary>Batalla de bots detrás del menú, con otra semilla cada vez.</summary>
        public void StartBackground()
        {
            List<Scenario> all = ListScenarios();
            if (all.Count == 0) return;
            Scenario pick = all[0];
            foreach (Scenario s in all)
            {
                if (MediterraneanVillage(s)) { pick = s; break; }
                if (MainVillage(s) && !MainVillage(pick)) pick = s;
            }
            pick.Config.Seed = new System.Random().Next(1, 999999);
            // Es un fondo: con una docena por bando hay vida de sobra y el menú gasta mucho menos.
            pick.Resize(MenuSoldiers);
            InMenu = true;
            TimeScale = 1f;
            playedSide = -1;
            Prefs.Relax(true);
            Scenario = pick;
            Show(pick.Start(), -1);
            if (BattleStarted != null) BattleStarted();
        }

        /// <summary>Empieza una batalla. side: 0, 1 o -1 para observar.</summary>
        public void StartBattle(Scenario scenario, int side)
        {
            InMenu = false;
            playedSide = side;
            Scenario = scenario;
            Show(scenario.Start(), side);
            if (BattleStarted != null) BattleStarted();
        }

        private void Show(Simulation sim, int side)
        {
            Sim = sim;
            sim.WarmRoads();
            // El primer paso busca la primera ruta de todos: 0,2 s en el mapa grande. Mejor con la pantalla de carga puesta.
            if (sim.Tick == 0) sim.Step();
            Previous = new Vector3[Sim.Soldiers.Length];
            RememberPositions();
            if (!InMenu) Prefs.Relax(false);
            pending = 0f;
            Blend = 0f;
            seenEvents = Sim.Events.Count;
            Paused = false;
            menuRestart = 0f;
            Tally = new Tally();
            // Leer y levantar el mapa deja cientos de megas de restos. Se recogen aquí, con la pantalla de carga puesta.
            System.GC.Collect();
            view.Build(this);
            System.GC.Collect();
            WantedVehicle = -1;
            armedSoldier = -1;
            Seat = side < 0 ? null : new PlayerSeat(PlayerId, side);
            AwaitingDeploy = Seat != null;
            if (Seat != null)
            {
                Seat.RespawnDelay = RespawnDelay;
                ApplyDeploymentPreferences();
            }
            rig.BeginBattle(side);
        }

        /// <summary>Entra en combate: con un soldado concreto, o con las preferencias si es -1.</summary>
        public void Deploy(int soldierId)
        {
            if (Seat == null || Sim == null) return;
            AwaitingDeploy = false;
            ApplyDeploymentPreferences();
            // Si el elegido ya no está disponible, Enter busca otro según las preferencias.
            if (soldierId >= 0) Seat.Take(Sim, soldierId);
            Seat.Enter(Sim);
            rig.PlayAgain();
        }

        /// <summary>Entrenamiento: suelta el soldado actual y entra con las preferencias.</summary>
        public void Redeploy()
        {
            if (Seat == null || Sim == null) return;
            ApplyDeploymentPreferences();
            Seat.Leave(Sim);
            Seat.Enter(Sim);
            rig.PlayAgain();
        }

        /// <summary>
        /// F03-040: al tomar un soldado o al reaparecer, lleva el arma larga elegida en el despliegue. No cambia a
        /// mitad de una vida: así elegir no sirve para rellenar munición.
        /// </summary>
        private void ArmChosenWeapon()
        {
            if (Seat == null || Seat.SoldierId < 0)
            {
                armedSoldier = -1;
                return;
            }
            Soldier s = Sim.Soldiers[Seat.SoldierId];
            if (!s.Alive || (armedSoldier == s.Id && armedDeaths == s.Deaths)) return;
            armedSoldier = s.Id;
            armedDeaths = s.Deaths;
            int variant = WantedVariants[s.Kind];
            if (variant >= Sim.Arsenal.LongCount(s.Side, s.Kind)) variant = 0;
            Sim.ChooseWeapon(PlayerId, s.Id, variant);
            if (WantedVehicle < 0 || AwaitingDeploy) return;
            int wanted = WantedVehicle;
            WantedVehicle = -1;
            string why = Sim.TakeVehicle(PlayerId, s.Id, wanted);
            if (why.Length > 0) Say("Sales a pie: " + Sim.World.Vehicles[wanted].Model.Name + " " + (why == "ocupado" || why == "en marcha" ? "está " + why : why.StartsWith("vuelve") ? why : "tiene " + why));
        }

        public void ApplyDeploymentPreferences()
        {
            if (Seat == null) return;
            Seat.WantedSquad = WantedSquad;
            Seat.WantedKind = WantedKind;
            Seat.ClassFirst = WantedKind >= 0;
            Seat.WantedLeader = WantLeader;
        }

        public void Say(string message)
        {
            Message = message;
        }

        public void Restart()
        {
            StartBattle(Scenario, playedSide);
        }

        /// <summary>Deja la batalla y vuelve al menú, con su batalla de fondo.</summary>
        public void EndBattle()
        {
            view.Clear();
            Sim = null;
            Seat = null;
            AwaitingDeploy = false;
            StartBackground();
        }

        public void SaveBattle()
        {
            if (Sim == null || Sim.Finished || InMenu) return;
            try
            {
                // P6-06: primero a batalla.guardado.nuevo y después un reemplazo atómico: nunca falta una batalla válida.
                string side = SaveFile.Header(Seat == null ? -1 : Seat.Side, Tally.Pack());
                SaveFile.Write(SavePath(), side + SaveGame.Save(Scenario, Sim));
                Message = "Batalla guardada.";
            }
            // P6-06: una carpeta sin permiso de escritura da UnauthorizedAccessException, que no es IOException.
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Message = "No se pudo guardar: " + e.Message;
            }
        }

        public void LoadBattle()
        {
            if (!HasSave())
            {
                Message = "No hay ninguna batalla guardada.";
                return;
            }
            string text;
            try
            {
                text = SaveFile.Read(SavePath(), SaveFile.Playable);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Message = "No se pudo leer el guardado: " + e.Message;
                return;
            }
            if (text == null)
            {
                // Solo queda un .nuevo que no se puede cargar: se deja en disco, sin tocarlo.
                Message = "El guardado está dañado.";
                return;
            }
            int side;
            int[] personal;
            string battle;
            if (!SaveFile.Split(text, out side, out personal, out battle))
            {
                Message = "El guardado está dañado.";
                return;
            }
            LoadResult loaded = SaveGame.Load(battle);
            if (loaded.Sim == null)
            {
                Message = "No se pudo cargar: " + loaded.Error + ".";
                return;
            }
            // El soldado que llevaba el jugador vuelve a la IA hasta que tome uno.
            foreach (Soldier s in loaded.Sim.Soldiers)
            {
                if (s.ControllerId != Soldier.AiController) loaded.Sim.AssignController(s.Id, Soldier.AiController);
            }
            InMenu = false;
            Scenario = loaded.Scenario;
            playedSide = side;
            Show(loaded.Sim, side);
            Tally.Unpack(personal);
            Message = "Batalla cargada.";
            if (BattleStarted != null) BattleStarted();
        }

        /// <summary>
        /// El plano del núcleo (x, y) pasa a ser (x, z), con el norte hacia arriba.
        /// El suelo usa la misma rejilla que la vista del núcleo: edificios, atrezo, soldados y camiones
        /// no pueden quedar enterrados o flotando por aplicar cada uno su propia altura.
        /// </summary>
        public Vector3 ToWorld(double x, double y)
        {
            return new Vector3((float)x, (float)Sim.World.Ground(x, y), (float)(Sim.World.Height - y));
        }

        /// <summary>Una posición ya transformada se adapta al relieve conservando su desplazamiento vertical.</summary>
        public Vector3 OnGround(Vector3 position, float aboveGround)
        {
            double x = position.x;
            double y = Sim.World.Height - position.z;
            position.y = (float)Sim.World.Ground(x, y) + aboveGround;
            return position;
        }

        public Vector3 PositionOf(int soldierId)
        {
            Soldier s = Sim.Soldiers[soldierId];
            Vector3 now = ToWorld(s.X, s.Y);
            // Una reaparición no se interpola: sería un salto visible por el mapa.
            Vector3 at = Vector3.Distance(Previous[soldierId], now) > 3f ? now : Vector3.Lerp(Previous[soldierId], now, Blend);
            // Salto o franqueo: el cuerpo (y la cámara que lo sigue) suben con el arco del núcleo.
            at.y += (float)Sim.JumpHeight(s, Blend);
            if (s.ChuteZ > 0.0) at.y += (float)s.ChuteZ + (1f - Blend) * 5.5f / Simulation.TicksPerSecond;
            return at;
        }

        private void RememberPositions()
        {
            for (int i = 0; i < Previous.Length; i++) Previous[i] = ToWorld(Sim.Soldiers[i].X, Sim.Soldiers[i].Y);
        }

        private void Count(GameEvent e)
        {
            int me = Seat == null ? -1 : Seat.SoldierId;
            if (e.Type == GameEvent.Death)
            {
                Tally.Fallen[Sim.Soldiers[e.A].Side]++;
                if (me >= 0 && e.A == me)
                {
                    Tally.Deaths++;
                    Tally.ByClass.Deaths[KindOf(me)]++;
                }
                if (me >= 0 && e.B == me)
                {
                    Tally.Kills++;
                    Tally.ByClass.Kills[KindOf(me)]++;
                }
            }
            else if (me >= 0 && e.Type == GameEvent.Shot && e.A == me)
            {
                Tally.Shots++;
                Tally.ByClass.Shots[KindOf(me)]++;
            }
            else if (me >= 0 && e.Type == GameEvent.Hit && e.B == me)
            {
                Tally.Hits++;
                Tally.ByClass.Hits[KindOf(me)]++;
            }
        }

        private int KindOf(int soldier)
        {
            int kind = Sim.Soldiers[soldier].Kind;
            return kind < 0 || kind >= Arsenal.Classes.Length ? 0 : kind;
        }

        /// <summary>Al terminar una batalla jugada, la anota en el perfil una sola vez.</summary>
        private void RecordIfDone()
        {
            if (!Sim.Finished || Tally.Recorded || InMenu || Seat == null || Scenario.Config.Training) return;
            Tally.Recorded = true;
            BattleRecord r = new BattleRecord
            {
                When = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                Map = MapName(Scenario),
                Mode = ModeName(Scenario),
                Side = Scenario.Config.SideNames[Seat.Side],
                Result = Sim.Winner < 0 ? "Empate" : Sim.Winner == Seat.Side ? "Victoria" : "Derrota",
                Kills = Tally.Kills,
                Deaths = Tally.Deaths,
                Shots = Tally.Shots,
                Hits = Tally.Hits,
                Seconds = Sim.Tick / Simulation.TicksPerSecond
            };
            for (int k = 0; k < Arsenal.Classes.Length; k++) Tally.ByClass.Seconds[k] = Tally.ClassTicks[k] / Simulation.TicksPerSecond;
            Records.Add(r, Tally.ByClass);
            Tally.Record = r;
        }

        private float quietUntil;
        private double stepMs;
        /// <summary>Lo que ha tardado la simulación en este fotograma, en milisegundos; 0 si no tocaba paso.</summary>
        public double StepMs { get { return stepMs; } }
        private int memoryPasses;

        /// <summary>
        /// Deja en el registro del jugador cada parón de más de 50 ms con lo que coincidió: así se sabe si viene de la
        /// simulación, de la memoria o del dibujo sin abrir el Profiler. Uno por segundo como mucho.
        /// </summary>
        private void NoteHitch()
        {
            int passes = System.GC.CollectionCount(0);
            float frame = Time.unscaledDeltaTime * 1000f;
            if (frame > 50f && Time.unscaledTime > quietUntil && !InMenu && Sim.Tick > 100)
            {
                quietUntil = Time.unscaledTime + 1f;
                string what = "";
                for (int i = Sim.Events.Count - 1; i >= 0 && Sim.Events[i].Tick >= Sim.Tick - 3; i--)
                    if (Sim.Events[i].Type != GameEvent.Shot) what += " " + Sim.Events[i].Type;
                Debug.Log("[TIRÓN] " + frame.ToString("0") + " ms · paso " + Sim.Tick + " · simulación " + stepMs.ToString("0.0") + " ms" + (passes > memoryPasses ? " · recogida de memoria" : "") + " · sucesos:" + what);
            }
            memoryPasses = passes;
        }

        private void Update()
        {
            if (Sim == null) return;
            NoteHitch();
            stepMs = 0.0;
            // Guardar y cargar: desde la pausa (Esc). Sin teclas de función, que muchos teclados no tienen.
            if (InMenu && Sim.Finished)
            {
                // El fondo del menú vuelve a empezar al poco de terminar.
                if (menuRestart <= 0f) menuRestart = Time.unscaledTime + 4f;
                else if (Time.unscaledTime > menuRestart) StartBackground();
                return;
            }
            if (Paused || Sim.Finished || AwaitingDeploy) return;
            // Tope de medio segundo: tras un parón no intenta recuperar todo de golpe.
            pending = Mathf.Min(pending + Time.deltaTime * TimeScale, 0.5f);
            while (pending >= StepTime && !Sim.Finished)
            {
                pending -= StepTime;
                RememberPositions();
                input.SubmitIntent();
                long began = System.Diagnostics.Stopwatch.GetTimestamp();
                Sim.Step();
                stepMs += (System.Diagnostics.Stopwatch.GetTimestamp() - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                for (; seenEvents < Sim.Events.Count; seenEvents++)
                {
                    Count(Sim.Events[seenEvents]);
                    if (Happened != null) Happened(Sim.Events[seenEvents]);
                }
                if (Seat != null) Seat.Update(Sim);
                ArmChosenWeapon();
                if (Seat != null && Seat.SoldierId >= 0 && Sim.Soldiers[Seat.SoldierId].Alive) Tally.ClassTicks[KindOf(Seat.SoldierId)]++;
            }
            Blend = pending / StepTime;
            RecordIfDone();
        }
    }
}
