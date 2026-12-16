using System;
using System.Collections.Generic;
using System.IO;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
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
        /// <summary>Fracción entre el paso anterior y el actual.</summary>
        public float Blend { get; private set; }
        public Vector3[] Previous { get; private set; }
        /// <summary>Último aviso para el jugador: guardado, error de escenario...</summary>
        public string Message { get; private set; }
        /// <summary>Sucesos nuevos del núcleo, en orden. Los usan la vista, el sonido y el marcador.</summary>
        public event Action<GameEvent> Happened;
        public event Action BattleStarted;

        /// <summary>Preferencias del jugador para su soldado; -1 si da igual.</summary>
        public int WantedSquad = -1;
        public int WantedKind = -1;
        private const int RespawnDelay = 4 * Simulation.TicksPerSecond;
        private int playedSide;
        private float pending;
        private int seenEvents;
        private BattlefieldView view;
        private CameraRig rig;
        private PlayerInput input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            GameObject root = new GameObject("Frente 1936");
            GameSession session = root.AddComponent<GameSession>();
            session.Message = "";
            session.view = root.AddComponent<BattlefieldView>();
            session.rig = root.AddComponent<CameraRig>();
            session.input = root.AddComponent<PlayerInput>();
            session.rig.Setup(session);
            session.input.Setup(session, session.rig);
            root.AddComponent<BattleAudio>().Setup(session, session.rig);
            root.AddComponent<HeldWeapon>().Setup(session, session.rig);
            root.AddComponent<Hud>().Setup(session, session.rig);
            root.AddComponent<FrameBenchmark>().Setup(session);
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
            return File.Exists(SavePath());
        }

        /// <summary>Escenarios válidos de la carpeta de datos. Los que fallan se avisan y se omiten.</summary>
        public List<Scenario> ListScenarios()
        {
            List<Scenario> found = new List<Scenario>();
            Message = "";
            if (!Directory.Exists(ScenarioFolder()))
            {
                Message = "No se encuentra la carpeta de escenarios.";
                return found;
            }
            string[] files = Directory.GetFiles(ScenarioFolder(), "*.scenario");
            Array.Sort(files, string.CompareOrdinal);
            foreach (string file in files)
            {
                ScenarioResult read = Scenario.Read(File.ReadAllText(file));
                if (read.Scenario != null) found.Add(read.Scenario);
                else Message = Path.GetFileName(file) + ": " + read.Error;
            }
            return found;
        }

        /// <summary>Empieza una batalla. side: 0, 1 o -1 para observar.</summary>
        public void StartBattle(Scenario scenario, int side)
        {
            playedSide = side;
            Scenario = scenario;
            Show(scenario.Start(), side);
            if (BattleStarted != null) BattleStarted();
        }

        private void Show(Simulation sim, int side)
        {
            Sim = sim;
            Previous = new Vector3[Sim.Soldiers.Length];
            RememberPositions();
            pending = 0f;
            Blend = 0f;
            seenEvents = Sim.Events.Count;
            Paused = false;
            view.Build(this);
            Seat = side < 0 ? null : new PlayerSeat(PlayerId, side);
            if (Seat != null)
            {
                Seat.RespawnDelay = RespawnDelay;
                Seat.WantedSquad = WantedSquad;
                Seat.WantedKind = WantedKind;
                Seat.Enter(Sim);
            }
            rig.BeginBattle(side);
        }

        public void Say(string message)
        {
            Message = message;
        }

        public void Restart()
        {
            StartBattle(Scenario, playedSide);
        }

        public void EndBattle()
        {
            view.Clear();
            Sim = null;
            Seat = null;
        }

        public void SaveBattle()
        {
            if (Sim == null || Sim.Finished) return;
            try
            {
                // Primero a un archivo aparte: un fallo a medias no estropea el guardado anterior.
                string side = (Seat == null ? -1 : Seat.Side) + "\n";
                string temporary = SavePath() + ".nuevo";
                File.WriteAllText(temporary, side + SaveGame.Save(Scenario, Sim));
                if (File.Exists(SavePath())) File.Delete(SavePath());
                File.Move(temporary, SavePath());
                Message = "Batalla guardada.";
            }
            catch (IOException e)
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
                text = File.ReadAllText(SavePath());
            }
            catch (IOException e)
            {
                Message = "No se pudo leer el guardado: " + e.Message;
                return;
            }
            int cut = text.IndexOf('\n');
            int side;
            if (cut < 0 || !int.TryParse(text.Substring(0, cut), out side) || side < -1 || side > 1)
            {
                Message = "El guardado está dañado.";
                return;
            }
            LoadResult loaded = SaveGame.Load(text.Substring(cut + 1));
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
            Scenario = loaded.Scenario;
            playedSide = side;
            Show(loaded.Sim, side);
            Message = "Batalla cargada.";
            if (BattleStarted != null) BattleStarted();
        }

        /// <summary>El plano del núcleo (x, y) pasa a ser (x, z), con el norte hacia arriba.</summary>
        public Vector3 ToWorld(double x, double y)
        {
            return new Vector3((float)x, 0f, (float)(Sim.World.Height - y));
        }

        public Vector3 PositionOf(int soldierId)
        {
            Soldier s = Sim.Soldiers[soldierId];
            Vector3 now = ToWorld(s.X, s.Y);
            // Una reaparición no se interpola: sería un salto visible por el mapa.
            return Vector3.Distance(Previous[soldierId], now) > 3f ? now : Vector3.Lerp(Previous[soldierId], now, Blend);
        }

        private void RememberPositions()
        {
            for (int i = 0; i < Previous.Length; i++) Previous[i] = ToWorld(Sim.Soldiers[i].X, Sim.Soldiers[i].Y);
        }

        private void Update()
        {
            if (Sim == null) return;
            if (Input.GetKeyDown(KeyCode.F5)) SaveBattle();
            if (Input.GetKeyDown(KeyCode.F9)) LoadBattle();
            if (Paused || Sim.Finished) return;
            // Tope de medio segundo: tras un parón no intenta recuperar todo de golpe.
            pending = Mathf.Min(pending + Time.deltaTime * TimeScale, 0.5f);
            while (pending >= StepTime && !Sim.Finished)
            {
                pending -= StepTime;
                RememberPositions();
                input.SubmitIntent();
                Sim.Step();
                for (; seenEvents < Sim.Events.Count; seenEvents++)
                {
                    if (Happened != null) Happened(Sim.Events[seenEvents]);
                }
                if (Seat != null) Seat.Update(Sim);
            }
            Blend = pending / StepTime;
        }
    }
}
