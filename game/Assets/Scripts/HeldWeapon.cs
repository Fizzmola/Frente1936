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
    public sealed class HeldWeapon : MonoBehaviour
    {
        private sealed class Arm
        {
            public Transform Upper;
            public Transform Lower;
            public Transform Hand;
            public Renderer[] Sleeve;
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
        private readonly Dictionary<string, GameObject> skins = new Dictionary<string, GameObject>();
        private string skinKey;
        private int skinGun = -1;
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
        private float sway;
        private Vector2 lag;
        private Vector3 offset;
        private Vector3 turn;
        private float aimBlend;
        private float runBlend;
        private float lastShotSeen = -1f;
        private int shotsSeen;
        private float throwAt = -10f;
        private const float ThrowSeconds = 0.5f;

        /// <summary>P2-05: el arma en primera persona está a la vista y dibuja su propio fogonazo.</summary>
        public bool Visible { get { return holder != null && holder.gameObject.activeSelf; } }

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
            Transform u = Piece(Shapes.Limb, a.Upper, Vector3.zero, new Vector3(0.105f, 0.1f, UpperLength + 0.03f), cloth);
            a.Lower = new GameObject("Antebrazo").transform;
            a.Lower.SetParent(holder, false);
            Transform l = Piece(Shapes.Limb, a.Lower, Vector3.zero, new Vector3(0.09f, 0.085f, LowerLength - 0.04f), cloth);
            Transform cuff = Piece(Shapes.Limb, a.Lower, new Vector3(0f, 0f, LowerLength - 0.07f), new Vector3(0.075f, 0.07f, 0.06f), skin);
            a.Hand = new GameObject("Mano").transform;
            a.Hand.SetParent(holder, false);
            Piece(Shapes.Cube, a.Hand, new Vector3(0f, 0f, 0.035f), new Vector3(0.082f, 0.034f, 0.085f), skin);
            Piece(Shapes.Cube, a.Hand, new Vector3(0f, -0.022f, 0.085f), new Vector3(0.078f, 0.04f, 0.03f), skin).localRotation = Quaternion.Euler(35f, 0f, 0f);
            Piece(Shapes.Cube, a.Hand, new Vector3(0.042f, 0.012f, 0.05f), new Vector3(0.024f, 0.024f, 0.06f), skin).localRotation = Quaternion.Euler(0f, -25f, 0f);
            a.Sleeve = new[] { u.GetComponent<Renderer>(), l.GetComponent<Renderer>() };
            cuff.name = "Muñeca";
            return a;
        }

        private void OnEvent(GameEvent e)
        {
            if (e.Type == GameEvent.GrenadeThrown && e.A == rig.Subject()) throwAt = Time.time;
            if (e.Type != GameEvent.Shot || e.A != rig.Subject()) return;
            // F03-036: la patada visible sigue a la del arma: fuerte en el cerrojo, corta en la ráfaga.
            Weapon gun = session.Sim != null && e.A >= 0 && e.A < session.Sim.Soldiers.Length ? session.Sim.Soldiers[e.A].Weapon : null;
            kick = gun == null ? 1f : Mathf.Clamp((float)gun.KickUp / 2.2f, 0.35f, 1.6f);
            kickSide = (e.Tick % 5 - 2) * 0.25f;
            shotsSeen++;
            if (shown < 0) return;
            flashUntil = Time.time + 0.045f;
            flash.localPosition = guns[shown].Muzzle + new Vector3(0f, 0f, 0.05f);
            flash.localRotation = Quaternion.Euler(0f, 0f, e.Tick * 47f % 360f);
            // P2-13: la vaina sale al abrirse la acción: cerrojo a 0,5 s; palanca y corredera a 0,35 s.
            GunModel g = guns[shown];
            Eject(g.BoltAction ? 0.5f : g.Lever || g.Pump ? 0.35f : 0.03f);
        }

        /// <summary>Vaina de latón que sale despedida a la derecha; en los fusiles, al abrir el cerrojo.</summary>
        private void Eject(float delay)
        {
            if (casings.Count > 12) return;
            Transform c = Piece(Shapes.Hex, holder, Vector3.zero, new Vector3(0.011f, 0.05f, 0.011f), view.GunMaterial(3, 0));
            c.gameObject.SetActive(false);
            casings.Add(new Casing { Item = c, Velocity = new Vector3(1.6f, 1.4f, -0.3f), Until = Time.time + delay });
        }

        private void LateUpdate()
        {
            int subject = session.Sim == null ? -1 : rig.Subject();
            Soldier me = subject >= 0 ? session.Sim.Soldiers[subject] : null;
            bool show = me != null && me.Alive && me.Riding < 0 && !session.InMenu && !session.AwaitingDeploy
                && rig.Mode == ViewMode.FirstPerson && !rig.ScopeActive && !rig.BinocularsActive;
            if (holder.gameObject.activeSelf != show) holder.gameObject.SetActive(show);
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
                Material sleeve = view.Paint(outfit.Jacket);
                Material skin = view.Paint(outfit.Skin);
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
            GunModel g = guns[shown];
            Skin(me, g);
            float now = session.Sim.Tick + session.Blend;
            float reload = me.ReloadUntil > 0 ? Mathf.Clamp01(1f - (me.ReloadUntil - now) / me.Weapon.ReloadTicks) : -1f;
            float sinceShot = (now - me.LastShotTick) / Simulation.TicksPerSecond;
            Vector3 handR;
            Vector3 handL;
            Vector3 tilt;
            Gunsmith.Work(g, reload, sinceShot, me.Prone, out handR, out handL, out tilt);

            float dt = Time.deltaTime;
            bool aiming = rig.Aiming && reload < 0f;
            bool running = me.Speed > 4.2 && !aiming;
            // F03-040: encarar depende del peso del arma (pistola 0,11 s; fusil 0,15 s; escopeta y ametrallador 0,2 s).
            aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, dt * AimSpeed(g.Model));
            runBlend = Mathf.MoveTowards(runBlend, running ? 1f : 0f, dt * 5f);
            kick = Mathf.Lerp(kick, 0f, dt * 10f);
            sway += (float)me.Speed * dt * (running ? 2.6f : 3.1f);
            lag = Vector2.Lerp(lag, new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")), dt * 8f);

            // Con el arma al hombro, el alza queda delante del ojo; de cadera, abajo a la derecha.
            Vector3 hip = new Vector3(0.14f, -0.16f, 0.24f);
            // La pistola es corta y se sostiene con los brazos más adelantados.
            bool pistol = g.Model == Gunsmith.Pistol;
            if (pistol) hip = new Vector3(0.16f, -0.2f, 0.34f);
            float shoulderDepth = pistol ? 0.4f : Mathf.Max(0.13f, 0.18f - g.Sight.z);
            Vector3 shoulder = new Vector3(-g.Sight.x, -g.Sight.y, shoulderDepth);
            Vector3 sprint = pistol ? new Vector3(0.12f, -0.25f, 0.3f) : new Vector3(0.1f, -0.22f, 0.2f);
            Vector3 rest = Vector3.Lerp(Vector3.Lerp(hip, shoulder, Ease(aimBlend)), sprint, Ease(runBlend));
            if (reload >= 0f) rest = Vector3.Lerp(rest, new Vector3(0.06f, -0.2f, 0.26f), Ease(Mathf.Min(reload, 1f - reload) * 6f));
            if (me.Prone) rest += new Vector3(0f, 0.02f * (1f - Ease(aimBlend)), 0f);
            // Al lanzar, el arma y los brazos bajan y suben: baja rápido, queda abajo un instante y vuelve.
            float throwing = (Time.time - throwAt) / ThrowSeconds;
            if (throwing >= 0f && throwing < 1f) rest += new Vector3(0.04f, -0.36f * Mathf.Sin(Mathf.Clamp01(throwing) * Mathf.PI), 0.06f * Mathf.Sin(Mathf.Clamp01(throwing) * Mathf.PI));
            // Sacar o guardar: baja del todo a mitad del gesto y vuelve a subir con el arma nueva.
            if (drawing) rest += new Vector3(0.03f, -0.42f * Mathf.Sin(draw * Mathf.PI), 0.03f * Mathf.Sin(draw * Mathf.PI));
            offset = Vector3.Lerp(offset, rest, dt * 14f);
            float step = me.Speed > 0.5 ? 1f : 0f;
            float amount = aiming ? 0.15f : running ? 1.6f : 1f;
            Vector3 bob = new Vector3(Mathf.Sin(sway) * 0.012f, -Mathf.Abs(Mathf.Cos(sway)) * 0.01f, 0f) * amount * step;
            // Respiración: un vaivén muy leve que el apuntado reduce.
            float breath = Mathf.Sin(Time.time * 1.6f) * (aiming ? 0.0012f : 0.004f);
            holder.localPosition = offset + bob + new Vector3(-lag.x * 0.006f, -lag.y * 0.006f + breath, -kick * (aiming ? 0.045f : 0.07f));
            Vector3 runTurn = new Vector3(14f, -38f, 22f) * Ease(runBlend);
            Vector3 hipTurn = new Vector3(0f, -2.5f, 0f) * (1f - aimBlend);
            turn = Vector3.Lerp(turn, runTurn + hipTurn + tilt, dt * 12f);
            holder.localRotation = Quaternion.Euler(turn.x - kick * (aiming ? 3f : 6f) + lag.y * 1.5f, turn.y + kickSide * kick * 2f - lag.x * 1.5f, turn.z + lag.x * 2f);
            gunMount.localPosition = Vector3.zero;
            gunMount.localRotation = Quaternion.identity;

            // Brazos: hombros fijos respecto al ojo; las manos donde dice la mecánica del arma.
            Transform cam = rig.CameraTransform;
            Vector3 shoulderR = cam.position + cam.rotation * new Vector3(0.2f, -0.3f, -0.06f);
            Vector3 shoulderL = cam.position + cam.rotation * new Vector3(-0.18f, -0.29f, 0.05f);
            Quaternion gunTurn = gunMount.rotation;
            Vector3 gunAt = gunMount.position;
            // En los subfusiles, al apuntar se sujeta el guardamanos por debajo y por delante
            // del cargador lateral. La palma sigue el arma en vez de girar hacia el alza con el codo.
            float supportGrip = reload < 0f && (g.Model == Gunsmith.Naranjero || g.Model == Gunsmith.Mp28)
                ? Ease(aimBlend) : 0f;
            if (supportGrip > 0f)
                // Revisión 4: más abajo y menos girada. Antes el pulgar asomaba a la altura del alza y
                // tapaba la mira; ahora la parte más alta de la mano queda unos 5 cm por debajo de la línea de mira.
                handL = Vector3.Lerp(handL, new Vector3(-0.035f, -0.065f, 0.14f), supportGrip);
            // F03-040: con el arma encarada, ninguna mano tapa la línea de mira.
            handR = ClearOfSight(g, handR, shoulderDepth, Ease(aimBlend));
            handL = ClearOfSight(g, handL, shoulderDepth, Ease(aimBlend));
            Pose(right, shoulderR, gunAt + gunTurn * handR, cam.rotation * new Vector3(0.7f, -1f, -0.2f), cam);
            Pose(left, shoulderL, gunAt + gunTurn * handL, cam.rotation * new Vector3(-0.5f, -1f, -0.1f), cam);
            if (supportGrip > 0f)
                left.Hand.rotation = Quaternion.Slerp(left.Hand.rotation, gunTurn * Quaternion.Euler(0f, 0f, 8f), supportGrip);

            bool lit = Time.time < flashUntil;
            if (flash.gameObject.activeSelf != lit) flash.gameObject.SetActive(lit);
        }

        /// <summary>
        /// Pone encima del arma propia la malla de Blender que los demás ven en la mano del soldado y oculta la de
        /// cubos. Se conservan las manos, el alza y la boca del arma propia; la malla se escala a su largo y se
        /// alinea por la boca y por arriba. Sin catálogo o con «Soldados animados» apagado, queda la de siempre.
        /// </summary>
        private void Skin(Soldier me, GunModel g)
        {
            GaleriaCatalogo.Arma a = FiguraAnimada.Disponible ? FiguraAnimada.MallaEnMano(me) : null;
            string key = a != null ? a.Clave : null;
            if (key == skinKey && skinGun == g.Model) return;
            if (skinKey != null && skins.ContainsKey(skinKey)) skins[skinKey].SetActive(false);
            if (skinGun >= 0) SetGunVisible(guns[skinGun], true);
            skinKey = key;
            skinGun = g.Model;
            if (key == null) return;
            GameObject skin;
            if (!skins.TryGetValue(key, out skin))
            {
                skin = Build(key, g);
                skins[key] = skin;
            }
            if (skin == null) return;
            skin.transform.SetParent(g.Root.transform, false);
            Fit(skin.transform, g);
            skin.SetActive(true);
            SetGunVisible(g, false);
        }

        private static GameObject Build(string key, GunModel g)
        {
            GameObject prefab = Resources.Load<GameObject>("Galeria/Armas/" + key);
            if (prefab == null) return null;
            GameObject holderGo = new GameObject("Malla " + key);
            // Blender: cañón hacia -Y y arriba +Z. Se gira para que el cañón mire a +Z, como el arma propia.
            GameObject inner = new GameObject("Giro");
            inner.transform.SetParent(holderGo.transform, false);
            inner.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            GameObject m = GaleriaMuneco.Colgar(prefab, inner.transform);
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return holderGo;
        }

        /// <summary>Escala y coloca la malla para que su boca y su lomo coincidan con los del arma propia.</summary>
        private static void Fit(Transform skin, GunModel g)
        {
            skin.localPosition = Vector3.zero;
            skin.localRotation = Quaternion.identity;
            skin.localScale = Vector3.one;
            Bounds mine = LocalBounds(g.Root.transform, g.Root.transform, skin);
            Bounds theirs = LocalBounds(skin, g.Root.transform, null);
            if (theirs.size.z <= 0.001f || mine.size.z <= 0.001f) return;
            float k = mine.size.z / theirs.size.z;
            skin.localScale = Vector3.one * k;
            // Tras escalar: la boca (z máxima) en la boca del arma propia y el lomo a la altura de su alza.
            float muzzleZ = g.Muzzle.z;
            float topY = Mathf.Min(mine.max.y, g.Sight.y);
            skin.localPosition = new Vector3(-theirs.center.x * k, topY - theirs.max.y * k, muzzleZ - theirs.max.z * k);
        }

        /// <summary>Caja de las mallas bajo «root», en coordenadas de «space». «skip» se deja fuera.</summary>
        private static Bounds LocalBounds(Transform root, Transform space, Transform skip)
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (skip != null && f.transform.IsChildOf(skip)) continue;
                if (f.sharedMesh == null) continue;
                Bounds mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 p = space.InverseTransformPoint(f.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        private void SetGunVisible(GunModel g, bool visible)
        {
            foreach (Renderer r in g.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(flash)) continue;
                bool isSkin = false;
                foreach (GameObject s in skins.Values) if (s != null && r.transform.IsChildOf(s.transform)) { isSkin = true; break; }
                if (!isSkin) r.enabled = visible;
            }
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
                    c.Item.position = gunMount.position + gunMount.rotation * guns[shown].Ejection;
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
