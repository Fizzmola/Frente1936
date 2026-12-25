using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    public enum ViewMode { Free, FirstPerson, ThirdPerson }

    /// <summary>Cámara libre, primera y tercera persona sobre el mismo estado, y plano general del menú.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public ViewMode Mode { get; internal set; }
        /// <summary>Soldado observado cuando no se controla a ninguno; -1 si la cámara es libre.</summary>
        public int Watched { get; internal set; }
        public float Yaw { get; internal set; }
        public float Pitch { get; internal set; }

        private GameSession session;
        private BattlefieldView view;
        private Camera cam;
        /// <summary>El jugador está apuntando.</summary>
        public bool Aiming { get; private set; }
        public bool ScopeActive { get; private set; }
        /// <summary>Posición de la cámara en el último fotograma, para que la mira converja.</summary>
        public Vector3 CameraPosition { get { return cam != null ? cam.transform.position : Vector3.zero; } }
        public bool BinocularsActive { get; private set; }
        public Transform CameraTransform { get { return cam.transform; } }

        private ViewMode playMode = ViewMode.FirstPerson;
        private float recoil;
        /// <summary>F03-036: parte de la subida que el arma devuelve sola tras la ráfaga o el disparo.</summary>
        private float recoilReturn;
        private float lastShotTime;
        /// <summary>F03-040: golpe breve del campo de visión en cada disparo propio, distinto por arma.</summary>
        private float fovPunch;
        /// <summary>Campo de visión sin el golpe del disparo; la sensibilidad del ratón va en proporción a él.</summary>
        private float baseFov;
        /// <summary>Sacudida de la cámara por una explosión cercana: 0 a 1, decae sola.</summary>
        private float shake;
        private const float ShakeRange = 45f;
        /// <summary>Cámara automática: busca a quien está combatiendo.</summary>
        public bool Director { get; private set; }
        private float nextCut;
        private int lastAction = -1;
        private int controlled = -1;
        private float eyeHeight = 1.62f;
        private int hidden = -1;
        private float bob;
        private float swaySmooth;
        private float shownDistance = -1f;
        private float orbit;
        private bool aimLatched;
        private float cinematicHeight = -1000f;
        /// <summary>Tercera persona: distancia a la cabeza que la cámara tiene ahora, y cuánto se ciñe en interiores.</summary>
        private float reach = 3f;
        private float tight;
        private bool tooClose;
        // F03-023: cámara de conducción.
        private int rider = -1;
        private float chaseYaw;
        private float lastTruckYaw;

        public void Setup(GameSession owner)
        {
            session = owner;
            view = GetComponent<BattlefieldView>();
            session.Happened += OnEvent;
            cam = Camera.main;
            if (cam == null)
            {
                GameObject holder = new GameObject("Cámara");
                holder.tag = "MainCamera";
                cam = holder.AddComponent<Camera>();
                holder.AddComponent<AudioListener>();
            }
            Acabado.Poner(cam);
            Reescalado.Poner(cam);
            cam.fieldOfView = Prefs.Fov;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = Prefs.DrawDistance + 150f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.66f, 0.72f, 0.8f);
            Watched = -1;
            Overview();
        }

        public void BeginBattle(int side)
        {
            Watched = -1;
            hidden = -1;
            Mode = side < 0 ? ViewMode.Free : playMode;
            Yaw = side == 1 ? -90f : 90f;
            Pitch = 0f;
            recoil = 0f;
            recoilReturn = 0f;
            shake = 0f;
            Aiming = false;
            ScopeActive = false;
            BinocularsActive = false;
            lastAction = -1;
            controlled = -1;
            rider = -1;
            cinematicHeight = -1000f;
            tooClose = false;
            aimLatched = false;
            Director = session.InMenu;
            cam.clearFlags = view.HasSky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            if (side < 0 || session.AwaitingDeploy) Overview();
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Type == GameEvent.Hit) lastAction = e.B;
            if (e.Type == GameEvent.Explosion && session.Sim != null && !session.InMenu)
            {
                // Proporcional a la cercanía y al cuadrado, para que sea suave: a 45 m no se nota.
                float distance = Vector3.Distance(cam.transform.position, session.ToWorld(e.X, e.Y));
                float fuerza = e.B == BlastKind.Bomb ? 2.6f : e.B == BlastKind.Wreck || e.B == BlastKind.Mortar || e.B == BlastKind.Mine ? 1.5f : e.B > 0 ? 1.25f : 1f;
                float closeness = Mathf.Clamp01(1f - distance / (ShakeRange * (e.B > 0 ? 0.6f + 0.75f * fuerza : 1f)));
                shake = Mathf.Max(shake, closeness * closeness * fuerza);
            }
            if (e.Type == GameEvent.HouseCollapsed && session.Sim != null && !session.InMenu)
            {
                float closeness = Mathf.Clamp01(1f - Vector3.Distance(cam.transform.position, session.ToWorld(e.X, e.Y)) / (ShakeRange * 1.8f));
                shake = Mathf.Max(shake, closeness * 1.6f);
            }
            // El cañonazo y el cohete propios también se notan en la vista.
            if ((e.Type == GameEvent.CannonFired || e.Type == GameEvent.RocketFired) && session.Seat != null && e.A == session.Seat.SoldierId) shake = Mathf.Max(shake, 0.45f);
            if (e.Type == GameEvent.VehicleHit && session.Seat != null && session.Seat.SoldierId >= 0 && session.Sim.Soldiers[session.Seat.SoldierId].Riding == e.A) shake = Mathf.Max(shake, 0.6f);
            if (e.Type == GameEvent.BarricadeBroken && session.Sim != null && !session.InMenu)
            {
                // Como la explosión pero más corta: se nota a unos 25 m.
                float distance = Vector3.Distance(cam.transform.position, session.ToWorld(e.X, e.Y));
                float closeness = Mathf.Clamp01(1f - distance / (ShakeRange * 0.55f));
                shake = Mathf.Max(shake, closeness * closeness * 0.6f);
            }
            if (e.Type != GameEvent.Shot || session.Seat == null || e.A != session.Seat.SoldierId) return;
            // Sube la vista y desvía un poco: el jugador debe corregir. Tumbado, el retroceso es menor.
            Soldier me = session.Sim.Soldiers[e.A];
            Weapon gun = me.Weapon;
            float steady = me.Prone ? 0.5f : me.Crouched ? 0.8f : 1f;
            if (session.Sim.Modern)
            {
                // Con el arma apoyada se va la mitad; con el pulso perdido, más. Y cada tiro golpea el hombro.
                steady *= session.Sim.Rested(me) ? 0.6f : 1.1f + 0.35f * (float)me.Suppression;
                shake = Mathf.Max(shake, Mathf.Clamp((float)gun.KickUp * 0.035f, 0.03f, 0.2f));
            }
            // F03-036: cada arma con su patada. El cerrojo sube mucho y vuelve; la ráfaga sube poco y se acumula.
            float kick = (float)gun.KickUp * steady;
            recoil += kick;
            recoilReturn += kick * (float)gun.KickRecover;
            lastShotTime = Time.time;
            Yaw += (e.Tick % 3 - 1) * (float)gun.KickSide * steady;
            fovPunch = Mathf.Max(fovPunch, Mathf.Clamp((float)gun.KickUp * 0.35f, 0.2f, 1.6f) * steady);
        }

        private void Overview()
        {
            Yaw = 0f;
            Pitch = 48f;
            float w = session.Sim == null ? 240f : (float)session.Sim.World.Width;
            cam.transform.position = new Vector3(w / 2f, w * 0.35f, -w * 0.06f);
            if (w > 700f && session.Sim.World.Plantas.Length > 0 && session.Sim.World.Sectors.Length > 0)
            {
                // En un mapa muy grande, desde ahí todo es bruma: se enseña el pueblo, no el término entero.
                Frente.Core.Sector center = session.Sim.World.Sectors[session.Sim.World.Sectors.Length > 2 ? 2 : 0];
                float ground = (float)session.Sim.World.Ground(center.X, center.Y);
                Yaw = -25f;
                Pitch = 24f;
                cam.transform.position = new Vector3((float)center.X, ground + 75f, (float)(session.Sim.World.Height - center.Y)) - Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward * 150f;
            }
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        }

        /// <summary>Soldado al que sigue la cámara, controlado u observado.</summary>
        public int Subject()
        {
            if (session.Seat != null && session.Seat.SoldierId >= 0) return session.Seat.SoldierId;
            return Watched;
        }

        private void Update()
        {
            if (Mathf.Abs(shownDistance - view.ViewDistance - view.Horizon) > 0.5f)
            {
                shownDistance = view.ViewDistance + view.Horizon;
                cam.farClipPlane = view.Horizon + 150f;
                view.ApplyDistance();
            }
            if (session.Sim == null || session.InMenu || session.Benchmarking) return;
            bool free = !session.Paused && !session.AwaitingDeploy;
            if (free && Keys.Down(Act.View)) ToggleView();
            if (free && Keys.Down(Act.Spectate)) ToggleFree();
            if (session.Seat == null) Spectate();
            if (free && Mode == ViewMode.Free) JumpToScenarioCamera();
            FollowNewSoldier();
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            bool controlling = session.Seat != null && session.Seat.SoldierId >= 0;
            Soldier me = controlling ? session.Sim.Soldiers[session.Seat.SoldierId] : null;
            // Igual que el núcleo: no se apunta corriendo ni recargando (al acabar la recarga vuelve solo).
            BinocularsActive = controlling && free && captured && Mode == ViewMode.FirstPerson && me.Riding < 0
                && (me.Kind == Arsenal.Officer || me.Kind == Arsenal.Sniper)
                && (Keys.Held(Act.Binoculars) || (GetComponent<PlayerInput>() != null && GetComponent<PlayerInput>().BinocularsInHand(me)));
            // Apuntar alternando: correr, recargar o cambiar de soldado no lo dejan puesto para después.
            if (!Prefs.AimToggle || me == null || me.Running || me.Riding >= 0) aimLatched = false;
            else if (captured && Input.GetMouseButtonDown(1)) aimLatched = !aimLatched;
            Aiming = controlling && captured && !BinocularsActive && (Prefs.AimToggle ? aimLatched : Input.GetMouseButton(1)) && !me.Running
                && session.Sim.Tick - me.SwitchTick >= Simulation.DrawTicks
                && me.ReloadUntil == 0 && me.Riding < 0
                // Un arma pesada solo se encara montada, y el mortero no tiene mira: se apunta en el mapa.
                && !(me.Weapon.NeedsDeploy && (me.Weapon.Mortar || !session.Sim.GunReady(me)));
            ScopeActive = Aiming && free && Mode == ViewMode.FirstPerson && me.Kind == Arsenal.Sniper && !me.Weapon.Sidearm;
            // Correr abre un poco la vista; apuntar la cierra. Suavizado independiente de los fotogramas.
            float wanted = BinocularsActive ? Prefs.Fov * 0.45f : ScopeActive ? Prefs.Fov * 0.36f
                : Aiming ? Prefs.Fov * 0.6f : me != null && me.Riding < 0 && me.Running ? Prefs.Fov + 5f : Prefs.Fov;
            // El golpe del disparo se suma aparte: dentro del suavizado se acumulaba más cuantos más fotogramas.
            if (baseFov <= 0f) baseFov = Prefs.Fov;
            baseFov = Mathf.Lerp(baseFov, wanted, 1f - Mathf.Exp(-11f * Time.deltaTime));
            cam.fieldOfView = baseFov + fovPunch;
            fovPunch = Mathf.MoveTowards(fovPunch, 0f, Time.deltaTime * 12f);
            float climb = recoil * Mathf.Min(1f, Time.deltaTime * 14f);
            recoil -= climb;
            Pitch -= climb;
            // Pasada una décima sin disparar, el arma vuelve sola la parte que le corresponde.
            if (Time.time - lastShotTime > 0.1f && recoilReturn > 0f)
            {
                float back = recoilReturn * Mathf.Min(1f, Time.deltaTime * 8f);
                recoilReturn -= back;
                Pitch += back;
            }
            // Con el mapa táctico o el despliegue abiertos, el botón derecho no gira la cámara.
            PlayerInput panel = GetComponent<PlayerInput>();
            bool turning = captured || (Input.GetMouseButton(1) && (panel == null || !panel.Busy));
            if (turning && !session.Paused)
            {
                // Al apuntar se gira menos, en proporción al aumento y a la sensibilidad de apuntado.
                float speed = 2.4f * Prefs.Sensitivity * (Aiming ? Prefs.AimSensitivity : 1f) * baseFov / Prefs.Fov;
                Yaw += Input.GetAxis("Mouse X") * speed;
                float nod = -Input.GetAxis("Mouse Y") * speed * (Prefs.InvertY ? -1f : 1f);
                Pitch += nod;
                // Lo que el jugador ya ha bajado a mano no lo vuelve a bajar el arma sola.
                if (nod > 0f) recoilReturn = Mathf.Max(0f, recoilReturn - nod);
            }
            Pitch = Mathf.Clamp(Pitch, -70f, 85f);
            if (me != null && me.Riding < 0 && Simulation.Planted(me) && me.Primary.Emplaced)
            {
                // Sobre el trípode la vista no pasa del arco del arma: para mirar a otro lado hay que desmontarla.
                float centre = Mathf.Atan2((float)me.ArcX, -(float)me.ArcY) * 180f / Mathf.PI;
                float arc = (float)Simulation.GunArcDegrees;
                Yaw = centre + Mathf.Clamp(Mathf.DeltaAngle(centre, Yaw), -arc, arc);
                Pitch = Mathf.Clamp(Pitch, -20f, 25f);
            }
        }

        /// <summary>Al pasar a otro soldado se mira hacia donde él miraba, no hacia donde miraba el anterior.</summary>
        private void FollowNewSoldier()
        {
            int now = session.Seat == null ? -1 : session.Seat.SoldierId;
            if (now == controlled) return;
            controlled = now;
            if (now < 0) return;
            Soldier s = session.Sim.Soldiers[now];
            Yaw = Mathf.Atan2((float)s.LookX, -(float)s.LookY) * 180f / Mathf.PI;
            Pitch = 0f;
            recoil = 0f;
            recoilReturn = 0f;
        }

        /// <summary>Espectador: siguiente soldado, cámara automática, vista general y velocidad.</summary>
        private void Spectate()
        {
            if (session.Paused) return;
            if (Keys.Down(Act.NextSoldier))
            {
                Director = false;
                WatchNext();
            }
            if (Input.GetKeyDown(KeyCode.B))
            {
                Director = false;
                Watched = -1;
                Mode = ViewMode.Free;
                Overview();
            }
            if (Input.GetKeyDown(KeyCode.G)) Director = !Director;
            if (Input.GetKeyDown(KeyCode.Alpha1)) session.TimeScale = 1f;
            if (Input.GetKeyDown(KeyCode.Alpha2)) session.TimeScale = 2f;
            if (Input.GetKeyDown(KeyCode.Alpha3)) session.TimeScale = 4f;
            DirectorCut();
        }

        /// <summary>Teclas de los puntos de cámara del escenario 1 a 4, en la cámara libre (1 a 3 ya dan la velocidad).</summary>
        private static readonly KeyCode[] CameraKeys = { KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9 };

        /// <summary>
        /// Cámara libre: salta a un punto de cámara del escenario. Las coordenadas del núcleo pasan a Unity con
        /// z = alto - y; el rumbo del núcleo (0 = +y, 90 = +x) es yaw = 180 - rumbo.
        /// </summary>
        private void JumpToScenarioCamera()
        {
            if (session.Scenario == null) return;
            for (int i = 0; i < CameraKeys.Length && i < session.Scenario.Cameras.Count; i++)
            {
                if (!Input.GetKeyDown(CameraKeys[i])) continue;
                ScenarioCamera point = session.Scenario.Cameras[i];
                Director = false;
                Watched = -1;
                Yaw = 180f - (float)point.Heading;
                Pitch = (float)point.Pitch;
                cam.transform.position = session.ToWorld(point.X, point.Y) + Vector3.up * (float)point.Height;
                cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
                session.Say("Cámara " + (i + 1) + ": " + point.Name);
            }
        }

        /// <summary>La cámara automática salta a quien acaba de acertar, si el actual lleva rato quieto.</summary>
        private void DirectorCut()
        {
            if (!Director || Time.time < nextCut || lastAction < 0) return;
            Soldier star = session.Sim.Soldiers[lastAction];
            bool idle = Watched < 0 || !session.Sim.Soldiers[Watched].Alive || session.Sim.Tick - session.Sim.Soldiers[Watched].LastShotTick > 100;
            if (!idle || !star.Alive || lastAction == Watched) return;
            Watched = lastAction;
            Mode = ViewMode.ThirdPerson;
            nextCut = Time.time + 6f;
        }

        /// <summary>Punto de la pantalla, con el origen arriba; z negativa si queda detrás.</summary>
        public Vector3 OnScreen(Vector3 point)
        {
            Vector3 p = Reescalado.EnPantalla(cam, point);
            return new Vector3(p.x, Screen.height - p.y, p.z);
        }

        /// <summary>Vuelve a la vista de combate tras elegir soldado.</summary>
        public void PlayAgain()
        {
            Watched = -1;
            Mode = playMode;
        }

        public void ToggleView()
        {
            playMode = playMode == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson;
            if (Subject() >= 0) Mode = playMode;
        }

        /// <summary>Alterna entre espectador y soldado. Al salir, la IA recupera el control.</summary>
        private void ToggleFree()
        {
            if (Mode == ViewMode.Free)
            {
                if (session.Seat != null) session.Seat.Enter(session.Sim);
                if (Subject() >= 0) Mode = playMode;
                return;
            }
            if (session.Seat != null) session.Seat.Leave(session.Sim);
            Watched = -1;
            Mode = ViewMode.Free;
            cam.transform.position += Vector3.up * 8f;
        }

        public void WatchNext()
        {
            Soldier[] all = session.Sim.Soldiers;
            for (int i = 1; i <= all.Length; i++)
            {
                int id = (Watched + i + all.Length) % all.Length;
                if (!all[id].Alive) continue;
                Watched = id;
                Mode = playMode;
                return;
            }
        }

        private void LateUpdate()
        {
            if (session.Sim == null) return;
            if (session.InMenu)
            {
                Cinematic();
                return;
            }
            int subject = Subject();
            int hide = -1;
            bool waiting = Mode != ViewMode.Free && session.Seat != null && subject < 0;
            if (session.AwaitingDeploy)
            {
                Cinematic();
            }
            else if (waiting)
            {
                // Tras caer, la cámara se eleva despacio sobre el lugar; aún se puede mirar.
                float lift = cam.transform.position.y < GroundUnder(cam.transform.position) + 7f && !UnderRoof(cam.transform.position) ? Time.deltaTime * 1.5f : 0f;
                cam.transform.position += Vector3.up * lift;
                cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            }
            else if (Mode == ViewMode.Free || subject < 0 || !session.Sim.Soldiers[subject].Alive)
            {
                if (!session.Benchmarking) Fly();
            }
            else
            {
                hide = Follow(subject);
            }
            if (hide != hidden)
            {
                hidden = hide;
                view.HideForFirstPerson(hide);
            }
            ApplyShake();
        }

        /// <summary>Temblor corto y amortiguado sobre la rotación final; no toca Yaw ni Pitch, así que no desvía la puntería.</summary>
        private void ApplyShake()
        {
            if (shake <= 0.002f || session.InMenu || session.Paused)
            {
                if (session.InMenu) shake = 0f;
                return;
            }
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.6f);
            float t = Time.time * 38f;
            float amount = shake * 1.8f * Prefs.CameraShake;
            cam.transform.rotation = cam.transform.rotation * Quaternion.Euler(Mathf.Sin(t) * amount, Mathf.Sin(t * 1.3f + 1f) * amount, Mathf.Sin(t * 0.9f + 2f) * amount * 0.6f);
        }

        private float tilt;

        /// <summary>Primera o tercera persona sobre un soldado. Devuelve el que hay que ocultar.</summary>
        private int Follow(int subject)
        {
            Soldier s = session.Sim.Soldiers[subject];
            bool own = session.Seat != null && session.Seat.SoldierId == subject;
            Vector3 seatAt;
            float truckYaw;
            if (s.Riding >= 0 && view.RiderPose(subject, out seatAt, out truckYaw)) return FollowRider(subject, s, own, seatAt, truckYaw);
            rider = -1;
            Quaternion aim = own
                ? Quaternion.Euler(Pitch, Yaw, 0f)
                : Quaternion.LookRotation(new Vector3((float)s.LookX, -0.08f, -(float)s.LookY));
            bool slides = session.Sim.Sliding(s);
            float eyes = slides ? 0.72f : s.Prone ? 0.42f : s.Crouched ? 1.08f : 1.62f;
            // Agacharse y tumbarse bajan la vista con suavidad, sea cual sea la tasa de fotogramas.
            eyeHeight = Mathf.Lerp(eyeHeight, eyes, 1f - Mathf.Exp((slides ? -13f : -8f) * Time.deltaTime));
            // Balanceo leve al andar, mayor al correr, casi nulo al apuntar y ninguno tumbado.
            // Sin aliento, un jadeo lento y pequeño.
            bob += (float)s.Speed * Time.deltaTime * 2.2f;
            float swayWanted = s.Prone || s.Speed <= 0.5 ? 0f
                : Aiming ? 0.004f
                : s.Running ? 0.04f
                : s.Crouched ? 0.012f : 0.025f;
            swaySmooth = Mathf.Lerp(swaySmooth, swayWanted, 1f - Mathf.Exp(-6f * Time.deltaTime));
            float pant = s.Winded ? Mathf.Sin(Time.time * 9f) * 0.008f : 0f;
            float lift = Mode == ViewMode.FirstPerson ? Mathf.Abs(Mathf.Sin(bob)) * swaySmooth * Prefs.HeadBob + pant : 0f;
            if (session.Sim.Modern)
            {
                // Al deslizarse el cuerpo se ladea; bajo el fuego, el pulso tiembla; apoyado, no.
                tilt = Mathf.Lerp(tilt, slides ? 5f : 0f, 1f - Mathf.Exp(-10f * Time.deltaTime));
                float nerves = own && !session.Sim.Rested(s) ? Mathf.Clamp01((float)s.Suppression - 0.15f) * 0.55f * Prefs.CameraShake : 0f;
                float beat = Time.time * 9f;
                aim *= Quaternion.Euler((Mathf.PerlinNoise(beat, 0f) - 0.5f) * nerves, (Mathf.PerlinNoise(0f, beat) - 0.5f) * nerves, tilt);
            }
            Vector3 head = session.PositionOf(subject) + Vector3.up * (eyeHeight + lift);
            Vector3 target = head;
            int hide = -1;
            if (Mode == ViewMode.ThirdPerson)
            {
                target = Behind(s, head, aim);
                // Pegada a la nuca, el cuerpo tapa la pantalla: mejor no dibujarlo. Con margen, para que no parpadee.
                float gap = Vector3.Distance(target, head);
                tooClose = gap < (tooClose ? 0.95f : 0.7f);
                if (tooClose) hide = subject;
            }
            else hide = subject;
            bool near = Vector3.Distance(cam.transform.position, target) < 12f;
            float smooth = own || !near ? 1f : 1f - Mathf.Exp(-9f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, target, smooth);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, aim, own ? 1f : smooth);
            return hide;
        }

        /// <summary>
        /// Cámara por encima del hombro. En interiores, puertas y callejones se centra y se acerca; al chocar se
        /// recoge en el acto (nunca queda dentro de un muro) y vuelve a salir despacio, sin tirones al rozar esquinas.
        /// </summary>
        private Vector3 Behind(Soldier s, Vector3 head, Quaternion aim)
        {
            World world = session.Sim.World;
            bool close = world.Covered(s.X, s.Y) || world.IsNarrow(world.CellAt(s.X, s.Y));
            tight = Mathf.MoveTowards(tight, close ? 1f : 0f, Time.deltaTime * 2.5f);
            float k = tight * tight * (3f - 2f * tight);
            Vector3 open = new Vector3(0.55f, 0.35f, Aiming ? -1.6f : -3.2f);
            Vector3 indoors = new Vector3(0.32f, 0.18f, Aiming ? -1.1f : -1.9f);
            Vector3 safe = view.FueraDeCopas(head, KeepOutOfWalls(head, head + aim * Vector3.Lerp(open, indoors, k)));
            // La cámara nunca baja del suelo al mirar hacia arriba en una ladera.
            safe.y = Mathf.Max(safe.y, GroundUnder(safe) + 0.25f);
            Vector3 away = safe - head;
            float free = away.magnitude;
            if (free < 0.01f) return safe;
            reach = free < reach ? free : Mathf.Lerp(reach, free, 1f - Mathf.Exp(-5f * Time.deltaTime));
            return head + away / free * Mathf.Min(reach, free);
        }

        private float GroundUnder(Vector3 p)
        {
            World world = session.Sim.World;
            return (float)world.Ground(System.Math.Max(0.0, System.Math.Min(world.Width, p.x)), System.Math.Max(0.0, System.Math.Min(world.Height, world.Height - p.z)));
        }

        private bool UnderRoof(Vector3 p)
        {
            World world = session.Sim.World;
            return p.x > 0f && p.z > 0f && p.x < world.Width && p.z < world.Height && world.Covered(p.x, world.Height - p.z) && p.y < GroundUnder(p) + 3f;
        }

        /// <summary>
        /// Soldado montado en un camión. Tercera persona: cámara de conducción unos 9 m detrás y 4 m por encima,
        /// que sigue el rumbo del camión con suavizado. Primera persona: desde el asiento, con la vista girando
        /// junto al camión para que mirar a un lado no se pierda en las curvas.
        /// </summary>
        private int FollowRider(int subject, Soldier s, bool own, Vector3 seatAt, float truckYaw)
        {
            if (rider != subject)
            {
                rider = subject;
                chaseYaw = truckYaw;
                lastTruckYaw = truckYaw;
                if (own)
                {
                    // Revisión 4: al subir se mira al frente y un poco abajo, para ver el capó y la calzada.
                    Yaw = truckYaw;
                    Pitch = s.Seat == 0 ? 6f : 0f;
                }
            }
            if (view.VehicleModelOf(s.Riding).Armed) return FollowArmed(subject, s, own, truckYaw);
            float turned = Mathf.DeltaAngle(lastTruckYaw, truckYaw);
            lastTruckYaw = truckYaw;
            if (Mode == ViewMode.ThirdPerson)
            {
                Vector3 truckAt;
                float yaw;
                if (!view.TruckAt(s.Riding, out truckAt, out yaw)) truckAt = seatAt;
                chaseYaw = Mathf.LerpAngle(chaseYaw, truckYaw, 1f - Mathf.Exp(-3f * Time.deltaTime));
                if (own) Yaw = chaseYaw;
                Vector3 from = truckAt + Vector3.up * 2f;
                Vector3 target = view.FueraDeCopas(from, KeepOutOfWalls(from, truckAt + Quaternion.Euler(0f, chaseYaw, 0f) * (view.VehicleModelOf(s.Riding) == VehicleModel.Truck ? new Vector3(0f, 4f, -9f) : new Vector3(0f, 2.6f, -5.6f))));
                target.y = Mathf.Max(target.y, GroundUnder(target) + 0.6f);
                cam.transform.position = target;
                cam.transform.rotation = Quaternion.LookRotation(truckAt + Vector3.up * 1.5f - target);
                return -1;
            }
            // La vista consulta la cabina real: el recurso importado tiene el techo más bajo.
            if (!view.RiderEye(subject, out Vector3 eye))
                eye = seatAt + Vector3.up * (s.Seat == 0 ? 1.1f : 1.15f);
            Quaternion aim;
            if (own)
            {
                Yaw += turned;
                if (s.Seat == 0)
                {
                    Yaw = truckYaw + Mathf.Clamp(Mathf.DeltaAngle(truckYaw, Yaw), -80f, 80f);
                    Pitch = Mathf.Clamp(Pitch, -30f, 40f);
                }
                aim = Quaternion.Euler(Pitch, Yaw, 0f);
            }
            else aim = Quaternion.Euler(0f, truckYaw, 0f);
            cam.transform.position = eye;
            cam.transform.rotation = aim;
            return subject;
        }

        /// <summary>
        /// Tanque o avión: la vista gira libre con el ratón y el aparato la persigue. Desde fuera, la cámara va detrás de la
        /// mirada; desde dentro, asomado a la escotilla o en la cabina, que se ladea con el avión.
        /// </summary>
        private int FollowArmed(int subject, Soldier s, bool own, float vehicleYaw)
        {
            Vector3 at;
            float yaw;
            if (!view.TruckAt(s.Riding, out at, out yaw)) return -1;
            bool plane = view.VehicleModelOf(s.Riding).Flies;
            Vector3 front = view.RumboDe(s.Riding);
            Quaternion aim = own ? Quaternion.Euler(Pitch, Yaw, 0f) : Quaternion.LookRotation(new Vector3(front.x, front.y - 0.08f, front.z));
            if (Mode == ViewMode.FirstPerson)
            {
                Vector3 eye;
                view.RiderEye(subject, out eye);
                cam.transform.position = eye;
                cam.transform.rotation = aim * Quaternion.Euler(0f, 0f, plane ? view.LadeoDe(s.Riding) * 0.8f : 0f);
                return subject;
            }
            Vector3 pivot = at + Vector3.up * (plane ? 1.8f : 2.4f);
            Vector3 target = pivot + aim * (plane ? new Vector3(0f, 2.2f, -11.5f) : new Vector3(0f, 1.2f, -8.5f));
            // En el aire no hay muros ni copas que esquivar.
            if (at.y - GroundUnder(at) < 6f) target = view.FueraDeCopas(pivot, KeepOutOfWalls(pivot, target));
            target.y = Mathf.Max(target.y, GroundUnder(target) + 0.6f);
            bool near = Vector3.Distance(cam.transform.position, target) < 40f;
            cam.transform.position = own || !near ? target : Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            cam.transform.rotation = aim;
            return -1;
        }

        /// <summary>Plano lento que rodea la batalla: fondo del menú y de la pantalla de despliegue.</summary>
        private void Cinematic()
        {
            World world = session.Sim.World;
            orbit += Time.unscaledDeltaTime * 2.2f;
            float cx = (float)world.Width / 2f;
            float cz = (float)world.Height / 2f;
            float radius = (float)world.Width * 0.55f;
            if (world.Width > 300.0 && world.Sectors.Length > 0)
            {
                // En un mapa grande el centro puede ser monte: se rodea la zona de los sectores.
                cx = cz = 0f;
                foreach (Sector s in world.Sectors) { cx += (float)s.X; cz += (float)(world.Height - s.Y); }
                cx /= world.Sectors.Length;
                cz /= world.Sectors.Length;
                radius = 150f;
            }
            float a = orbit * Mathf.Deg2Rad;
            float floor = GroundUnder(new Vector3(cx, 0f, cz));
            Vector3 position = new Vector3(cx + Mathf.Cos(a) * radius, 0f, cz + Mathf.Sin(a) * radius);
            // Sobre el relieve: a altura fija, en Arén la cámara pasaba por dentro de las laderas.
            position.y = Mathf.Max(floor + 26f, GroundUnder(position) + 14f) + Mathf.Sin(orbit * 0.05f) * 6f;
            cinematicHeight = cinematicHeight < -900f ? position.y : Mathf.Lerp(cinematicHeight, position.y, 1f - Mathf.Exp(-0.8f * Time.unscaledDeltaTime));
            position.y = Mathf.Max(cinematicHeight, GroundUnder(position) + 6f);
            Vector3 target = new Vector3(cx + Mathf.Sin(orbit * 0.07f) * 30f, floor, cz);
            cam.transform.position = position;
            cam.transform.rotation = Quaternion.LookRotation(target - position);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50f, Time.unscaledDeltaTime * 2f);
            if (hidden != -1)
            {
                hidden = -1;
                view.HideForFirstPerson(-1);
            }
        }

        private void Fly()
        {
            float speed = Keys.Held(Act.Run) ? 60f : 22f;
            Vector3 move = new Vector3(Keys.Strafe(), 0f, Keys.Walk());
            if (Keys.Held(Act.Up)) move.y += 1f;
            if (Keys.Held(Act.Down)) move.y -= 1f;
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 p = cam.transform.position + cam.transform.rotation * move * (speed * Time.unscaledDeltaTime);
            cam.transform.position = new Vector3(p.x, Mathf.Clamp(p.y, GroundUnder(p) + 1f, GroundUnder(p) + 200f), p.z);
        }

        private const float EaveMargin = 0.6f;
        private const float EaveCameraHeight = 3.1f;

        /// <summary>Acerca la cámara si un muro del núcleo se interpone.</summary>
        private Vector3 KeepOutOfWalls(Vector3 from, Vector3 to)
        {
            World world = session.Sim.World;
            double nearest = 1.0;
            double bx0 = System.Math.Min(from.x, to.x) - 0.3, bx1 = System.Math.Max(from.x, to.x) + 0.3;
            double by0 = world.Height - System.Math.Max(from.z, to.z) - 0.3, by1 = world.Height - System.Math.Min(from.z, to.z) + 0.3;
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.X1 < bx0 || o.X0 > bx1 || o.Y1 < by0 || o.Y0 > by1) continue;
                if (o.Open || (!o.Tall && to.y > 1.2f)) continue;
                nearest = System.Math.Min(nearest, o.Enter(from.x, world.Height - from.z, to.x, world.Height - to.z, 0.25));
            }
            Vector3 result = Vector3.Lerp(from, to, Mathf.Max(0.1f, (float)nearest * 0.95f));
            // El alero sobresale 0,35 m del muro. Si la cámara (que sube al mirar abajo) queda dentro del
            // tejado, Unity no dibuja sus caras vistas desde dentro y el tejado «desaparece»; se baja bajo el alero.
            double ex = result.x, ey = world.Height - result.z;
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.Open || !o.Tall) continue;
                if (o.Points != null && !o.Near(ex, ey, EaveMargin)) continue;
                if (ex < o.X0 - EaveMargin || ex > o.X1 + EaveMargin || ey < o.Y0 - EaveMargin || ey > o.Y1 + EaveMargin) continue;
                result.y = Mathf.Min(result.y, (float)world.Ground(ex, ey) + EaveCameraHeight);
            }
            // Dentro de una casa la cámara no sube por encima de los dinteles ni atraviesa el tejado.
            double ry = world.Height - result.z;
            if (world.Covered(result.x, ry)) result.y = Mathf.Min(result.y, (float)world.Ground(result.x, ry) + 2.6f);
            return result;
        }
    }
}
