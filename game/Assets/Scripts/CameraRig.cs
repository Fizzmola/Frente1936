using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    public enum ViewMode { Free, FirstPerson, ThirdPerson }

    /// <summary>Cámara libre, primera y tercera persona sobre el mismo estado.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public ViewMode Mode { get; private set; }
        /// <summary>Soldado observado cuando no se controla a ninguno; -1 si la cámara es libre.</summary>
        public int Watched { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        private GameSession session;
        private BattlefieldView view;
        private Camera cam;
        /// <summary>El jugador está apuntando.</summary>
        public bool Aiming { get; private set; }
        public Transform CameraTransform { get { return cam.transform; } }
        /// <summary>Sensibilidad del ratón; se conserva entre partidas.</summary>
        public float Sensitivity = 1f;

        private const float NormalView = 70f;
        private ViewMode playMode = ViewMode.FirstPerson;
        private float recoil;
        /// <summary>Cámara automática: busca a quien está combatiendo.</summary>
        public bool Director { get; private set; }
        private float nextCut;
        private int lastAction = -1;
        private int controlled = -1;
        private float eyeHeight = 1.6f;
        private int hidden = -1;

        public void Setup(GameSession owner)
        {
            session = owner;
            view = GetComponent<BattlefieldView>();
            Sensitivity = PlayerPrefs.GetFloat("sensibilidad", 1f);
            session.Happened += OnEvent;
            cam = Camera.main;
            if (cam == null)
            {
                GameObject holder = new GameObject("Cámara");
                holder.tag = "MainCamera";
                cam = holder.AddComponent<Camera>();
                holder.AddComponent<AudioListener>();
            }
            cam.fieldOfView = NormalView;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.73f, 0.82f);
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
            Aiming = false;
            lastAction = -1;
            controlled = -1;
            Director = false;
            if (side < 0) Overview();
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Type == GameEvent.Hit) lastAction = e.B;
            if (e.Type != GameEvent.Shot || session.Seat == null || e.A != session.Seat.SoldierId) return;
            // Sube la vista y desvía un poco: el jugador debe corregir.
            bool support = session.Sim.Soldiers[e.A].Weapon.Automatic();
            recoil += support ? 0.7f : 2.2f;
            Yaw += (e.Tick % 3 - 1) * (support ? 0.35f : 0.5f);
        }

        private void Overview()
        {
            Yaw = 0f;
            Pitch = 48f;
            float w = session.Sim == null ? 240f : (float)session.Sim.World.Width;
            cam.transform.position = new Vector3(w / 2f, w * 0.35f, -w * 0.06f);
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
            if (session.Sim == null) return;
            if (Input.GetKeyDown(KeyCode.V)) ToggleView();
            if (Input.GetKeyDown(KeyCode.F)) ToggleFree();
            if (session.Seat == null) Spectate();
            FollowNewSoldier();
            bool captured = Cursor.lockState == CursorLockMode.Locked;
            bool controlling = session.Seat != null && session.Seat.SoldierId >= 0;
            Aiming = controlling && captured && Input.GetMouseButton(1) && !Input.GetKey(KeyCode.LeftShift);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Aiming ? 45f : NormalView, Time.deltaTime * 11f);
            float climb = recoil * Mathf.Min(1f, Time.deltaTime * 14f);
            recoil -= climb;
            Pitch -= climb;
            bool turning = captured || Input.GetMouseButton(1);
            if (turning && !session.Paused)
            {
                // Al apuntar se gira menos, en proporción al aumento.
                float speed = 2.4f * Sensitivity * cam.fieldOfView / NormalView;
                Yaw += Input.GetAxis("Mouse X") * speed;
                Pitch -= Input.GetAxis("Mouse Y") * speed;
            }
            Pitch = Mathf.Clamp(Pitch, -70f, 85f);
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
        }

        /// <summary>Espectador: siguiente soldado, cámara automática, vista general y velocidad.</summary>
        private void Spectate()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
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
            if (!Director || Time.time < nextCut || lastAction < 0) return;
            Soldier star = session.Sim.Soldiers[lastAction];
            bool idle = Watched < 0 || !session.Sim.Soldiers[Watched].Alive || session.Sim.Tick - session.Sim.Soldiers[Watched].LastShotTick > 100;
            if (!idle || !star.Alive || lastAction == Watched) return;
            Watched = lastAction;
            Mode = ViewMode.ThirdPerson;
            nextCut = Time.time + 5f;
        }

        /// <summary>Punto de la pantalla, con el origen arriba; z negativa si queda detrás.</summary>
        public Vector3 OnScreen(Vector3 point)
        {
            Vector3 p = cam.WorldToScreenPoint(point);
            return new Vector3(p.x, Screen.height - p.y, p.z);
        }

        public void ChangeSensitivity()
        {
            Sensitivity = Sensitivity >= 2f ? 0.25f : Sensitivity + 0.25f;
            PlayerPrefs.SetFloat("sensibilidad", Sensitivity);
        }

        /// <summary>Vuelve a la vista de combate tras elegir soldado.</summary>
        public void PlayAgain()
        {
            Watched = -1;
            Mode = playMode;
        }

        private void ToggleView()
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
            int subject = Subject();
            int hide = -1;
            bool waiting = Mode != ViewMode.Free && session.Seat != null && subject < 0;
            if (waiting)
            {
                // Tras caer, la cámara se eleva despacio sobre el lugar; aún se puede mirar.
                float lift = cam.transform.position.y < 7f ? Time.deltaTime * 1.5f : 0f;
                cam.transform.position += Vector3.up * lift;
                cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            }
            else if (Mode == ViewMode.Free || subject < 0 || !session.Sim.Soldiers[subject].Alive)
            {
                Fly();
            }
            else
            {
                Soldier s = session.Sim.Soldiers[subject];
                bool own = session.Seat != null && session.Seat.SoldierId == subject;
                Quaternion aim = own
                    ? Quaternion.Euler(Pitch, Yaw, 0f)
                    : Quaternion.LookRotation(new Vector3((float)s.LookX, -0.08f, -(float)s.LookY));
                eyeHeight = Mathf.Lerp(eyeHeight, s.Crouched ? 1.05f : 1.6f, Time.deltaTime * 10f);
                Vector3 eyes = session.PositionOf(subject) + Vector3.up * eyeHeight;
                Vector3 target = eyes;
                if (Mode == ViewMode.ThirdPerson) target = KeepOutOfWalls(eyes, eyes + aim * new Vector3(0.6f, 0.5f, -3.4f));
                else hide = subject;
                bool near = Vector3.Distance(cam.transform.position, target) < 12f;
                float smooth = own || !near ? 1f : Time.deltaTime * 9f;
                cam.transform.position = Vector3.Lerp(cam.transform.position, target, smooth);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, aim, own ? 1f : smooth);
            }
            if (hide != hidden)
            {
                hidden = hide;
                view.HideForFirstPerson(hide);
            }
        }

        private void Fly()
        {
            float speed = Input.GetKey(KeyCode.LeftShift) ? 60f : 22f;
            Vector3 move = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            if (Input.GetKey(KeyCode.E)) move.y += 1f;
            if (Input.GetKey(KeyCode.Q)) move.y -= 1f;
            cam.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 p = cam.transform.position + cam.transform.rotation * move * speed * Time.deltaTime;
            cam.transform.position = new Vector3(p.x, Mathf.Clamp(p.y, 1f, 200f), p.z);
        }

        /// <summary>Acerca la cámara si un muro del núcleo se interpone.</summary>
        private Vector3 KeepOutOfWalls(Vector3 from, Vector3 to)
        {
            World world = session.Sim.World;
            double nearest = 1.0;
            foreach (Obstacle o in world.Obstacles)
            {
                if (!o.Tall && to.y > 1.2f) continue;
                nearest = System.Math.Min(nearest, o.Enter(from.x, world.Height - from.z, to.x, world.Height - to.z, 0.25));
            }
            return Vector3.Lerp(from, to, Mathf.Max(0.1f, (float)nearest * 0.95f));
        }
    }
}
