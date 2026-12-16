using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Convierte teclado y ratón en la misma intención que usa la IA.</summary>
    public sealed class PlayerInput : MonoBehaviour
    {
        private readonly Intent intent = new Intent();
        private GameSession session;
        private CameraRig rig;
        private bool crouched;
        // Un clic más corto que un paso de la simulación no debe perderse.
        private bool fireLatched;
        private bool reloadLatched;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            session.BattleStarted += Forget;
        }

        /// <summary>Panel para elegir soldado abierto: el ratón queda libre y la batalla sigue.</summary>
        public bool Deploying { get; private set; }

        public void OpenDeployment(bool open)
        {
            Deploying = open;
            SetCursor(!open && Controlling());
        }

        private void Forget()
        {
            Deploying = false;
            crouched = false;
            fireLatched = false;
            reloadLatched = false;
            SetCursor(session.Seat != null);
        }

        public void Resume()
        {
            session.Paused = false;
            if (Controlling()) SetCursor(true);
        }

        public bool Controlling()
        {
            return session.Seat != null && session.Seat.SoldierId >= 0;
        }

        private void Update()
        {
            if (session.Sim == null) return;
            bool blocked = session.Paused || session.Sim.Finished;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                session.Paused = !session.Paused;
                blocked = session.Paused || session.Sim.Finished;
                if (!blocked && Controlling()) SetCursor(true);
            }
            if (blocked)
            {
                SetCursor(false);
                return;
            }
            if (session.Seat != null && Input.GetKeyDown(KeyCode.M)) OpenDeployment(!Deploying);
            if (Deploying) return;
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (Input.GetMouseButtonDown(0))
            {
                // El clic que recupera el ratón no dispara.
                if (captured) fireLatched = true;
                else if (GUIUtility.hotControl == 0) SetCursor(true);
            }
            if (Input.GetKeyDown(KeyCode.R)) reloadLatched = true;
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl)) crouched = !crouched;
            if (Controlling()) GiveOrders();
            if (Controlling() && Input.GetKeyDown(KeyCode.Tab)) session.Seat.Next(session.Sim);
            // Tras caer, saltarse la espera.
            if (!Controlling() && session.Seat != null && rig.Mode != ViewMode.Free && Input.GetKeyDown(KeyCode.Space)) session.Seat.Enter(session.Sim);
        }

        private void GiveOrders()
        {
            if (Input.GetKeyDown(KeyCode.T))
            {
                int sector = LookedSector();
                Report(Simulation.OrderSector, sector, sector < 0 ? "" : "Escuadra, al sector " + session.Sim.World.Sectors[sector].Name);
            }
            if (Input.GetKeyDown(KeyCode.Y)) Report(Simulation.OrderFollow, -1, "Escuadra, conmigo");
            if (Input.GetKeyDown(KeyCode.H)) Report(Simulation.OrderCancel, -1, "Escuadra, seguid el plan general");
        }

        private void Report(int order, int sector, string done)
        {
            string problem = session.Sim.OrderSquad(GameSession.PlayerId, session.Seat.SoldierId, order, sector);
            session.Say(problem == "" ? done : "No puede ser: " + problem);
        }

        /// <summary>Sector en disputa más cercano a donde se mira, en un cono de 25 grados.</summary>
        private int LookedSector()
        {
            Vector3 from = session.PositionOf(session.Seat.SoldierId);
            float best = 25f;
            int found = -1;
            for (int i = 0; i < session.Sim.World.Sectors.Length; i++)
            {
                Sector s = session.Sim.World.Sectors[i];
                if (!s.Active) continue;
                Vector3 d = session.ToWorld(s.X, s.Y) - from;
                float angle = Mathf.Abs(Mathf.DeltaAngle(rig.Yaw, Mathf.Atan2(d.x, d.z) * 180f / Mathf.PI));
                if (angle >= best) continue;
                best = angle;
                found = i;
            }
            return found;
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>Se llama antes de cada paso de la simulación.</summary>
        public void SubmitIntent()
        {
            bool fire = fireLatched;
            bool reload = reloadLatched;
            fireLatched = false;
            reloadLatched = false;
            if (!Controlling()) return;
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            Quaternion heading = Quaternion.Euler(0f, rig.Yaw, 0f);
            Vector3 look = heading * Vector3.forward;
            Vector3 move = heading * new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            intent.LookX = look.x;
            intent.LookY = -look.z;
            intent.MoveX = move.x;
            intent.MoveY = -move.z;
            intent.Aim = rig.Aiming && !Deploying;
            intent.Run = Input.GetKey(KeyCode.LeftShift) && !intent.Aim;
            if (intent.Run && move.sqrMagnitude > 0.1f) crouched = false;
            intent.Crouch = crouched;
            intent.Reload = reload;
            intent.Fire = fire || (captured && Input.GetMouseButton(0));
            session.Sim.Submit(GameSession.PlayerId, session.Seat.SoldierId, intent);
        }
    }
}
