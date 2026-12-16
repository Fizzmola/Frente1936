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
        public MatchConfig Config { get; private set; }
        public bool Paused;
        public float TimeScale = 1f;
        /// <summary>Fracción entre el paso anterior y el actual.</summary>
        public float Blend { get; private set; }
        public Vector3[] Previous { get; private set; }

        private float pending;
        private BattlefieldView view;
        private CameraRig rig;
        private PlayerInput input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            GameObject root = new GameObject("Frente 1936");
            GameSession session = root.AddComponent<GameSession>();
            session.view = root.AddComponent<BattlefieldView>();
            session.rig = root.AddComponent<CameraRig>();
            session.input = root.AddComponent<PlayerInput>();
            Hud hud = root.AddComponent<Hud>();
            session.rig.Setup(session);
            session.input.Setup(session, session.rig);
            hud.Setup(session, session.rig);
        }

        /// <summary>Empieza una batalla. side: 0, 1 o -1 para observar.</summary>
        public void StartBattle(MatchConfig config, int side)
        {
            Config = config;
            Sim = new Simulation(TestField.Create(), config, config.Conquest());
            Previous = new Vector3[Sim.Soldiers.Length];
            RememberPositions();
            pending = 0f;
            Paused = false;
            view.Build(this);
            Seat = side < 0 ? null : new PlayerSeat(PlayerId, side);
            if (Seat != null) Seat.Enter(Sim);
            rig.BeginBattle(side);
        }

        public void EndBattle()
        {
            view.Clear();
            Sim = null;
            Seat = null;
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
            if (Sim == null || Paused || Sim.Finished) return;
            // Tope de medio segundo: tras un parón no intenta recuperar todo de golpe.
            pending = Mathf.Min(pending + Time.deltaTime * TimeScale, 0.5f);
            while (pending >= StepTime && !Sim.Finished)
            {
                pending -= StepTime;
                RememberPositions();
                input.SubmitIntent();
                Sim.Step();
                if (Seat != null) Seat.Update(Sim);
                view.ShowEvents();
            }
            Blend = pending / StepTime;
        }
    }
}
