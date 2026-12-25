using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Arma y brazos en primera persona. Cada mano va a su sitio del arma y los codos se calculan
    /// solos. Apuntado por las miras reales del modelo, retroceso, cerrojo tras cada disparo, recarga
    /// con peine o cargador, carrera, fogonazo y vainas. Solo es imagen: no cambia la batalla.
    /// </summary>
    public sealed partial class HeldWeapon : MonoBehaviour
    {
        private sealed class Arm
        {
            public Transform Upper;
            public Transform Lower;
            public Transform Hand;
            public Renderer[] Sleeve;
            /// <summary>Mano plana de siempre, y las que cierran sobre las armas del catálogo.</summary>
            public GameObject Flat;
            public Transform Fist;
            public Transform Palm;
            /// <summary>Mano que pinza un cartucho o un cargador.</summary>
            public Transform Pinch;
            public Transform Finger;
        }

        private sealed class Casing
        {
            public Transform Item;
            public Vector3 Velocity;
            public float Until;
        }

        private const float UpperLength = 0.32f;
        private const float LowerLength = 0.3f;

        private GameSession session;
        private CameraRig rig;
        private BattlefieldView view;
        private Transform holder;
        /// <summary>Mallas de Blender ya montadas sobre el arma propia, por clave; la que se ve y su arma.</summary>
        private readonly Dictionary<string, GunModel> skins = new Dictionary<string, GunModel>();
        private string skinKey;
        private int skinGun = -1;
        /// <summary>Arma del catálogo que se ve, con sus propias miras, manos y piezas; null si se ve la de cubos.</summary>
        private GunModel skinned;
        private GaleriaCatalogo.Puntos grip;
        private GunModel Shown { get { return skinned != null ? skinned : guns[shown]; } }
        private Transform gunMount;
        private GunModel[] guns;
        private int shown = -1;
        private int dressedFor = -1;
        private Arm right;
        private Arm left;
        private Transform flash;
        private Light flashLight;
        private float flashUntil;
        private readonly List<Casing> casings = new List<Casing>();
        private float kick;
        private float kickSide;
        // Retroceso con muelle: el arma va hacia atrás y arriba de golpe, vuelve con un leve rebote y, en ráfaga,
        // sube poco a poco mientras se sigue disparando (se recupera al soltar).
        private float kickVel;
        private float climb;
        private float lastShotAt = -10f;
        private float kickWeight = 1f;
        private float sway;
        private Vector2 lag;
        private Vector3 offset;
        private Vector3 turn;
        private float aimBlend;
        private float runBlend;
        private int shotsSeen;
        private float throwAt = -10f;
        private float stepBlend;     // balanceo al andar: entra y sale poco a poco
        private float crowd;         // 0..1: hay una pared delante y el arma se recoge
        private float dip;           // el arma baja un instante al caer o al agacharse
        private float dipVel;
        private bool wasAirborne;
        private int lastStance;
        private const float ThrowSeconds = (Simulation.WindupTicks + Simulation.ThrowRecoverTicks) / (float)Simulation.TicksPerSecond;

        /// <summary>P2-05: el arma en primera persona está a la vista y dibuja su propio fogonazo.</summary>
        public bool Visible { get { return holder != null && holder.gameObject.activeSelf; } }

        /// <summary>Boca del arma en mano, en el mundo: de ahí sale el chorro del lanzallamas.</summary>
        public Vector3 MuzzleWorld { get { return shown < 0 ? holder.position : gunMount.position + gunMount.rotation * Shown.Muzzle; } }

        public void Setup(GameSession owner, CameraRig cameraRig)
        {
            session = owner;
            rig = cameraRig;
            view = GetComponent<BattlefieldView>();
            holder = new GameObject("Primera persona").transform;
            holder.SetParent(rig.CameraTransform, false);
            gunMount = new GameObject("Arma").transform;
            gunMount.SetParent(holder, false);
            guns = new GunModel[Gunsmith.Names.Length];
            for (int i = 0; i < guns.Length; i++)
            {
                guns[i] = Gunsmith.Build(i, gunMount, view, false);
                guns[i].Root.SetActive(false);
            }
            right = BuildArm("Brazo derecho");
            left = BuildArm("Brazo izquierdo");
            flash = new GameObject("Fogonazo").transform;
            flash.SetParent(gunMount, false);
            Material fire = view.Glow(new Color(1f, 0.78f, 0.38f));
            for (int i = 0; i < 3; i++)
            {
                Transform petal = Piece(Shapes.Cube, flash, Vector3.zero, new Vector3(0.012f, 0.09f, 0.11f), fire);
                petal.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
            }
            Piece(Shapes.Ico, flash, new Vector3(0f, 0f, 0.02f), new Vector3(0.05f, 0.05f, 0.09f), view.Glow(new Color(1f, 0.95f, 0.75f)));
            flashLight = flash.gameObject.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = new Color(1f, 0.75f, 0.4f);
            flashLight.range = 7f;
            flashLight.intensity = 2.5f;
            flash.gameObject.SetActive(false);
            session.Happened += OnEvent;
        }

        private Transform Piece(Mesh mesh, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = position;
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// <summary>Brazo de dos tramos que crecen hacia +z desde su articulación, y mano con pulgar.</summary>
        private Arm BuildArm(string name)
        {
            Arm a = new Arm();
            Material cloth = view.Paint(Color.white);
            Material skin = view.Paint(new Color(0.8f, 0.6f, 0.47f));
            a.Upper = new GameObject(name).transform;
            a.Upper.SetParent(holder, false);
            Transform u = Piece(Shapes.Manga, a.Upper, Vector3.zero, new Vector3(0.105f, 0.1f, UpperLength + 0.03f), cloth);
            a.Lower = new GameObject("Antebrazo").transform;
            a.Lower.SetParent(holder, false);
            Transform l = Piece(Shapes.Manga, a.Lower, Vector3.zero, new Vector3(0.088f, 0.083f, LowerLength + 0.004f), cloth);
            Transform cuff = Piece(Shapes.Muneca, a.Lower, new Vector3(0f, 0f, LowerLength - 0.028f), new Vector3(0.07f, 0.065f, 0.05f), skin);
            a.Hand = new GameObject("Mano").transform;
            a.Hand.SetParent(holder, false);
            a.Flat = new GameObject("Mano plana");
            a.Flat.transform.SetParent(a.Hand, false);
            Piece(Shapes.Cube, a.Flat.transform, new Vector3(0f, 0f, 0.035f), new Vector3(0.082f, 0.034f, 0.085f), skin);
            Piece(Shapes.Cube, a.Flat.transform, new Vector3(0f, -0.022f, 0.085f), new Vector3(0.078f, 0.04f, 0.03f), skin).localRotation = Quaternion.Euler(35f, 0f, 0f);
            Piece(Shapes.Cube, a.Flat.transform, new Vector3(0.042f, 0.012f, 0.05f), new Vector3(0.024f, 0.024f, 0.06f), skin).localRotation = Quaternion.Euler(0f, -25f, 0f);
            bool leftArm = name == "Brazo izquierdo";
            a.Fist = ManoSuave.Montar("Puño", ManoSuave.Puno, leftArm, 1f, a.Hand, skin);
            if (leftArm)
            {
                a.Palm = ManoSuave.Montar("Palma", ManoSuave.Palma, false, 1f, a.Hand, skin);
                a.Pinch = ManoSuave.Montar("Pinza", ManoSuave.Pinza, false, 1f, a.Hand, skin);
                a.Pinch.gameObject.SetActive(false);
            }
            else
            {
                a.Finger = ManoAgarre.Cubo(a.Fist, ManoAgarre.Nudillo, Vector3.one * 0.016f, skin);
                a.Finger.GetComponent<MeshFilter>().sharedMesh = ManoSuave.Dedo;
                a.Pinch = ManoSuave.Montar("Pinza", ManoSuave.Pinza, true, 1f, a.Hand, skin);
                a.Pinch.gameObject.SetActive(false);
            }
            a.Fist.gameObject.SetActive(false);
            if (a.Palm != null) a.Palm.gameObject.SetActive(false);
            a.Sleeve = new[] { u.GetComponent<Renderer>(), l.GetComponent<Renderer>() };
            cuff.name = "Muñeca";
            return a;
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Type == GameEvent.GrenadeReady && e.A == rig.Subject()) throwAt = Time.time;
            if (e.Type != GameEvent.Shot || e.A != rig.Subject()) return;
            // F03-036: la patada visible sigue a la del arma: fuerte en el cerrojo, corta en la ráfaga.
            Weapon gun = session.Sim != null && e.A >= 0 && e.A < session.Sim.Soldiers.Length ? session.Sim.Soldiers[e.A].Weapon : null;
            float strength = gun == null ? 1f : Mathf.Clamp((float)gun.KickUp / 2.2f, 0.35f, 1.6f);
            bool burst = gun != null && gun.Automatic();
            if (gun != null && gun.Pellets > 1) strength *= 1.35f;
            if (burst) strength *= 0.6f;
            kickWeight = strength;
            kickVel += strength * (burst ? 9f : 14f);
            if (burst && Time.time - lastShotAt < 0.25f) climb = Mathf.Min(climb + 0.35f * strength, 3.5f);
            lastShotAt = Time.time;
            kickSide = (e.Tick * 7 % 5 - 2) * 0.25f;
            shotsSeen++;
            if (shown < 0) return;
            flashUntil = Time.time + 0.045f;
            GunModel g = Shown;
            flash.localPosition = g.Muzzle + new Vector3(0f, 0f, 0.05f);
            flash.localRotation = Quaternion.Euler(0f, 0f, e.Tick * 47f % 360f);
            // P2-13: la vaina sale al abrirse la acción, a la cadencia de cada arma.
            g.HandCycle = Ciclo(gun);
            if (!g.KeepsCase) Eject(g.BoltAction ? 0.4f * g.HandCycle : g.Lever || g.Pump ? 0.42f * g.HandCycle : 0.03f);
        }

        /// <summary>Segundos entre dos tiros del jugador con esa arma.</summary>
        public static float Ciclo(Weapon w)
        {
            if (w == null) return 1f;
            return (w.PlayerIntervalTicks > 0 ? w.PlayerIntervalTicks : w.IntervalTicks) / (float)Simulation.TicksPerSecond;
        }

        /// <summary>Revisión de armas (-armas): malla, recarga de 0 a 1, segundos desde el tiro y si apunta. Null: no se usa.</summary>
        public static string PruebaMalla;
        public static float PruebaRecarga = -1f, PruebaDisparo = 10f;
        public static bool PruebaApunta;

        /// <summary>Vaina de latón que sale despedida a la derecha; en los fusiles, al abrir el cerrojo.</summary>
        private void Eject(float delay)
        {
            if (casings.Count > 12) return;
            int model = shown < 0 ? 0 : Shown.Model;
            float size = model == Gunsmith.Pistol || model == Gunsmith.Naranjero || model == Gunsmith.Mp28 ? 0.42f : 1f;
            Transform c = Piece(Gunsmith.Vaina, holder, Vector3.zero, Vector3.one * size, view.GunMaterial(3, 0));
            c.gameObject.SetActive(false);
            casings.Add(new Casing { Item = c, Velocity = new Vector3(1.6f, 1.4f, -0.3f), Until = Time.time + delay });
        }

        private void LateUpdate()
        {
            int subject = session.Sim == null ? -1 : rig.Subject();
            Soldier me = subject >= 0 ? session.Sim.Soldiers[subject] : null;
            bool show = me != null && me.Alive && me.Riding < 0 && !session.InMenu && !session.AwaitingDeploy
                && rig.Mode == ViewMode.FirstPerson && !rig.ScopeActive && !rig.BinocularsActive;
            // La ametralladora a cuestas no se ve; el mortero va en las manos y, montado, queda en el suelo. Con un útil en la mano, sí se ve el útil.
            if (playerInput == null) playerInput = GetComponent<PlayerInput>();
            if (show && me.Weapon.NeedsDeploy && (me.Weapon.Mortar || !session.Sim.GunReady(me)) && UtilDe(me, playerInput == null ? 0 : playerInput.Gadget) == null) show = false;
            if (holder.gameObject.activeSelf != show) holder.gameObject.SetActive(show);
            MorteroEnSuelo(me);
            UpdateCasings();
            if (!show) return;
            // F03-033: al cambiar de arma, la vieja baja, se cambia el modelo a mitad del gesto y la nueva sube.
            int model = Gunsmith.ModelOf(me);
            float draw = (session.Sim.Tick + session.Blend - me.SwitchTick) / Simulation.DrawTicks;
            bool drawing = draw >= 0f && draw < 1f;
            if (model != shown && (shown < 0 || !drawing || draw >= 0.5f))
            {
                if (shown >= 0) guns[shown].Root.SetActive(false);
                shown = model;
                guns[shown].Root.SetActive(true);
                offset = new Vector3(0.1f, -0.45f, 0.1f);
            }
            if (dressedFor != me.Id)
            {
                dressedFor = me.Id;
                BattlefieldView.Outfit outfit = BattlefieldView.Dress(me);
                Material sleeve = Telas.Manga(outfit.Jacket) ?? view.Paint(outfit.Jacket);
                Material skin = Telas.Piel(outfit.Skin) ?? view.Paint(outfit.Skin);
                foreach (Arm a in new[] { right, left })
                {
                    foreach (Renderer r in a.Sleeve) r.sharedMaterial = sleeve;
                    foreach (Renderer r in a.Hand.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = skin;
                    foreach (Renderer r in a.Lower.GetComponentsInChildren<Renderer>(true))
                    {
                        if (r.gameObject.name == "Muñeca") r.sharedMaterial = skin;
                    }
                }
            }
            if (UtilEnMano(me)) return;
            Skin(me, guns[shown]);
            GunModel g = Shown;
            float now = session.Sim.Tick + session.Blend;
            float reload = me.ReloadUntil > 0 ? Mathf.Clamp01(1f - (me.ReloadUntil - now) / me.Weapon.ReloadTicks) : -1f;
            float sinceShot = (now - me.LastShotTick) / Simulation.TicksPerSecond;
            Vector3 handR;
            Vector3 handL;
            Vector3 tilt;
            if (PruebaMalla != null)
            {
                reload = PruebaRecarga;
                sinceShot = PruebaDisparo;
            }
            g.HandCycle = Ciclo(me.Weapon);
            g.Missing = Mathf.Max(1, me.Weapon.Rounds - me.Rounds);
            if (PruebaMalla != null && g.BoltAction) g.Missing = 5;
            g.CycleSeconds = me.Weapon.Automatic() && me.Weapon.Rpm > 0.0 ? (float)(60.0 / me.Weapon.Rpm) : 0f;
            Gunsmith.Work(g, reload, sinceShot, me.Prone, out handR, out handL, out tilt);

            float dt = Time.deltaTime;
            bool aiming = (rig.Aiming || PruebaMalla != null && PruebaApunta) && reload < 0f;
            // Al recargar corriendo manda la recarga: antes se sumaban los dos giros y el arma acababa atravesada.
            bool running = me.Running && !aiming && reload < 0f;
            // F03-040: encarar depende del peso del arma (pistola 0,11 s; fusil 0,15 s; escopeta y ametrallador 0,2 s).
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * AimSpeed(g.Model) * (1f - 0.35f * Heft(me.Weapon)));
            runBlend = Mathf.MoveTowards(runBlend, running ? 1f : 0f, dt * 5f);
            // Muelle crítico algo blando: sube en 30-40 ms y vuelve en unos 150 ms con un rebote pequeño.
            // Un arma pesada empuja despacio y tarda en volver; una ligera da un golpe corto y seco.
            float stiffness = Mathf.Lerp(330f, 170f, Heft(me.Weapon)), damping = 2f * Mathf.Sqrt(stiffness) * 0.72f;
            for (float left = dt; left > 0f; left -= 0.008f)
            {
                float h = Mathf.Min(0.008f, left);
                kickVel += (-stiffness * kick - damping * kickVel) * h;
                kick += kickVel * h;
            }
            if (Time.time - lastShotAt > 0.2f) climb = Mathf.MoveTowards(climb, 0f, dt * 6f);
            sway += (float)me.Speed * dt * (running ? 2.6f : 3.1f) * (1.08f - 0.2f * Heft(me.Weapon));
            lag = Vector2.Lerp(lag, new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")), dt * 8f);

            // Con el arma al hombro, el alza queda delante del ojo; de cadera, abajo a la derecha.
            Vector3 hip = new Vector3(0.14f, -0.16f, 0.24f);
            // La pistola es corta y se sostiene con los brazos más adelantados.
            bool pistol = g.Model == Gunsmith.Pistol;
            // Las armas del catálogo van a su tamaño real: algo más lejos, para que se vea también la mano del gatillo.
            if (grip != null) hip = new Vector3(0.15f, -0.18f, 0.3f);
            if (pistol) hip = new Vector3(0.16f, -0.2f, 0.34f);
            float shoulderDepth = pistol ? 0.4f : Mathf.Max(0.2f, 0.25f - g.Sight.z);
            Vector3 shoulder = new Vector3(-g.Sight.x, -g.Sight.y, shoulderDepth);
            Vector3 sprint = pistol ? new Vector3(0.12f, -0.25f, 0.3f) : new Vector3(0.1f, -0.22f, 0.2f);
            Vector3 rest = Vector3.Lerp(Vector3.Lerp(hip, shoulder, Ease(aimBlend)), sprint, Ease(runBlend));
            // Montada, el arma está delante, centrada y baja: se mira por encima, y al apuntar, por el alza.
            if (me.Weapon.Emplaced) rest = Vector3.Lerp(new Vector3(-g.Sight.x, -g.Sight.y - 0.11f, 0.55f), shoulder, Ease(aimBlend));
            else if (reload >= 0f) rest = Vector3.Lerp(rest, pistol ? new Vector3(0.03f, -0.05f, 0.42f) : new Vector3(g.BoltAction && !g.BoxMagazine ? 0.02f : 0.05f, g.MagExit.y < -0.05f ? -0.07f : -0.13f, 0.42f), Ease(Mathf.Min(reload, 1f - reload) * 6f));
            if (me.Prone) rest += new Vector3(0f, 0.02f * (1f - Ease(aimBlend)), 0f);
            // Al lanzar, el arma y los brazos bajan y suben: baja rápido, queda abajo un instante y vuelve.
            float throwing = (Time.time - throwAt) / ThrowSeconds;
            if (throwing >= 0f && throwing < 1f) rest += new Vector3(0.04f, -0.36f * Mathf.Sin(Mathf.Clamp01(throwing) * Mathf.PI), 0.06f * Mathf.Sin(Mathf.Clamp01(throwing) * Mathf.PI));
            // Sacar o guardar: baja del todo a mitad del gesto y vuelve a subir con el arma nueva.
            if (drawing) rest += new Vector3(0.03f, -0.42f * Mathf.Sin(draw * Mathf.PI), 0.03f * Mathf.Sin(draw * Mathf.PI));
            offset = Vector3.Lerp(offset, rest, dt * 14f);
            bool airborne = session.Sim.Airborne(me);
            stepBlend = Mathf.MoveTowards(stepBlend, me.Speed > 0.5 && !airborne ? Mathf.Clamp01((float)me.Speed / 2.5f) : 0f, dt * 5f);
            // Caer tras un salto y cambiar de postura mueven los brazos: antes el arma iba clavada a la vista.
            int stance = me.Prone ? 2 : me.Crouched ? 1 : 0;
            if (wasAirborne && !airborne) dipVel -= 0.9f;
            else if (!wasAirborne && airborne) dipVel += 0.35f;
            if (stance != lastStance) dipVel -= stance > lastStance ? 0.35f : -0.25f;
            wasAirborne = airborne;
            lastStance = stance;
            for (float left = dt; left > 0f; left -= 0.008f)
            {
                float h = Mathf.Min(0.008f, left);
                dipVel += (-120f * dip - 15f * dipVel) * h;
                dip += dipVel * h;
            }
            crowd = Mathf.MoveTowards(crowd, WallAhead(me, g), dt * 5f);
            float step = stepBlend * Mathf.Lerp(0.35f, 1f, Prefs.HeadBob);
            float amount = (aiming ? 0.15f : running ? 1.6f : 1f) * (0.85f + 0.5f * Heft(me.Weapon));
            Vector3 bob = new Vector3(Mathf.Sin(sway) * 0.012f, -Mathf.Abs(Mathf.Cos(sway)) * 0.01f, 0f) * amount * step;
            // Respiración: un vaivén muy leve que el apuntado reduce.
            float breath = Mathf.Sin(Time.time * 1.6f) * (aiming ? 0.0012f : 0.004f);
            float tucked = Ease(crowd) * (1f - 0.6f * Ease(aimBlend));
            holder.localPosition = offset + bob + new Vector3(0f, dip * (aiming ? 0.35f : 1f) - tucked * 0.05f, -tucked * 0.16f) + new Vector3(-lag.x * 0.006f + kickSide * kick * 0.004f,
                -lag.y * 0.006f + breath + kick * 0.006f, -kick * (aiming ? 0.045f : 0.07f));
            Vector3 runTurn = new Vector3(14f, -38f, 22f) * Ease(runBlend);
            Vector3 hipTurn = new Vector3(0f, -2.5f, 0f) * (1f - aimBlend);
            // Al accionar el cerrojo, la palanca o la corredera, el arma se ladea y cabecea; con la mira al ojo, mucho menos.
            Vector3 workTurn = new Vector3(-3.5f, 1.5f, 9f) * (g.Working * (aiming ? 0.35f : 1f));
            turn = Vector3.Lerp(turn, runTurn + hipTurn + tilt + workTurn, dt * 14f);
            holder.localRotation = Quaternion.Euler(turn.x - tucked * 24f - dip * 60f - kick * (aiming ? 3f : 6f) - climb * (aiming ? 0.6f : 1.2f) + lag.y * 1.5f,
                turn.y + kickSide * kick * 2f - lag.x * 1.5f, turn.z + lag.x * 2f + kickSide * kick * kickWeight * 1.5f);
            gunMount.localPosition = Vector3.zero;
            gunMount.localRotation = Quaternion.identity;

            // Brazos: hombros fijos respecto al ojo; las manos donde dice la mecánica del arma.
            Transform cam = rig.CameraTransform;
            // Al apuntar, los codos caen: el antebrazo sube desde abajo y no llena la vista bajo la mira.
            float low = Ease(aimBlend) * 0.09f;
            Vector3 shoulderR = cam.position + cam.rotation * new Vector3(0.2f, -0.3f - low, -0.06f + low * 0.7f);
            Vector3 shoulderL = cam.position + cam.rotation * new Vector3(-0.18f, -0.29f - (pistol ? low : 0f), 0.05f);
            Quaternion gunTurn = gunMount.rotation;
            Vector3 gunAt = gunMount.position;
            // En los subfusiles, al apuntar se sujeta el guardamanos por debajo y por delante
            // del cargador lateral. La palma sigue el arma en vez de girar hacia el alza con el codo.
            float supportGrip = grip == null && reload < 0f && (g.Model == Gunsmith.Naranjero || g.Model == Gunsmith.Mp28)
                ? Ease(aimBlend) : 0f;
            if (supportGrip > 0f)
                // Revisión 4: más abajo y menos girada. Antes el pulgar asomaba a la altura del alza y
                // tapaba la mira; ahora la parte más alta de la mano queda unos 5 cm por debajo de la línea de mira.
                handL = Vector3.Lerp(handL, new Vector3(-0.035f, -0.065f, 0.14f), supportGrip);
            // F03-040: con el arma encarada, ninguna mano tapa la línea de mira.
            // Las armas del catálogo ya llevan las manos en su sitio, comprobadas por debajo de la línea de mira.
            if (grip != null)
            {
                Grip(handR, handL, gunAt, gunTurn, shoulderR, shoulderL, cam);
                Flash();
                return;
            }
            handR = ClearOfSight(g, handR, shoulderDepth, Ease(aimBlend));
            handL = ClearOfSight(g, handL, shoulderDepth, Ease(aimBlend));
            Pose(right, shoulderR, gunAt + gunTurn * handR, cam.rotation * new Vector3(0.7f, -1f, -0.2f), cam);
            Pose(left, shoulderL, gunAt + gunTurn * handL, cam.rotation * new Vector3(-0.5f, -1f, -0.1f), cam);
            if (supportGrip > 0f)
                left.Hand.rotation = Quaternion.Slerp(left.Hand.rotation, gunTurn * Quaternion.Euler(0f, 0f, 8f), supportGrip);
            Flash();
        }

        /// <summary>
        /// Cuánto hay que recoger el arma por la pared o la jamba de delante: 0 con sitio para todo el cañón, 1 pegado.
        /// Es solo imagen; el disparo sigue saliendo del ojo.
        /// </summary>
        private float WallAhead(Soldier me, GunModel g)
        {
            if (me.Weapon.Emplaced) return 0f;
            float need = 0.35f + Mathf.Clamp(g.Muzzle.z, 0.1f, 0.9f);
            World world = session.Sim.World;
            for (float d = 0.3f; d < need; d += 0.1f)
            {
                Obstacle o = world.Blocking(me.X + me.LookX * d, me.Y + me.LookY * d);
                if (o != null && o.Tall) return Mathf.Clamp01((need - d) / 0.55f);
            }
            return 0f;
        }

        private void Flash()
        {
            bool lit = Time.time < flashUntil;
            if (flash.gameObject.activeSelf != lit) flash.gameObject.SetActive(lit);
        }

        /// <summary>
        /// Manos sobre un arma del catálogo. Cada una va girada con el arma, no con el antebrazo, para que los dedos
        /// la rodeen; el antebrazo llega a la muñeca. Al soltarla para recargar, la izquierda sigue al brazo.
        /// </summary>
        private void Grip(Vector3 handR, Vector3 handL, Vector3 gunAt, Quaternion gunTurn, Vector3 shoulderR, Vector3 shoulderL, Transform cam)
        {
            Quaternion tilt = Quaternion.Euler(ManoAgarre.Inclinacion(grip.Agarre), 0f, 0f);
            Vector3 poleR = cam.rotation * new Vector3(0.7f, -1f, -0.2f), atR = gunAt + gunTurn * handR;
            // Fuera de la empuñadura, la derecha coge la bola del cerrojo con los dedos.
            bool suelta = (handR - skinned.RightHand).magnitude > 0.035f && !skinned.Lever;
            if (right.Pinch.gameObject.activeSelf != suelta)
            {
                right.Pinch.gameObject.SetActive(suelta);
                right.Fist.gameObject.SetActive(!suelta);
            }
            if (suelta)
            {
                Vector3 elbowR = Gunsmith.Elbow(shoulderR, atR, UpperLength, LowerLength + 0.05f, poleR);
                Hold(right, shoulderR, atR, Quaternion.LookRotation(atR - elbowR, cam.rotation * new Vector3(-0.35f, 1f, 0f)), new Vector3(-ManoSuave.MunecaPinza.x, ManoSuave.MunecaPinza.y, ManoSuave.MunecaPinza.z), poleR, cam);
            }
            else Hold(right, shoulderR, atR, gunTurn * tilt, ManoAgarre.MunecaPuno, poleR, cam);

            bool palm = grip.Apoyo == "palma";
            bool pistol = grip.Apoyo == "pistola";
            float scale = pistol ? ManoAgarre.EscalaApoyo : 1f;
            Vector3 mirrored = new Vector3(-ManoAgarre.MunecaPuno.x, ManoAgarre.MunecaPuno.y, ManoAgarre.MunecaPuno.z) * scale;
            Vector3 at = gunAt + gunTurn * handL;
            float away = Ease(((handL - skinned.LeftHand).magnitude - 0.03f) / 0.1f);
            Quaternion held = pistol ? gunTurn * tilt : gunTurn;
            Quaternion loose = Quaternion.LookRotation(at - shoulderL, cam.rotation * Vector3.up);
            // Al coger munición, la palma abierta se cierra sobre ella.
            bool cogida = skinned.LeftBusy && away > 0.35f;
            if (cogida != manoCogida)
            {
                manoCogida = cogida;
                left.Palm.gameObject.SetActive(!cogida && palm);
                left.Fist.gameObject.SetActive(!cogida && !palm);
                left.Pinch.gameObject.SetActive(cogida);
            }
            Vector3 pole = cam.rotation * new Vector3(-0.5f, -1f, -0.1f);
            // Suelta del arma, la mano sigue al antebrazo: la muñeca nunca se parte.
            Vector3 elbow = Gunsmith.Elbow(shoulderL, at, UpperLength, LowerLength + 0.05f, pole);
            loose = Quaternion.LookRotation(at - elbow, cam.rotation * new Vector3(0.35f, 1f, 0f));
            if (cogida)
            {
                Hold(left, shoulderL, at, loose, ManoSuave.MunecaPinza, pole, cam);
                return;
            }
            Vector3 wrist = palm ? ManoAgarre.MunecaPalma : mirrored;
            Hold(left, shoulderL, at, Quaternion.Slerp(held, loose * Quaternion.Inverse(Quaternion.LookRotation(-wrist, Vector3.up)), away), wrist, pole, cam);
        }

        private bool manoCogida;

        private static void Hold(Arm a, Vector3 shoulder, Vector3 hand, Quaternion facing, Vector3 wrist, Vector3 pole, Transform cam)
        {
            Pose(a, shoulder, hand + facing * wrist, pole, cam);
            a.Hand.position = hand;
            a.Hand.rotation = facing;
        }

        /// <summary>Elige la mano de cada brazo: cerrada sobre el arma del catálogo, o la plana con el arma de cubos.</summary>
        private void DressHands()
        {
            bool closed = grip != null;
            bool palm = closed && grip.Apoyo == "palma";
            right.Flat.SetActive(!closed);
            right.Fist.gameObject.SetActive(closed);
            left.Flat.SetActive(!closed);
            left.Fist.gameObject.SetActive(closed && !palm);
            left.Palm.gameObject.SetActive(palm);
            manoCogida = false;
            left.Pinch.gameObject.SetActive(false);
            right.Pinch.gameObject.SetActive(false);
            if (!closed) return;
            left.Fist.localScale = Vector3.one * (grip.Apoyo == "pistola" ? ManoAgarre.EscalaApoyo : 1f);
            ManoAgarre.Indice(right.Finger, skinned.RightHand, Quaternion.Euler(ManoAgarre.Inclinacion(grip.Agarre), 0f, 0f));
        }

        /// <summary>
        /// Cambia el arma de cubos por la malla de Blender que los demás ven en la mano del soldado, a su tamaño real y
        /// con sus propias miras, manos, boca y piezas móviles (catalogo_puntos_armas.txt). Sin catálogo o con
        /// «Soldados animados» apagado, queda la de siempre.
        /// </summary>
        private void Skin(Soldier me, GunModel g)
        {
            // Sin catálogo, el arma de cubos también enseña sus cartuchos.
            if (!g.Stocked && !me.Weapon.NeedsDeploy && !me.Weapon.Flame) Gunsmith.Municiona(g, view, me.Weapon.Pellets > 1, g.FixedMagazine);
            GaleriaCatalogo.Arma a = FiguraAnimada.Disponible ? FiguraAnimada.MallaEnMano(me) : null;
            if (a != null && (a.Puntos == null || !a.Puntos.Alza.HasValue || !a.Puntos.Derecha.HasValue || !a.Puntos.Izquierda.HasValue || !a.Puntos.Boca.HasValue)) a = null;
            string key = a != null ? a.Clave : null;
            if (key == skinKey && skinGun == g.Model) return;
            if (skinned != null) skinned.Root.SetActive(false);
            if (skinGun >= 0) SetGunVisible(guns[skinGun], true);
            skinKey = key;
            skinGun = g.Model;
            skinned = null;
            grip = null;
            if (a != null && !skins.TryGetValue(key, out skinned))
            {
                skinned = Build(a, g);
                if (skinned != null) Gunsmith.Municiona(skinned, view, me.Weapon.Pellets > 1 || a.Clave.StartsWith("escopeta") && a.Clave != "escopeta_palanca",
                    skinned.FixedMagazine && a.Puntos.Carga.HasValue && a.Clave != "lanzallamas");
                skins[key] = skinned;
            }
            if (skinned != null)
            {
                grip = a.Puntos;
                skinned.Root.transform.SetParent(g.Root.transform, false);
                skinned.Root.SetActive(true);
                SetGunVisible(g, false);
            }
            DressHands();
        }

        private static GunModel Build(GaleriaCatalogo.Arma a, GunModel own)
        {
            GameObject prefab = Resources.Load<GameObject>("Galeria/Armas/" + a.Clave);
            if (prefab == null) return null;
            GaleriaCatalogo.Puntos p = a.Puntos;
            GunModel g = new GunModel();
            g.Model = own.Model;
            g.Skinned = true;
            g.Root = new GameObject("Malla " + a.Clave);
            // Blender: cañón hacia -Y y arriba +Z. Se gira para que el cañón mire a +Z, como el arma propia.
            Transform inner = Turned(g.Root.transform, Vector3.zero);
            GameObject m = GaleriaMuneco.Colgar(prefab, inner);
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            g.Sight = p.Alza.Value;
            g.Muzzle = p.Boca.Value;
            g.RightHand = p.Derecha.Value;
            g.LeftHand = p.Apoyo == "pistola" ? g.RightHand + ManoAgarre.ApoyoPistola : p.Izquierda.Value;
            g.Ejection = p.Vaina ?? Vector3.zero;
            g.KeepsCase = !p.Vaina.HasValue;
            g.BoltHand = p.Manilla ?? g.RightHand;
            g.MagHand = p.Carga ?? g.LeftHand;
            g.MagExit = p.Salida ?? Vector3.zero;
            g.BoltAction = p.Modo.StartsWith("cerrojo");
            g.BoxMagazine = p.Modo == "cargador" || p.Modo == "cerrojo_cargador";
            g.Lever = p.Modo == "palanca";
            g.Pump = p.Modo == "corredera";
            g.Cycles = p.Modo == "cargador";
            g.FixedMagazine = !g.BoltAction && !g.BoxMagazine;
            g.BoltHome = p.Cerrojo ?? Vector3.zero;
            g.MagHome = p.Cargador ?? Vector3.zero;
            g.Bolt = Loose(GaleriaMuneco.Buscar(m.transform, "Cerrojo"), g.Root.transform, g.BoltHome);
            g.Mag = Loose(GaleriaMuneco.Buscar(m.transform, "Cargador"), g.Root.transform, g.MagHome);
            // Con la mira telescópica encima no cabe el peine: cartucho a cartucho por el costado.
            g.SideLoad = a.Clave == "fusil_largo_visor" || a.Clave == "fusil_cerrojo_tirador" || a.Clave == "fusil_antitanque";
            if (p.Modo == "fijo" && a.Clave.StartsWith("escopeta") && a.Clave != "escopeta_joroba") Bascula(g);
            g.RoundScale = a.Clave == "fusil_antitanque" ? 1.6f : own.Model == Gunsmith.Pistol ? 0.42f : 1f;
            return g;
        }

        /// <summary>Charnela de las escopetas basculantes, en los ejes del arma.</summary>
        internal static readonly Vector3 Charnela = new Vector3(0f, -0.012f, 0.058f);

        private static void Bascula(GunModel g)
        {
            Transform raiz = g.Root.transform;
            g.Barrels = SeparaCanones(raiz, raiz.InverseTransformPoint, Charnela);
            if (g.Barrels != null) g.MagHand = new Vector3(0f, 0.035f, 0.03f);
        }

        /// <summary>Lo fijo y lo que bascula de cada malla ya partida: sirve para todos los que llevan esa escopeta.</summary>
        private static readonly Dictionary<Mesh, Mesh[]> partidas = new Dictionary<Mesh, Mesh[]>();

        /// <summary>
        /// La malla viene de una pieza: se separan los cañones y el guardamanos (los trozos sueltos que quedan por
        /// delante de la charnela) y se cuelgan de un eje para poder abrirla. La usan la primera y la tercera persona.
        /// </summary>
        /// <param name="enArma">De un punto del mundo a los ejes del arma (z hacia la boca, y arriba).</param>
        /// <param name="charnela">La charnela en los ejes de <paramref name="raiz"/>.</param>
        internal static Transform SeparaCanones(Transform raiz, System.Func<Vector3, Vector3> enArma, Vector3 charnela)
        {
            Transform axis = null;
            foreach (MeshFilter f in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh[] dos = Partida(f.sharedMesh, f.transform, enArma);
                if (dos == null) continue;
                Mesh sencilla = GaleriaMuneco.Cambia(f.sharedMesh, true);
                Mesh[] lejos = sencilla == f.sharedMesh ? null : Partida(sencilla, f.transform, enArma);
                if (lejos != null) { GaleriaMuneco.Empareja(dos[0], lejos[0]); GaleriaMuneco.Empareja(dos[1], lejos[1]); }
                if (axis == null)
                {
                    axis = new GameObject("Cañones").transform;
                    axis.SetParent(raiz, false);
                    axis.localPosition = charnela;
                }
                Transform copy = new GameObject("Cañones " + f.name).transform;
                copy.SetParent(f.transform.parent, false);
                copy.localPosition = f.transform.localPosition;
                copy.localRotation = f.transform.localRotation;
                copy.localScale = f.transform.localScale;
                copy.gameObject.AddComponent<MeshFilter>().sharedMesh = dos[1];
                MeshRenderer own = f.GetComponent<MeshRenderer>(), made = copy.gameObject.AddComponent<MeshRenderer>();
                made.sharedMaterials = own.sharedMaterials;
                made.shadowCastingMode = own.shadowCastingMode;
                made.receiveShadows = own.receiveShadows;
                copy.SetParent(axis, true);
                f.sharedMesh = dos[0];
            }
            return axis;
        }

        /// <summary>Lo que se queda y lo que bascula; null si no se puede leer o no hay nada que separar.</summary>
        private static Mesh[] Partida(Mesh m, Transform donde, System.Func<Vector3, Vector3> enArma)
        {
            if (m == null || !m.isReadable) return null;
            Mesh[] dos;
            if (partidas.TryGetValue(m, out dos) && (dos == null || dos[0] != null)) return dos;
            Vector3[] v = m.vertices;
            int[] group = new int[v.Length];
            Dictionary<Vector3Int, int> same = new Dictionary<Vector3Int, int>();
            Vector3[] at = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                at[i] = enArma(donde.TransformPoint(v[i]));
                // A un kilómetro del origen la posición de mundo pierde décimas de milímetro: se suelda por la de la malla.
                Vector3Int k = Vector3Int.RoundToInt(v[i] * 20000f);
                int first;
                if (same.TryGetValue(k, out first)) group[i] = first;
                else { same[k] = i; group[i] = i; }
            }
            int[][] sub = new int[m.subMeshCount][];
            for (int s = 0; s < sub.Length; s++)
            {
                sub[s] = m.GetTriangles(s);
                for (int i = 0; i + 2 < sub[s].Length; i += 3)
                {
                    Join(group, sub[s][i], sub[s][i + 1]);
                    Join(group, sub[s][i], sub[s][i + 2]);
                }
            }
            float[] low = new float[v.Length], high = new float[v.Length];
            for (int i = 0; i < v.Length; i++) { low[i] = 1e9f; high[i] = -1e9f; }
            for (int i = 0; i < v.Length; i++)
            {
                int r = Head(group, i);
                low[r] = Mathf.Min(low[r], at[i].z);
                high[r] = Mathf.Max(high[r], at[i].z);
            }
            Mesh stay = Instantiate(m), swing = Instantiate(m);
            int moved = 0;
            for (int s = 0; s < sub.Length; s++)
            {
                List<int> a = new List<int>(), b = new List<int>();
                for (int i = 0; i + 2 < sub[s].Length; i += 3)
                {
                    int r = Head(group, sub[s][i]);
                    bool front = low[r] > -0.005f && (low[r] + high[r]) * 0.5f > Charnela.z + 0.03f;
                    List<int> to = front ? b : a;
                    to.Add(sub[s][i]);
                    to.Add(sub[s][i + 1]);
                    to.Add(sub[s][i + 2]);
                }
                stay.SetTriangles(a, s);
                swing.SetTriangles(b, s);
                moved += b.Count;
            }
            return partidas[m] = moved == 0 ? null : new[] { stay, swing };
        }

        private static int Head(int[] group, int i)
        {
            while (group[i] != i) i = group[i] = group[group[i]];
            return i;
        }

        private static void Join(int[] group, int a, int b)
        {
            a = Head(group, a);
            b = Head(group, b);
            if (a != b) group[Mathf.Max(a, b)] = Mathf.Min(a, b);
        }

        private static Transform Turned(Transform parent, Vector3 at)
        {
            Transform t = new GameObject("Giro").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            return t;
        }

        /// <summary>Suelta una pieza móvil de la malla y la cuelga de su eje, para que gire y corra sobre él.</summary>
        private static Transform Loose(Transform piece, Transform root, Vector3 pivot)
        {
            if (piece == null) return null;
            Transform axis = new GameObject("Eje " + piece.name).transform;
            axis.SetParent(root, false);
            axis.localPosition = pivot;
            piece.SetParent(Turned(axis, -pivot), false);
            piece.localPosition = Vector3.zero;
            piece.localRotation = Quaternion.identity;
            piece.localScale = Vector3.one;
            return axis;
        }

        private void SetGunVisible(GunModel g, bool visible)
        {
            foreach (Renderer r in g.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(flash)) continue;
                bool isSkin = false;
                foreach (GunModel s in skins.Values) if (s != null && r.transform.IsChildOf(s.Root.transform)) { isSkin = true; break; }
                if (!isSkin) r.enabled = visible;
            }
        }

        /// <summary>Peso aparente, de 0 (pistola) a 1 (fusil pesado, ametralladoras de cinta): cambia encare, retroceso y balanceo.</summary>
        private static float Heft(Weapon w)
        {
            if (w.Sidearm) return 0f;
            float heft = 0.3f + 0.12f * Mathf.Clamp((float)w.KickUp - 2.5f, 0f, 3f);
            if (w.Automatic()) heft = w.Name.Contains("Subfusil") ? 0.25f : 0.7f;
            if (w.Rounds >= 50) heft += 0.2f;
            if (w.Name.Contains("Carabina") || w.Name.Contains("recortada")) heft -= 0.12f;
            if (w.Name.Contains("pesado") || w.Flame || w.NeedsDeploy) heft = 1f;
            return Mathf.Clamp01(heft);
        }

        private static float AimSpeed(int model)
        {
            if (model == Gunsmith.Pistol) return 9f;
            if (model == Gunsmith.Shotgun || model == Gunsmith.Degtyarev || model == Gunsmith.Zb26) return 5f;
            if (model == Gunsmith.Naranjero || model == Gunsmith.Mp28 || model == Gunsmith.LeverCarbine) return 7.5f;
            return 6.5f;
        }

        /// <summary>
        /// Baja una mano (coordenadas del arma) que quede delante del ojo y dentro de un cono de 5 grados bajo la
        /// línea de mira, más el grosor de la mano. El ojo está en (Sight.x, Sight.y, -shoulderDepth).
        /// </summary>
        private static Vector3 ClearOfSight(GunModel g, Vector3 hand, float shoulderDepth, float weight)
        {
            if (weight <= 0f) return hand;
            float depth = hand.z + shoulderDepth;
            if (depth < 0.05f) return hand;
            float cone = 0.0875f * depth; // tan(5°)
            if (Mathf.Abs(hand.x - g.Sight.x) > cone + 0.05f) return hand;
            float top = g.Sight.y - cone - 0.03f;
            if (hand.y <= top) return hand;
            return new Vector3(hand.x, Mathf.Lerp(hand.y, top, weight), hand.z);
        }

        private static void Pose(Arm a, Vector3 shoulder, Vector3 hand, Vector3 pole, Transform cam)
        {
            Vector3 elbow = Gunsmith.Elbow(shoulder, hand, UpperLength, LowerLength, pole);
            Vector3 up = cam.rotation * Vector3.up;
            a.Upper.position = shoulder;
            a.Upper.rotation = Quaternion.LookRotation(elbow - shoulder, up);
            a.Lower.position = elbow;
            a.Lower.rotation = Quaternion.LookRotation(hand - elbow, up);
            a.Hand.position = hand - (hand - elbow).normalized * 0.03f;
            a.Hand.rotation = a.Lower.rotation;
        }

        private void UpdateCasings()
        {
            float dt = Time.deltaTime;
            for (int i = casings.Count - 1; i >= 0; i--)
            {
                Casing c = casings[i];
                if (!c.Item.gameObject.activeSelf)
                {
                    if (Time.time < c.Until) continue;
                    if (shown < 0)
                    {
                        Destroy(c.Item.gameObject);
                        casings.RemoveAt(i);
                        continue;
                    }
                    c.Item.gameObject.SetActive(true);
                    c.Item.position = gunMount.position + gunMount.rotation * Shown.Ejection;
                    c.Velocity = rig.CameraTransform.rotation * c.Velocity;
                    c.Until = Time.time + 0.7f;
                }
                c.Velocity += Vector3.up * (-9.8f * dt);
                c.Item.position += c.Velocity * dt;
                c.Item.rotation = Quaternion.Euler(Time.time * 900f, Time.time * 400f, 0f);
                if (Time.time < c.Until) continue;
                Destroy(c.Item.gameObject);
                casings.RemoveAt(i);
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
