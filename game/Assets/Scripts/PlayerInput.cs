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
        private bool switchLatched;
        private bool wasControlling;
        private Vector2 travel;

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

        /// <summary>F03-031: mapa táctico abierto. Como el despliegue: ratón libre, el soldado se queda quieto y la batalla sigue.</summary>
        public bool MapOpen { get; private set; }
        /// <summary>Despliegue o mapa abiertos: el soldado no se mueve, ni dispara ni gira.</summary>
        public bool Busy { get { return Deploying || MapOpen; } }

        public void OpenDeployment(bool open)
        {
            Deploying = open;
            if (open) MapOpen = false;
            SetCursor(!open && Controlling());
        }

        public void OpenMap(bool open)
        {
            MapOpen = open;
            if (open) Deploying = false;
            SetCursor(!open && Controlling());
        }

        /// <summary>
        /// Orden dada desde el mapa táctico. Mismo contrato que la tecla de orden: OrderSquad decide si se acepta.
        /// </summary>
        public void OrderFromMap(int order, int sector)
        {
            if (!Controlling()) return;
            Order(order, sector);
        }

        private void Forget()
        {
            Deploying = false;
            MapOpen = false;
            crouched = false;
            prone = false;
            fireLatched = false;
            reloadLatched = false;
            throwLatched = false;
            useLatched = false;
            switchLatched = false;
            travel = Vector2.zero;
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
                else if (MapOpen) OpenMap(false);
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
            if (now && !wasControlling && !Busy) SetCursor(true);
            wasControlling = now;
            if (session.Seat != null && Keys.Down(Act.Deploy)) OpenDeployment(!Deploying);
            // El mapa táctico también sirve al observar la batalla; mientras está abierto, las teclas de orden siguen valiendo.
            if (Keys.Down(Act.TacticalMap)) OpenMap(!MapOpen);
            if (MapOpen && Controlling()) GiveOrders();
            if (Busy) return;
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
            // F03-033: la tecla o la rueda del ratón (con el ratón capturado) cambian a la otra arma.
            if (Keys.Down(Act.SwitchWeapon) || (captured && Input.mouseScrollDelta.y != 0f)) switchLatched = true;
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
            // Con el mapa abierto no hay mirada: el sector se elige con el ratón.
            if (Keys.Down(Act.OrderSector) && !MapOpen) Order(Simulation.OrderSector, LookedSector());
            if (Keys.Down(Act.OrderFollow)) Order(Simulation.OrderFollow, -1);
            if (Keys.Down(Act.OrderPlan)) Order(Simulation.OrderCancel, -1);
        }

        private void Order(int order, int sector)
        {
            string done = order == Simulation.OrderFollow ? "Escuadra, conmigo"
                : order == Simulation.OrderCancel ? "Escuadra, seguid el plan general"
                : sector < 0 ? "" : "Escuadra, al sector " + session.Sim.World.Sectors[sector].Name;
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
            bool switchNow = switchLatched;
            switchLatched = false;
            if (!Controlling()) return;
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            Quaternion heading = Quaternion.Euler(0f, rig.Yaw, 0f);
            Vector3 look = heading * Vector3.forward;
            Soldier mine = session.Sim.Soldiers[session.Seat.SoldierId];
            bool riding = mine.Riding >= 0;
            float strafe = Busy || riding ? 0f : Keys.Strafe();
            float walk = Busy || riding ? 0f : Keys.Walk();
            // Se llega a la velocidad deseada en unos pasos de simulación. Soltar frena antes
            // que acelerar, para poder parar con precisión al llegar a una puerta.
            travel.x = Mathf.MoveTowards(travel.x, strafe, strafe == 0f ? 0.65f : 0.4f);
            travel.y = Mathf.MoveTowards(travel.y, walk, walk == 0f ? 0.65f : 0.4f);
            if (Busy || riding) travel = Vector2.zero;
            Vector3 move = heading * new Vector3(travel.x, 0f, travel.y);
            intent.LookX = look.x;
            intent.LookY = -look.z;
            // En tercera persona la cámara va al hombro: el cañón apunta a lo que hay bajo la cruz.
            if (rig.Mode == ViewMode.ThirdPerson && !riding)
            {
                Vector3 eye = rig.CameraPosition;
                double aimX, aimY;
                if (session.Sim.ConvergeAim(mine, eye.x, session.Sim.World.Height - eye.z, look.x, -look.z, out aimX, out aimY))
                {
                    intent.LookX = aimX;
                    intent.LookY = aimY;
                }
            }
            intent.MoveX = move.x;
            intent.MoveY = -move.z;
            intent.Aim = rig.Aiming && !Busy;
            intent.Run = Keys.Held(Act.Run) && !intent.Aim && !rig.BinocularsActive;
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
            intent.Throw = throwNow && !Busy && (session.Sim.CanThrow(mine) || session.Sim.CanPlaceAid(mine));
            intent.ThrowDistance = GrenadeDistance();
            intent.Bandage = !Busy && Keys.Held(Act.Bandage);
            // La misma tecla rehace una barricada rota si el soldado es de Apoyo y está a su lado (F03-021).
            intent.Rebuild = intent.Bandage;
            // F03-023: subir o bajar del camión es una pulsación; conducir, un acelerador y un giro continuos.
            // Con y invertida al pasar a Unity, un giro positivo del núcleo lleva el morro hacia la derecha.
            intent.Use = useNow && !Busy;
            intent.SwitchWeapon = switchNow && !Busy && session.Sim.CanSwitch(session.Sim.Soldiers[session.Seat.SoldierId]);
            intent.Drive = 0.0;
            intent.Turn = 0.0;
            if (riding)
            {
                // Montado no se dispara ni se tira nada (el núcleo ya lo impide); solo el conductor maneja.
                if (mine.Seat == 0 && !Busy)
                {
                    intent.Drive = Keys.Walk();
                    intent.Turn = Keys.Strafe();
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
            intent.Fire = !Busy && !riding && !rig.BinocularsActive
                && (fire || (captured && mine.Weapon.Automatic() && Input.GetMouseButton(0)));
            session.Sim.Submit(GameSession.PlayerId, session.Seat.SoldierId, intent);
        }
    }
}
