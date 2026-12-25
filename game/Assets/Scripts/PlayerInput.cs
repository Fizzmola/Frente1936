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
        /// <summary>Soldado que se llevaba en el fotograma anterior; -1 si ninguno.</summary>
        private int lastBody = -1;
        private bool prone;
        // Un clic más corto que un paso de la simulación no debe perderse.
        private bool fireLatched;
        private bool reloadLatched;
        private bool throwLatched;
        // F03-023: la pulsación de subir o bajar del camión no debe perderse entre dos pasos de la simulación.
        private bool useLatched;
        private bool switchLatched;
        private bool jumpLatched;
        private bool placeLatched;
        // Mapas v2: agacharse a la carrera es tirarse al suelo deslizando.
        private bool slideLatched;
        /// <summary>N mantenida: elegir soldado de la escuadra con un número. Si se usa, soltarla ya no pasa al siguiente.</summary>
        public bool Choosing { get; private set; }
        private bool chosen;
        // Q: pulsar marca (orden al sector que se mira); mantener abre el mapa de órdenes.
        private float markSince = -1f;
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
        /// <summary>
        /// Postura que pide el jugador: 0 de pie, 1 agachado, 2 tumbado. P2-12: cuenta también Ctrl izq.
        /// mantenido, igual que SubmitIntent; antes el HUD decía «De pie» con el soldado agachado.
        /// </summary>
        public int Stance { get { return prone ? 2 : crouched || Keys.Held(Act.CrouchHold) ? 1 : 0; } }

        /// <summary>F03-031: mapa táctico abierto. Como el despliegue: ratón libre, el soldado se queda quieto y la batalla sigue.</summary>
        public bool MapOpen { get; private set; }
        /// <summary>Despliegue o mapa abiertos: el soldado no se mueve, ni dispara ni gira.</summary>
        public bool Busy { get { return Deploying || MapOpen || FireMapOpen; } }

        /// <summary>Mapa de tiro del mortero abierto. Solo con el mortero montado; al desmontarlo se cierra.</summary>
        public bool FireMapOpen { get; private set; }
        private bool mountLatched;
        private float fireMapSince;
        /// <summary>El clic que abre el mapa llega también a la interfaz: no debe disparar.</summary>
        public bool FireMapListening { get { return FireMapOpen && Time.unscaledTime - fireMapSince > 0.2f; } }
        // Proyectil pedido en el mapa: si el mortero está cargando, sale en cuanto pueda.
        private bool shellQueued;
        private double shellX, shellY;

        public void OpenFireMap(bool open)
        {
            FireMapOpen = open;
            if (open)
            {
                fireMapSince = Time.unscaledTime;
                Deploying = false;
                MapOpen = false;
            }
            SetCursor(!open && Controlling());
        }

        public void ToggleMount() { mountLatched = true; }

        public void FireMortarAt(double x, double y)
        {
            shellQueued = true;
            shellX = x;
            shellY = y;
        }

        public bool QueuedShell(out double x, out double y)
        {
            x = shellX;
            y = shellY;
            return shellQueued;
        }

        /// <summary>Tecla de montar y clic con un arma pesada en las manos: monta, abre el mapa o explica qué falta.</summary>
        private void Heavy(Soldier me, bool captured)
        {
            if (!Simulation.CarriesHeavy(me))
            {
                if (Keys.Down(Act.Mount)) session.Say("Solo se montan la ametralladora con trípode y el mortero (clase Armas pesadas)");
                return;
            }
            bool ready = session.Sim.GunReady(me);
            if (Keys.Down(Act.Mount))
            {
                string problem = Simulation.Planted(me) ? "" : session.Sim.DeployProblem(me);
                if (problem == "") mountLatched = true;
                else session.Say("Para montar el arma: " + problem);
            }
            else if (captured && Gadget == 0 && me.Slot == 0 && Input.GetMouseButtonDown(0))
            {
                if (ready && me.Primary.Mortar) OpenFireMap(true);
                else if (!Simulation.Planted(me)) session.Say("Así no se puede disparar: pulsa " + Keys.Name(Act.Mount) + " para montar el arma");
            }
        }

        /// <summary>Ranura de equipo elegida con 3 o 4 (0: el arma). Con una herramienta en la mano, el clic izquierdo la usa.</summary>
        public int Gadget { get; private set; }

        /// <summary>Solo para las capturas (-equipo N): pone ese útil en la mano.</summary>
        /// <summary>Revisión de combate (-combate): maneja en lugar de las teclas.</summary>
        internal static System.Action<Soldier, Intent> Prueba;
        public void ForzarEquipo(int slot) { Gadget = slot; }
        /// <summary>Modo de disparo de las armas automáticas: tiro a tiro (B lo alterna).</summary>
        public bool SemiAuto { get; private set; }
        private Frente.Core.Weapon modeWeapon;

        /// <summary>
        /// Herramienta de cada ranura según la clase, la misma regla para todas: 3 las vendas, 4 la herramienta de
        /// la clase y 5 la segunda (solo el Sanitario: la caja de curas).
        /// </summary>
        public static string GadgetName(Simulation sim, Soldier s, int slot)
        {
            if (slot == 1) return "Vendas";
            if (slot == 3) return s.Kind == Arsenal.Engineer ? "Mina antitanque" : s.IsMedic && sim.FieldKits ? "Caja de curas" : "";
            if (slot != 2) return "";
            if (s.IsMedic) return sim.FieldKits ? "Jeringuilla" : "";
            if (s.Kind == Barricade.BuilderKind) return "Caja de munición";
            if (s.Kind == Arsenal.Engineer) return "Pala y martillo";
            if (s.Kind == Arsenal.Officer || s.Kind == Arsenal.Sniper) return "Prismáticos";
            return "";
        }

        /// <summary>Cuántos usos le quedan a la herramienta de la ranura, o -1 si no se cuentan.</summary>
        public static int GadgetCount(Soldier s, int slot)
        {
            if (slot == 1) return s.Bandages;
            if (slot == 2 && s.IsMedic) return s.Syringes;
            if (slot == 2 && s.Kind == Arsenal.Engineer) return s.Supplies;
            if (slot == 3 && s.Kind == Arsenal.Engineer) return s.Mines;
            if (slot == 3 && s.IsMedic) return s.AidUntil == 0 ? 1 : 0;
            return -1;
        }

        /// <summary>Tecla de cada ranura de equipo.</summary>
        public static Act GadgetKey(int slot)
        {
            return slot == 1 ? Act.Gadget1 : slot == 2 ? Act.Gadget2 : Act.Gadget3;
        }

        /// <summary>Con los prismáticos en la mano, el botón izquierdo o el derecho miran por ellos.</summary>
        public bool BinocularsInHand(Soldier s)
        {
            return Gadget == 2 && (s.Kind == Arsenal.Officer || s.Kind == Arsenal.Sniper)
                && (Input.GetMouseButton(0) || Input.GetMouseButton(1));
        }

        public void OpenDeployment(bool open)
        {
            Deploying = open;
            if (open)
            {
                MapOpen = false;
                FireMapOpen = false;
            }
            SetCursor(!open && Controlling());
        }

        public void OpenMap(bool open)
        {
            MapOpen = open;
            if (open)
            {
                Deploying = false;
                FireMapOpen = false;
            }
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
            FireMapOpen = false;
            mountLatched = false;
            shellQueued = false;
            crouched = false;
            prone = false;
            fireLatched = false;
            reloadLatched = false;
            throwLatched = false;
            useLatched = false;
            switchLatched = false;
            jumpLatched = false;
            placeLatched = false;
            markSince = -1f;
            Gadget = 0;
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
                else if (FireMapOpen) OpenFireMap(false);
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
            // Otro soldado, otra postura: antes se heredaba la del anterior y se reaparecía cuerpo a tierra.
            int body = now ? session.Seat.SoldierId : -1;
            if (body != lastBody)
            {
                lastBody = body;
                Soldier taken = body >= 0 ? session.Sim.Soldiers[body] : null;
                prone = taken != null && taken.Prone;
                crouched = taken != null && taken.Crouched && !taken.Prone;
                // Y otras manos: la herramienta del cuerpo anterior no se queda puesta.
                Gadget = 0;
                firePending = -1;
            }
            else if (body >= 0 && !session.Sim.Soldiers[body].Alive)
            {
                prone = false;
                crouched = false;
                Gadget = 0;
            }
            if (body >= 0 && Gadget != 0 && GadgetName(session.Sim, session.Sim.Soldiers[body], Gadget) == "") Gadget = 0;
            if (session.Seat != null && Keys.Down(Act.Deploy)) OpenDeployment(!Deploying);
            // El mapa táctico también sirve al observar la batalla; mientras está abierto, las teclas de orden siguen valiendo.
            if (Keys.Down(Act.TacticalMap)) OpenMap(!MapOpen);
            if (MapOpen && Controlling()) GiveOrders();
            Mark();
            if (FireMapOpen)
            {
                // Desmontar, caer o cambiar de soldado cierra el mapa de tiro.
                Soldier gunner = Controlling() ? session.Sim.Soldiers[session.Seat.SoldierId] : null;
                if (gunner == null || !gunner.Alive || !Simulation.CarriesHeavy(gunner) || !session.Sim.GunReady(gunner)) OpenFireMap(false);
                else if (Keys.Down(Act.Mount)) mountLatched = true;
            }
            if (Busy) { Choosing = false; return; }
            if (session.Sim.Modern && session.Seat != null) Choose();
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            Soldier me = Controlling() ? session.Sim.Soldiers[session.Seat.SoldierId] : null;
            bool riding = me != null && me.Riding >= 0;
            if (Input.GetMouseButtonDown(0))
            {
                // El clic que recupera el ratón no dispara. Con una herramienta en la mano, el clic la usa.
                if (!captured)
                {
                    if (GUIUtility.hotControl == 0 && Controlling()) SetCursor(true);
                }
                else if (Gadget == 0) fireLatched = true;
                else placeLatched = true;
            }
            if (Keys.Down(Act.Reload)) reloadLatched = true;
            if (Keys.Down(Act.Grenade)) throwLatched = true;
            if (Keys.Down(Act.Use)) useLatched = true;
            if (me != null && !Choosing) Slots(me, captured);
            if (me != null && !riding) Heavy(me, captured);
            if (me != null && Simulation.Planted(me))
            {
                // Montada, el arma manda la postura: de rodillas detrás de ella.
                prone = false;
                crouched = false;
            }
            if (!riding)
            {
                // C alterna; Ctrl izq. agacha mientras se mantiene (se suma en SubmitIntent).
                if (session.Sim.Modern && me != null && me.Running && !prone && (Keys.Down(Act.Crouch) || Keys.Down(Act.CrouchHold)))
                {
                    slideLatched = true;
                    crouched = Keys.Down(Act.Crouch);
                }
                else if (Keys.Down(Act.Crouch))
                {
                    crouched = prone || !crouched;
                    prone = false;
                }
                if (Keys.Down(Act.Prone))
                {
                    prone = !prone;
                    if (prone) crouched = false;
                }
                if (me != null && Keys.Down(Act.Jump))
                {
                    // Como en Battlefield: Espacio levanta al soldado agachado o tumbado; de pie, salta o franquea.
                    if (prone || crouched)
                    {
                        prone = false;
                        crouched = false;
                    }
                    else jumpLatched = true;
                }
            }
            else if (Keys.Down(Act.VehicleCamera)) rig.ToggleView();
            // Cada arma empieza en su modo: un tiro a tiro elegido con otra arma no frena la ametralladora.
            if (me != null && me.Weapon != modeWeapon)
            {
                modeWeapon = me.Weapon;
                SemiAuto = false;
            }
            if (Keys.Down(Act.FireMode) && me != null)
            {
                if (me.Weapon.Automatic())
                {
                    SemiAuto = !SemiAuto;
                    session.Say(SemiAuto ? "Modo de disparo: tiro a tiro" : "Modo de disparo: automático");
                }
                else session.Say("Esta arma solo dispara tiro a tiro");
            }
            if (Controlling()) GiveOrders();
            if (Controlling() && Keys.Down(Act.Rally)) BuildRally();
            if (Controlling() && !session.Sim.Modern && Keys.Down(Act.NextSoldier)) session.Seat.Next(session.Sim);
        }

        /// <summary>Pulsar N pasa al siguiente; mantenerla y pulsar un número, al de ese puesto en la escuadra. Vale recién caído.</summary>
        private void Choose()
        {
            bool canChoose = Controlling() || session.Seat.HandOverTick >= 0;
            if (Keys.Down(Act.NextSoldier)) { Choosing = canChoose; chosen = false; }
            if (!Choosing) return;
            for (int i = 0; i < 9; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha1 + i)) continue;
                chosen = true;
                if (!session.Seat.TakeMember(session.Sim, i)) session.Say("Ese puesto no está libre");
            }
            if (Keys.Held(Act.NextSoldier)) return;
            Choosing = false;
            if (chosen) return;
            int mate = session.Seat.SoldierId < 0 ? session.Seat.Mate(session.Sim) : -1;
            if (mate >= 0) session.Seat.Take(session.Sim, mate);
            else if (Controlling()) session.Seat.Next(session.Sim);
        }

        private void BuildRally()
        {
            string problem = session.Sim.OrderRally(GameSession.PlayerId, session.Seat.SoldierId);
            session.Say(problem == "" ? "Escuadra, montad aquí el punto de reunión" : "No puede ser: " + problem);
        }

        /// <summary>
        /// Ranuras de Battlefield: 1 el arma principal, 2 la pistola, 3 y 4 el equipo de la clase. La rueda y la
        /// tecla de alternar siguen cambiando de arma.
        /// </summary>
        private void Slots(Soldier me, bool captured)
        {
            if (Keys.Down(Act.Primary))
            {
                if (me.Slot != 0) switchLatched = true;
                Gadget = 0;
            }
            if (Keys.Down(Act.Sidearm))
            {
                if (!me.HasSidearm) session.Say("Tu clase no lleva pistola");
                else if (me.Slot != 1) switchLatched = true;
                Gadget = 0;
            }
            for (int slot = 1; slot <= 3; slot++)
            {
                if (!Keys.Down(GadgetKey(slot))) continue;
                string name = GadgetName(session.Sim, me, slot);
                if (name == "")
                {
                    session.Say("Tu clase no lleva nada en la ranura " + (slot + 2));
                    continue;
                }
                Gadget = Gadget == slot ? 0 : slot;
                if (Gadget != 0) session.Say(name + " en la mano · clic para usar");
            }
            if (Keys.Down(Act.SwitchWeapon) || (captured && Input.mouseScrollDelta.y != 0f))
            {
                switchLatched = true;
                Gadget = 0;
            }
        }

        /// <summary>
        /// Q o botón central. Pulsar: cualquier soldado marca al enemigo que tiene delante (lo sabe su escuadra cercana);
        /// sin enemigo delante, el jefe ordena ir al sector que mira. Mantener: el jefe abre el mapa de órdenes.
        /// </summary>
        private void Mark()
        {
            bool down = Keys.Down(Act.Mark) || Input.GetMouseButtonDown(2);
            bool held = Keys.Held(Act.Mark) || Input.GetMouseButton(2);
            if (!Controlling())
            {
                markSince = -1f;
                return;
            }
            if (down && !Busy) markSince = Time.unscaledTime;
            if (markSince < 0f) return;
            Soldier me = session.Sim.Soldiers[session.Seat.SoldierId];
            bool leader = me.Role == Role.Leader || session.Sim.Modern;
            if (held && Time.unscaledTime - markSince > 0.35f)
            {
                markSince = -1f;
                if (leader) OpenMap(true);
                else session.Say("Solo el jefe de escuadra (★) da órdenes; tú puedes marcar enemigos");
            }
            else if (!held)
            {
                markSince = -1f;
                if (session.Sim.Spot(GameSession.PlayerId, me.Id) >= 0)
                {
                    session.Say("¡Enemigo marcado! Lo sabe tu escuadra cercana");
                    return;
                }
                int sector = leader ? LookedSector() : -1;
                if (sector >= 0) Order(Simulation.OrderSector, sector);
                else session.Say(leader ? "No miras a ningún enemigo ni a un sector en disputa" : "No ves a ningún enemigo delante");
            }
        }

        private void GiveOrders()
        {
            // Con el mapa abierto no hay mirada: el sector se elige con el ratón.
            if (Keys.Down(Act.OrderSector) && !MapOpen) Order(Simulation.OrderSector, LookedSector());
            if (Keys.Down(Act.OrderFollow)) Order(Simulation.OrderFollow, -1);
            if (Keys.Down(Act.OrderHold)) Order(Simulation.OrderHold, -1);
            if (Keys.Down(Act.OrderPlan)) Order(Simulation.OrderCancel, -1);
        }

        private void Order(int order, int sector)
        {
            string done = order == Simulation.OrderFollow ? "Escuadra, conmigo"
                : order == Simulation.OrderHold ? "Escuadra, cubríos aquí"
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

        /// <summary>Paso en que se pulsó un tiro que aún espera a que el arma esté lista; -1 si no hay ninguno.</summary>
        private int firePending = -1;
        /// <summary>Un clic dado hasta 0,15 s antes de poder disparar no se pierde.</summary>
        private const int FireBufferTicks = 3;

        private bool HoldShot(bool clicked)
        {
            Soldier gun = session.Sim.Soldiers[session.Seat.SoldierId];
            int tick = session.Sim.Tick;
            if (clicked) firePending = tick;
            if (firePending < 0) return false;
            bool raising = tick - gun.RanTick <= Simulation.RaiseTicks;
            int patience = FireBufferTicks + (raising ? Simulation.RaiseTicks : 0);
            bool waits = gun.Alive && gun.ReloadUntil == 0 && gun.Rounds > 0 && !gun.Weapon.Automatic()
                && gun.LastShotTick < firePending && tick - firePending <= patience
                && (raising || (gun.NextShotTick > tick && gun.NextShotTick - firePending <= FireBufferTicks));
            if (!waits) firePending = -1;
            return clicked || waits;
        }

        /// <summary>Se llama antes de cada paso de la simulación.</summary>
        /// <summary>Metros hasta lo que hay bajo la cruz al llevar un tanque o un avión: la usa la interfaz para pintar la mira del arma.</summary>
        public float VehicleReach { get; private set; }

        /// <summary>
        /// Las armas de a bordo van a lo que se ve en el centro de la pantalla, no a donde mira la cámara: el cañón cuenta además
        /// la caída del proyectil. El avión vuela hacia donde se mira.
        /// </summary>
        private void AimVehicle(Soldier mine, Vehicle v, bool live, Vector3 look)
        {
            World world = session.Sim.World;
            intent.HasAimSlope = true;
            intent.Fire = live && Input.GetMouseButton(0);
            intent.Aim = live && Input.GetMouseButton(1);
            double slope = -System.Math.Tan(rig.Pitch * System.Math.PI / 180.0);
            intent.LookX = look.x;
            intent.LookY = -look.z;
            intent.AimSlope = slope;
            VehicleReach = 300f;
            if (v.Model.Flies) return;
            if (v.Model.Fixed && mine.Seat != 0) return;
            Vector3 eye = rig.CameraPosition;
            double x = eye.x, y = world.Height - eye.z, reach = session.Sim.SightReach(v.Side, x, y, eye.y, look.x, -look.z, slope, v.Model.Fixed ? 1000.0 : 500.0);
            bool hull = mine.Seat == 1;
            double fromX = hull ? v.X + v.ForwardX * 1.6 : v.X, fromY = hull ? v.Y + v.ForwardY * 1.6 : v.Y, up = world.Ground(v.X, v.Y) + (hull ? 1.2 : Simulation.MouthHeight(v.Model));
            double dx = x + look.x * reach - fromX, dy = y - look.z * reach - fromY, flat = System.Math.Sqrt(dx * dx + dy * dy);
            // Con algo pegado a la cámara no hay a dónde apuntar: se sigue la mirada.
            if (flat < 4.0 || dx * look.x - dy * look.z < 0.0) return;
            VehicleReach = (float)flat;
            intent.LookX = dx / flat;
            intent.LookY = dy / flat;
            double rise = eye.y + slope * reach - up;
            intent.AimSlope = hull || intent.Aim && !intent.Fire ? rise / flat : Simulation.Ballistic(flat, rise, v.Model.ShellSpeed, 9.81);
        }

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
            bool jumpNow = jumpLatched;
            jumpLatched = false;
            bool placeNow = placeLatched;
            placeLatched = false;
            bool slideNow = slideLatched;
            slideLatched = false;
            bool mountNow = mountLatched;
            mountLatched = false;
            if (!Controlling())
            {
                shellQueued = false;
                return;
            }
            fire = HoldShot(fire);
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
            // P1-04: la inclinación de la cámara llega al núcleo como pendiente (Pitch positivo mira abajo).
            // En el camión no se envía: el puesto sigue disparando como antes.
            intent.HasAimSlope = !riding;
            intent.AimSlope = -System.Math.Tan(rig.Pitch * System.Math.PI / 180.0);
            // En tercera persona la cámara va al hombro: el cañón apunta a lo que hay bajo la cruz.
            if (rig.Mode == ViewMode.ThirdPerson && !riding)
            {
                Vector3 eye = rig.CameraPosition;
                double cameraX = eye.x, cameraY = session.Sim.World.Height - eye.z;
                double aimX, aimY, reach;
                if (session.Sim.ConvergeAim(mine, cameraX, cameraY, look.x, -look.z, out aimX, out aimY, out reach))
                {
                    intent.LookX = aimX;
                    intent.LookY = aimY;
                    // También en altura: de los ojos del soldado al punto que hay bajo la cruz.
                    double px = cameraX + look.x * reach - mine.X;
                    double py = cameraY - look.z * reach - mine.Y;
                    double ground = System.Math.Sqrt(px * px + py * py);
                    double pointHeight = eye.y + intent.AimSlope * reach;
                    double eyeHeight = session.Sim.Eyes(mine);
                    intent.AimSlope = (pointHeight - eyeHeight) / ground;
                }
            }
            intent.MoveX = move.x;
            intent.MoveY = -move.z;
            intent.Aim = rig.Aiming && !Busy;
            intent.Run = Keys.Held(Act.Run) && !intent.Aim && !rig.BinocularsActive;
            // Sin aliento, o de lado y de espaldas, la tecla de correr no hace nada: tampoco levanta.
            if (session.Sim.Sliding(mine)) { }
            else if (intent.Run && !slideNow && !mine.Winded && move.sqrMagnitude > 0.1f && Simulation.RunsForward(mine, intent.MoveX, intent.MoveY))
            {
                // Echar a correr levanta al soldado.
                crouched = false;
                prone = false;
            }
            intent.Crouch = crouched || (!riding && !prone && Keys.Held(Act.CrouchHold));
            intent.Slide = slideNow && !Busy && !riding;
            intent.Drag = session.Sim.Modern && !Busy && !riding && Keys.Held(Act.Drag);
            intent.Jump = jumpNow && !Busy && !riding;
            intent.Prone = prone;
            intent.Reload = reload;
            // Solo la pulsación, y solo si el núcleo la admitirá (granadas, pausa, no recargando).
            // G lanza granada; la caja de curas del Sanitario se deja con la ranura 4 y un clic (o con G, como antes).
            bool place = throwNow || (placeNow && Gadget == 3 && mine.IsMedic);
            intent.Throw = place && !Busy && (session.Sim.CanThrow(mine) || session.Sim.CanPlaceAid(mine));
            intent.ThrowDistance = GrenadeDistance();
            // Herramientas: se mantienen con el clic izquierdo. La ranura 3 cura; la 4 construye o rehace.
            bool using_ = captured && !Busy && Input.GetMouseButton(0);
            bool legacy = !Busy && Keys.Held(Act.Bandage);
            intent.Bandage = legacy || (using_ && Gadget == 1);
            // El Sanitario reanima con la jeringuilla (ranura 4) junto al caído, sin moverse.
            intent.Revive = using_ && Gadget == 2 && mine.IsMedic;
            if (session.Sim.Modern && !riding && !Busy && session.Sim.RevivalPatient(mine) != null)
            {
                // Mapas v2: junto a un compañero caído, la tecla de usar mantenida lo levanta, sea cual sea la clase.
                intent.Revive |= Keys.Held(Act.Use);
                useNow = false;
            }
            // F03-021: la tecla antigua de vendar también rehace; con las ranuras, la herramienta es la 4.
            intent.Rebuild = legacy || (using_ && Gadget == 2 && !mine.IsMedic);
            // Revisión 5: el Apoyo deja su caja de munición con la ranura 4 y un clic.
            intent.Supply = placeNow && !Busy && (Gadget == 2 && mine.Kind == Barricade.BuilderKind && session.Sim.CanPlaceAmmo(mine)
                || Gadget == 3 && session.Sim.CanMine(mine));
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
                intent.Revive = false;
                intent.Rebuild = false;
                intent.Reload = false;
                intent.Aim = false;
                intent.Run = false;
            }
            intent.Fire = !Busy && !riding && !rig.BinocularsActive && Gadget == 0
                && (fire || (captured && mine.Weapon.Automatic() && !SemiAuto && Input.GetMouseButton(0)));
            if (riding && session.Sim.World.Vehicles[mine.Riding].Model.Armed) AimVehicle(mine, session.Sim.World.Vehicles[mine.Riding], captured && !Busy, look);
            intent.Deploy = mountNow && !riding;
            intent.HasTarget = false;
            if (Simulation.CarriesHeavy(mine) && mine.Slot == 0)
            {
                if (mine.Primary.Mortar) intent.Fire = false;
                if (mountNow || !session.Sim.GunReady(mine)) shellQueued = false;
                else if (shellQueued && mine.Rounds > 0 && mine.ReloadUntil == 0 && session.Sim.Tick >= mine.NextShotTick)
                {
                    shellQueued = false;
                    intent.HasTarget = true;
                    intent.TargetX = shellX;
                    intent.TargetY = shellY;
                    intent.Fire = true;
                }
            }
            else shellQueued = false;
            if (Prueba != null)
            {
                intent.Drive = intent.Turn = intent.MoveX = intent.MoveY = 0.0;
                intent.Use = intent.Fire = intent.Throw = intent.Supply = intent.Reload = intent.SwitchWeapon = intent.Aim = false;
                Prueba(mine, intent);
            }
            session.Sim.Submit(GameSession.PlayerId, session.Seat.SoldierId, intent);
        }
    }
}
