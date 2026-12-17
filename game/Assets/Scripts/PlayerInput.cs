using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Convierte teclado y ratón en la misma intención que usa la IA. Las teclas se pueden reasignar.</summary>
    public sealed class PlayerInput : MonoBehaviour
    {
        private readonly Intent intent = new Intent();
        private GameSession session;
        private CameraRig rig;
        private bool crouched;
        private bool prone;
        // Un clic más corto que un paso de la simulación no debe perderse.
        private bool fireLatched;
        private bool reloadLatched;
        private bool throwLatched;
        // F03-023: la pulsación de subir o bajar del camión no debe perderse entre dos pasos de la simulación.
        private bool useLatched;
        private bool wasControlling;

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            session.BattleStarted += Forget;
        }

        /// <summary>Panel para elegir soldado abierto: el ratón queda libre y la batalla sigue.</summary>
        public bool Deploying { get; private set; }
        /// <summary>Postura que pide el jugador: 0 de pie, 1 agachado, 2 tumbado.</summary>
        public int Stance { get { return prone ? 2 : crouched ? 1 : 0; } }

        public void OpenDeployment(bool open)
        {
            Deploying = open;
            SetCursor(!open && Controlling());
        }

        private void Forget()
        {
            Deploying = false;
            crouched = false;
            prone = false;
            fireLatched = false;
            reloadLatched = false;
            throwLatched = false;
            useLatched = false;
            SetCursor(false);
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
            if (session.Sim == null || session.InMenu || session.Benchmarking) return;
            if (session.AwaitingDeploy)
            {
                SetCursor(false);
                return;
            }
            bool blocked = session.Paused || session.Sim.Finished;
            if (Input.GetKeyDown(KeyCode.Escape) && !session.Sim.Finished && !SettingsPanel.Capturing)
            {
                if (Deploying) OpenDeployment(false);
                else
                {
                    session.Paused = !session.Paused;
                    blocked = session.Paused;
                    if (!blocked && Controlling()) SetCursor(true);
                }
            }
            if (blocked)
            {
                SetCursor(false);
                return;
            }
            // Al tomar un soldado (desplegar o reaparecer) el ratón vuelve a la cámara.
            bool now = Controlling();
            if (now && !wasControlling && !Deploying) SetCursor(true);
            wasControlling = now;
            if (session.Seat != null && Keys.Down(Act.Deploy)) OpenDeployment(!Deploying);
            if (Deploying) return;
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            if (Input.GetMouseButtonDown(0))
            {
                // El clic que recupera el ratón no dispara.
                if (captured) fireLatched = true;
                else if (GUIUtility.hotControl == 0 && Controlling()) SetCursor(true);
            }
            if (Keys.Down(Act.Reload)) reloadLatched = true;
            if (Keys.Down(Act.Grenade)) throwLatched = true;
            if (Keys.Down(Act.Use)) useLatched = true;
            if (Keys.Down(Act.Crouch))
            {
                crouched = prone || !crouched;
                prone = false;
            }
            if (Keys.Down(Act.Prone))
            {
                prone = !prone;
                if (prone) crouched = false;
            }
            if (Controlling()) GiveOrders();
            if (Controlling() && Keys.Down(Act.NextSoldier)) session.Seat.Next(session.Sim);
            // Tras caer, saltarse la espera.
            if (!Controlling() && session.Seat != null && rig.Mode != ViewMode.Free && Input.GetKeyDown(KeyCode.Space)) session.Seat.Enter(session.Sim);
        }

        private void GiveOrders()
        {
            if (Keys.Down(Act.OrderSector))
            {
                int sector = LookedSector();
                Report(Simulation.OrderSector, sector, sector < 0 ? "" : "Escuadra, al sector " + session.Sim.World.Sectors[sector].Name);
            }
            if (Keys.Down(Act.OrderFollow)) Report(Simulation.OrderFollow, -1, "Escuadra, conmigo");
            if (Keys.Down(Act.OrderPlan)) Report(Simulation.OrderCancel, -1, "Escuadra, seguid el plan general");
        }

        private void Report(int order, int sector, string done)
        {
            string problem = session.Sim.OrderSquad(GameSession.PlayerId, session.Seat.SoldierId, order, sector);
            if (problem == "") session.OrdersGiven++;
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

        /// <summary>
        /// Distancia del lanzamiento según la inclinación de la cámara: 8 m mirando al frente; sube linealmente
        /// hasta 30 m a +35 grados hacia arriba (y más arriba se queda en 30); baja hasta 5 m a 20 grados hacia abajo.
        /// </summary>
        public static double GrenadeDistance(float pitch)
        {
            float up = -pitch;
            if (up >= 0f) return 8.0 + 22.0 * Mathf.Min(up, 35f) / 35f;
            return 8.0 - 3.0 * Mathf.Min(-up, 20f) / 20f;
        }

        public double GrenadeDistance()
        {
            return GrenadeDistance(rig.Pitch);
        }

        /// <summary>Se llama antes de cada paso de la simulación.</summary>
        public void SubmitIntent()
        {
            bool fire = fireLatched;
            bool reload = reloadLatched;
            fireLatched = false;
            reloadLatched = false;
            // El núcleo ignora recargar mientras el arma cicla (cadencia): la pulsación no se pierde, espera.
            if (reload && Controlling())
            {
                Soldier gun = session.Sim.Soldiers[session.Seat.SoldierId];
                reloadLatched = gun.Alive && gun.ReloadUntil == 0 && gun.Rounds < gun.MagazineSize() && session.Sim.Tick < gun.NextShotTick;
            }
            bool throwNow = throwLatched;
            throwLatched = false;
            bool useNow = useLatched;
            useLatched = false;
            if (!Controlling()) return;
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            Quaternion heading = Quaternion.Euler(0f, rig.Yaw, 0f);
            Vector3 look = heading * Vector3.forward;
            Vector3 move = heading * new Vector3(Keys.Strafe(), 0f, Keys.Walk());
            if (Deploying) move = Vector3.zero;
            intent.LookX = look.x;
            intent.LookY = -look.z;
            intent.MoveX = move.x;
            intent.MoveY = -move.z;
            intent.Aim = rig.Aiming && !Deploying;
            intent.Run = Keys.Held(Act.Run) && !intent.Aim;
            if (intent.Run && move.sqrMagnitude > 0.1f)
            {
                // Echar a correr levanta al soldado.
                crouched = false;
                prone = false;
            }
            intent.Crouch = crouched;
            intent.Prone = prone;
            intent.Reload = reload;
            // Solo la pulsación, y solo si el núcleo la admitirá (granadas, pausa, no recargando).
            intent.Throw = throwNow && !Deploying && session.Sim.CanThrow(session.Sim.Soldiers[session.Seat.SoldierId]);
            intent.ThrowDistance = GrenadeDistance();
            intent.Bandage = !Deploying && Keys.Held(Act.Bandage);
            // La misma tecla rehace una barricada rota si el soldado es de Apoyo y está a su lado (F03-021).
            intent.Rebuild = intent.Bandage;
            // F03-023: subir o bajar del camión es una pulsación; conducir, un acelerador y un giro continuos.
            // Giro: positivo = izquierda (convención del núcleo), así que A (izquierda) es +1 y D (derecha), -1.
            Soldier mine = session.Sim.Soldiers[session.Seat.SoldierId];
            bool riding = mine.Riding >= 0;
            intent.Use = useNow && !Deploying;
            intent.Drive = 0.0;
            intent.Turn = 0.0;
            if (riding)
            {
                // Montado no se dispara ni se tira nada (el núcleo ya lo impide); solo el conductor maneja.
                if (mine.Seat == 0 && !Deploying)
                {
                    intent.Drive = Keys.Walk();
                    intent.Turn = Keys.Held(Act.Left) ? (Keys.Held(Act.Right) ? 0.0 : 1.0) : (Keys.Held(Act.Right) ? -1.0 : 0.0);
                }
                intent.MoveX = 0.0;
                intent.MoveY = 0.0;
                intent.Throw = false;
                intent.Bandage = false;
                intent.Rebuild = false;
                intent.Reload = false;
                intent.Aim = false;
                intent.Run = false;
            }
            intent.Fire = !Deploying && !riding && (fire || (captured && Input.GetMouseButton(0)));
            session.Sim.Submit(GameSession.PlayerId, session.Seat.SoldierId, intent);
        }
    }
}
