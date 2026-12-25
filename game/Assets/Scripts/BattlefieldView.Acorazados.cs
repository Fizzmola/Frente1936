using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// El tanque y el avión que se llevan: torre, cañón, hélice y planos que siguen al núcleo, la chatarra que queda al
    /// destruirlos y lo que vuela o espera en el suelo (cohetes, proyectiles, bombas, minas, paracaídas). Solo es imagen.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private static readonly Vector3 TorreEn = new Vector3(-0.22f, 1.50f, 0.32f), CanonEn = new Vector3(0f, 0.27f, 0.6f);

        private void Tanque(TruckFigure t, int bando)
        {
            t.Steered = t.Spinning = new Transform[0];
            PiezaLigera("Tanque casco", t.Root, Vector3.zero, 0, TanqueCasco);
            PiezaLigera("Tanque cadenas", t.Root, Vector3.zero, 0, TanqueCadenas);
            t.Torre = PiezaLigera("Tanque torre", t.Root, TorreEn, 0, TanqueTorre);
            t.Canon = PiezaLigera("Tanque cañón", t.Torre, CanonEn, 0, TanqueCanon);
            // Franja de identificación alrededor de la torre, para saber de un vistazo de quién es. Es del juego, no histórica.
            PiezaLigera("Tanque franja " + bando, t.Torre, Vector3.zero, 0, k =>
            {
                k.De = bando == 0 ? Bermellon : Encalado;
                k.Tubo(P(0f, 0.30f, 0f), P(0f, 0.40f, 0f), 0.708f, 0.708f, 40);
            });
        }

        private void Avion(TruckFigure t, int bando)
        {
            t.Steered = t.Spinning = new Transform[0];
            t.Posado = Pivot("Posado", t.Root, P(0f, AvionAlto, 1.07f));
            Transform c = t.Posado;
            t.Cola = AvionMorro;
            t.Posado.localRotation = Quaternion.Euler(-AvionMorro, 0f, 0f);
            PiezaLigera("Avión célula", c, Vector3.zero, 0, AvionCelula);
            PiezaLigera("Avión alas", c, Vector3.zero, 0, AvionAlas);
            PiezaLigera("Avión motor", c, Vector3.zero, 0, AvionMotor);
            PiezaLigera("Avión tren", c, Vector3.zero, 0, AvionTren);
            t.Helice = PiezaLigera("Avión hélice", c, P(0f, 0f, 1.93f), 0, AvionHelice);
            PiezaLigera("Avión franja " + bando, c, Vector3.zero, 0, k =>
            {
                k.De = bando == 0 ? Bermellon : Encalado;
                Cascara(k, 0f, 360f, 32, new[] { -2.95f, 0.243f, -0.272f, 0.415f, -2.70f, 0.29f, -0.325f, 0.455f, -2.45f, 0.325f, -0.37f, 0.482f });
            });
            t.Bombas = new Transform[VehicleModel.Plane.MaxShells];
            for (int i = 0; i < t.Bombas.Length; i++) t.Bombas[i] = PiezaLigera("Bomba", c, P((i % 2 == 0 ? 1f : -1f) * (1.05f + 0.42f * (i / 2)), -0.62f, 0.15f), 0, BombaDe);
        }

        /// <summary>Escudo, manguito, cañón y ametralladora al lado: lo que sube y baja con la puntería. Eje de giro, en el origen.</summary>
        private static void TanqueCanon(Chapista k)
        {
            float y = -CanonEn.y, z = -CanonEn.z;
            k.De = TorreVerde;
            Prisma(k, -0.36f, 0.36f, 0.56f + z, 0.06f + y, 0.78f + z, 0.08f + y, 0.80f + z, 0.44f + y, 0.56f + z, 0.48f + y);
            k.Tubo(P(0f, 0.27f + y, 0.76f + z), P(0f, 0.27f + y, 1.02f + z), 0.105f, 0.085f, 18, true);
            k.De = AceroLigero;
            k.Tubo(P(0f, 0.27f + y, 1.0f + z), P(0f, 0.27f + y, 1.95f + z), 0.050f, 0.036f, 16);
            k.Tubo(P(0f, 0.27f + y, 1.90f + z), P(0f, 0.27f + y, 1.97f + z), 0.043f, 0.043f, 16, true);
            k.De = Negro;
            k.Tubo(P(0f, 0.27f + y, 1.965f + z), P(0f, 0.27f + y, 1.973f + z), 0.024f, 0.024f, 12, true);
            k.Tubo(P(0.22f, 0.27f + y, 0.78f + z), P(0.22f, 0.27f + y, 1.08f + z), 0.026f, 0.020f, 10, true);
            k.Caja(P(-0.22f, 0.32f + y, 0.80f + z), P(0.05f, 0.04f, 0.012f));
        }

        private static void BombaDe(Chapista k)
        {
            k.De = AceroLigero;
            k.Tubo(P(0f, 0f, 0.26f), P(0f, 0f, 0.42f), 0.11f, 0.02f, 14, true);
            k.Tubo(P(0f, 0f, -0.20f), P(0f, 0f, 0.26f), 0.11f, 0.11f, 14);
            k.Tubo(P(0f, 0f, -0.52f), P(0f, 0f, -0.20f), 0.035f, 0.11f, 14, true);
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.08f, 0f, -0.46f), P(0.12f, 0.008f, 0.16f));
                k.Caja(P(0f, s * 0.08f, -0.46f), P(0.008f, 0.12f, 0.16f));
            }
        }

        private static void CoheteDe(Chapista k)
        {
            k.De = TanqueVerde;
            k.Tubo(P(0f, 0f, 0.10f), P(0f, 0f, 0.26f), 0.05f, 0.012f, 12, true);
            k.Tubo(P(0f, 0f, 0.02f), P(0f, 0f, 0.10f), 0.03f, 0.05f, 12);
            k.De = AceroLigero;
            k.Tubo(P(0f, 0f, -0.28f), P(0f, 0f, 0.02f), 0.022f, 0.022f, 10, true);
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.035f, 0f, -0.24f), P(0.05f, 0.004f, 0.09f));
                k.Caja(P(0f, s * 0.035f, -0.24f), P(0.004f, 0.05f, 0.09f));
            }
        }

        private static void MinaDe(Chapista k)
        {
            k.De = TanqueVerde;
            k.Tubo(P(0f, 0f, 0f), P(0f, 0.075f, 0f), 0.165f, 0.165f, 24, true);
            k.Tubo(P(0f, 0.075f, 0f), P(0f, 0.10f, 0f), 0.105f, 0.095f, 20, true);
            k.De = AceroLigero;
            k.Tubo(P(0f, 0.10f, 0f), P(0f, 0.115f, 0f), 0.028f, 0.024f, 10, true);
            k.Curva(0.006f, 5, P(0.165f, 0.05f, -0.05f), P(0.215f, 0.05f, -0.03f), P(0.215f, 0.05f, 0.03f), P(0.165f, 0.05f, 0.05f));
        }

        internal Transform MinaSuelta(Transform padre) { return PiezaLigera("Mina", padre, Vector3.zero, 0, MinaDe); }

        private static void CampanaDe(Chapista k)
        {
            const int gajos = 24, aros = 7;
            foreach (float fuera in new[] { 1f, 0.985f })
            {
                Vector3[][] f = new Vector3[aros + 1][];
                for (int i = 0; i <= aros; i++)
                {
                    float a = i / (float)aros * Mathf.PI * 0.5f;
                    f[i] = new Vector3[gajos + 1];
                    for (int j = 0; j <= gajos; j++)
                    {
                        float g = (fuera == 1f ? j : gajos - j) * Mathf.PI * 2f / gajos, pliegue = 1f + 0.035f * Mathf.Cos(g * 12f) * Mathf.Cos(a);
                        f[i][j] = P(Mathf.Cos(g) * Mathf.Cos(a) * 2.6f * pliegue * fuera, 4.6f + Mathf.Sin(a) * 1.7f * fuera, Mathf.Sin(g) * Mathf.Cos(a) * 2.6f * pliegue * fuera);
                    }
                }
                k.De = Encalado;
                k.Tela(f, false);
            }
            k.De = Cuero;
            for (int i = 0; i < 12; i++)
            {
                float g = i * Mathf.PI / 6f;
                k.Tubo(P(Mathf.Sign(Mathf.Cos(g)) * 0.16f, 1.5f, 0f), P(Mathf.Cos(g) * 2.6f, 4.6f, Mathf.Sin(g) * 2.6f), 0.006f, 0.006f, 4);
            }
        }

        // ---- pose --------------------------------------------------------------

        /// <summary>Lo propio del tanque y el avión, una vez puesta la figura en su sitio. Con la chatarra, solo se quema.</summary>
        private void MueveAcorazado(TruckFigure t, Vehicle v, float dt)
        {
            if (v.Wrecked != t.Roto) Quema(t, v.Wrecked);
            if (t.Roto)
            {
                if (t.Caida > 0f)
                {
                    // Derribado en el aire: cae ardiendo hasta el suelo.
                    t.CaeA += 14f * dt;
                    t.Caida = Mathf.Max(0f, t.Caida - t.CaeA * dt);
                    t.Root.position += Vector3.up * t.Caida;
                    t.Root.rotation = Quaternion.Euler(35f, t.Yaw + t.Caida * 6f, 40f);
                    t.Pos = t.Root.position;
                    if (t.Caida <= 0f) Blast(t.Root.position, BlastKind.Rocket);
                }
                return;
            }
            float k = session.Blend;
            if (t.Torre != null)
            {
                float mira = Mathf.LerpAngle(t.PrevTorre, t.CurTorre, k);
                t.Torre.localRotation = Quaternion.Euler(0f, mira - t.Yaw, 0f);
                // La torre va con el casco: en cuesta, la pendiente se cuenta desde él.
                Vector3 hacia = Quaternion.Euler(-Mathf.Atan(Mathf.Lerp(t.PrevAlza, t.CurAlza, k)) * Mathf.Rad2Deg, mira, 0f) * Vector3.forward;
                Vector3 local = t.Torre.InverseTransformDirection(hacia);
                t.Retroceso = Mathf.MoveTowards(t.Retroceso, 0f, dt * 0.7f);
                t.Canon.localRotation = Quaternion.Euler(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, 0f, 0f);
                t.Canon.localPosition = CunaDe(t.Clase) - t.Canon.localRotation * Vector3.forward * t.Retroceso * (t.Clase.Fixed ? 2.6f : 1f);
            }
            if (t.Distintivos != null)
            {
                for (int i = 0; i < 2; i++) if (t.Distintivos[i].gameObject.activeSelf != (v.Side == i)) t.Distintivos[i].gameObject.SetActive(v.Side == i);
                return;
            }
            if (t.Posado == null) return;
            bool vuela = t.CurAlto > 0.05f || t.PrevAlto > 0.05f;
            if (vuela)
            {
                float ground = (float)session.Sim.World.Ground(t.Pos.x, session.Sim.World.Height - t.Pos.z);
                t.Pos.y = Mathf.Max(ground, Mathf.Lerp(t.Prev.y + t.PrevAlto, t.Cur.y + t.CurAlto, k));
                t.Root.position = t.Pos;
                t.Root.rotation = Quaternion.Euler(-Mathf.Lerp(t.PrevMorro, t.CurMorro, k) * Mathf.Rad2Deg, t.Yaw, -Mathf.Lerp(t.PrevLadeo, t.CurLadeo, k) * Mathf.Rad2Deg);
            }
            // La cola baja al perder velocidad en tierra y se levanta en la carrera.
            float cola = vuela ? 0f : AvionMorro * (1f - Mathf.Clamp01(((float)v.Speed - 7f) / 8f));
            t.Cola = Mathf.MoveTowards(t.Cola, cola, dt * 14f);
            t.Posado.localRotation = Quaternion.Euler(-t.Cola, 0f, 0f);
            float vueltas = v.Driver < 0 ? 0f : 700f + 1500f * (float)System.Math.Max(v.Throttle, System.Math.Abs(v.Speed) / v.Model.MaxSpeed);
            t.Giro = Mathf.MoveTowards(t.Giro, vueltas, dt * 900f);
            t.Vuelta = (t.Vuelta + t.Giro * dt) % 360f;
            t.Helice.localRotation = Quaternion.Euler(0f, 0f, 62f + t.Vuelta);
            for (int i = 0; i < t.Bombas.Length; i++)
                if (t.Bombas[i].gameObject.activeSelf != i < v.Shells) t.Bombas[i].gameObject.SetActive(i < v.Shells);
        }

        /// <summary>Lo que cambia en cada paso del núcleo, para interpolarlo.</summary>
        private static void Recuerda(TruckFigure t, Vehicle v, bool salta)
        {
            t.PrevTorre = salta ? TruckYaw(v.Turret) : t.CurTorre;
            t.PrevAlza = salta ? (float)v.GunSlope : t.CurAlza;
            t.PrevAlto = salta ? (float)v.Lift : t.CurAlto;
            t.PrevMorro = salta ? (float)v.Pitch : t.CurMorro;
            t.PrevLadeo = salta ? (float)v.Roll : t.CurLadeo;
            t.CurTorre = TruckYaw(v.Turret);
            t.CurAlza = (float)v.GunSlope;
            t.CurAlto = (float)v.Lift;
            t.CurMorro = (float)v.Pitch;
            t.CurLadeo = (float)v.Roll;
        }

        private Material quemado;

        private void Quema(TruckFigure t, bool roto)
        {
            t.Roto = roto;
            if (t.Pintado == null)
            {
                t.Vestido = t.Root.GetComponentsInChildren<Renderer>(true);
                t.Pintado = new Material[t.Vestido.Length][];
                for (int i = 0; i < t.Vestido.Length; i++) t.Pintado[i] = t.Vestido[i].sharedMaterials;
            }
            if (quemado == null) quemado = Paint(new Color(0.055f, 0.048f, 0.042f));
            for (int i = 0; i < t.Vestido.Length; i++)
            {
                Material[] m = t.Pintado[i];
                if (roto)
                {
                    m = new Material[m.Length];
                    for (int j = 0; j < m.Length; j++) m[j] = quemado;
                }
                t.Vestido[i].sharedMaterials = m;
            }
            t.Caida = t.CaeA = 0f;
            if (roto && t.Tick >= 0 && t.Vista.y > t.Root.position.y + 2f) t.Caida = t.Vista.y - t.Root.position.y;
            if (roto && t.Torre != null)
            {
                // La explosión desencaja la torre.
                t.Torre.localPosition = t.Clase.Fixed ? P(0f, -0.12f, 0f) : TorreDe(t.Clase) + P(0.12f, 0.06f, -0.1f);
                t.Torre.localRotation *= t.Clase.Fixed ? Quaternion.Euler(4f, 0f, -11f) : Quaternion.Euler(9f, 0f, 12f);
                t.Canon.localRotation = Quaternion.Euler(13f, 0f, 0f);
            }
            else if (t.Torre != null) t.Torre.localPosition = TorreDe(t.Clase);
        }

        /// <summary>Cuerpo del avión para poner al piloto y la cámara; la torre, para el del tanque.</summary>
        private static Vector3 PuestoAcorazado(TruckFigure t, int seat)
        {
            if (t.Posado != null) return t.Posado.TransformPoint(P(0f, -0.25f, -0.88f));
            if (t.Clase == VehicleModel.AntiTank) return t.Torre.TransformPoint(seat == 0 ? P(0.42f, 0f, -0.75f) : P(-0.48f, 0f, -0.95f));
            if (t.Clase.Fixed) return t.Torre.TransformPoint(seat == 0 ? P(0.55f, 0f, -0.75f) : P(-0.6f, 0f, -0.95f));
            return seat == 0 ? t.Torre.TransformPoint(P(0f, -0.6f, -0.12f)) : t.Root.TransformPoint(P(0.40f, 0.5f, 0.5f));
        }

        private static Vector3 OjoAcorazado(TruckFigure t, int seat)
        {
            if (t.Posado != null) return t.Posado.TransformPoint(P(0f, 0.90f, -0.82f));
            if (t.Clase == VehicleModel.AntiTank) return t.Torre.TransformPoint(seat == 0 ? P(0.16f, 1.16f, -0.62f) : P(-0.5f, 1.4f, -0.95f));
            if (t.Clase.Fixed) return t.Torre.TransformPoint(seat == 0 ? P(0.42f, 1.78f, -0.7f) : P(-0.6f, 1.7f, -0.95f));
            // El jefe asoma por la escotilla; el del casco mira por encima de su ametralladora.
            return seat == 0 ? t.Torre.TransformPoint(P(0f, 1.02f, -0.15f)) : t.Root.TransformPoint(P(0.42f, 1.72f, 1.3f));
        }

        /// <summary>Boca del cañón del tanque o de las ametralladoras del avión, y hacia dónde apunta.</summary>
        public bool BocaVehiculo(int id, int seat, out Vector3 boca, out Vector3 hacia)
        {
            boca = hacia = Vector3.zero;
            if (trucks == null || id < 0 || id >= trucks.Length) return false;
            TruckFigure t = trucks[id];
            if (t.Posado != null)
            {
                hacia = t.Posado.forward;
                boca = t.Posado.TransformPoint(P(0f, 0.55f, 1.53f));
                return true;
            }
            if (t.Canon == null) return false;
            if (seat == 1)
            {
                Soldier s = session.Sim.World.Vehicles[id].Seats[1] >= 0 ? session.Sim.Soldiers[session.Sim.World.Vehicles[id].Seats[1]] : null;
                hacia = s != null ? new Vector3((float)s.LookX, 0f, -(float)s.LookY) : t.Root.forward;
                boca = t.Root.TransformPoint(P(0.40f, 1.2f, 1.75f));
                return true;
            }
            hacia = t.Canon.forward;
            boca = t.Canon.TransformPoint(P(0f, 0f, t.Clase.Fixed ? 1.92f : 1.38f));
            return true;
        }

        /// <summary>Giro del aparato en el aire, para la cámara del piloto.</summary>
        public float LadeoDe(int id) { return trucks[id].Posado != null ? -Mathf.Lerp(trucks[id].PrevLadeo, trucks[id].CurLadeo, session.Blend) * Mathf.Rad2Deg : 0f; }

        public Vector3 RumboDe(int id) { return trucks[id].Torre != null ? Quaternion.Euler(0f, trucks[id].CurTorre, 0f) * Vector3.forward : trucks[id].Root.forward; }

        // ---- lo que vuela y lo que espera ----------------------------------------

        private readonly List<Transform> volando = new List<Transform>(), minasVistas = new List<Transform>();
        private readonly List<int> volandoTipo = new List<int>();
        private readonly Dictionary<int, Transform> paracaidas = new Dictionary<int, Transform>();
        private float estela;

        private void DibujaProyectiles()
        {
            Simulation sim = session.Sim;
            bool humo = Time.time >= estela;
            if (humo) estela = Time.time + 0.02f;
            for (int i = 0; i < sim.Projectiles.Count || i < volando.Count; i++)
            {
                if (i >= sim.Projectiles.Count)
                {
                    if (volando[i].gameObject.activeSelf) volando[i].gameObject.SetActive(false);
                    continue;
                }
                Projectile p = sim.Projectiles[i];
                if (i >= volando.Count || volandoTipo[i] != p.Kind)
                {
                    Transform nuevo = p.Kind == BlastKind.Bomb ? PiezaLigera("Bomba", root.transform, Vector3.zero, 0, BombaDe)
                        : p.Kind == BlastKind.Rocket ? PiezaLigera("Cohete", root.transform, Vector3.zero, 0, CoheteDe)
                        : Part(Shapes.Cube, root.transform, Vector3.zero, new Vector3(0.05f, 0.05f, 2.4f), Glow(new Color(1f, 0.72f, 0.35f)));
                    if (i >= volando.Count) { volando.Add(nuevo); volandoTipo.Add(p.Kind); }
                    else { Destroy(volando[i].gameObject); volando[i] = nuevo; volandoTipo[i] = p.Kind; }
                }
                Transform t = volando[i];
                Vector3 v = new Vector3((float)p.VX, (float)p.VZ, -(float)p.VY);
                Vector3 at = new Vector3((float)p.X, (float)p.Z, (float)(sim.World.Height - p.Y)) - v * ((1f - session.Blend) / Simulation.TicksPerSecond);
                bool ver = sim.Tick > p.Born;
                if (t.gameObject.activeSelf != ver) t.gameObject.SetActive(ver);
                t.position = at;
                if (v.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(v);
                if (p.Kind != BlastKind.Rocket || particles == null || !ver || !humo) continue;
                Vector3 atras = v.normalized;
                for (int n = 0; n < 3; n++) particles.Hilo(at - atras * (0.35f + n * 0.5f), 0.2f);
                particles.Cola(at - atras * 0.32f, -atras);
            }
            for (int i = 0; i < sim.Mines.Count || i < minasVistas.Count; i++)
            {
                bool hay = i < sim.Mines.Count;
                if (hay && i >= minasVistas.Count) minasVistas.Add(PiezaLigera("Mina", root.transform, Vector3.zero, 0, MinaDe));
                if (minasVistas[i].gameObject.activeSelf != hay) minasVistas[i].gameObject.SetActive(hay);
                // Medio enterrada: se ve si se mira por dónde se va.
                if (hay) minasVistas[i].position = session.ToWorld(sim.Mines[i].X, sim.Mines[i].Y) - Vector3.up * 0.02f;
            }
            foreach (Soldier s in sim.Soldiers)
            {
                Transform t;
                bool baja = s.Alive && s.ChuteZ > 0.0, hay = paracaidas.TryGetValue(s.Id, out t);
                if (!baja && !hay) continue;
                if (!hay) paracaidas[s.Id] = t = PiezaLigera("Paracaídas", root.transform, Vector3.zero, 0, CampanaDe);
                if (t.gameObject.activeSelf != baja) t.gameObject.SetActive(baja);
                if (!baja) continue;
                t.position = session.PositionOf(s.Id);
                t.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 1.3f) * 4f, s.Id * 40f, Mathf.Cos(Time.time * 1.1f) * 4f);
            }
        }

        private void OlvidaAcorazados()
        {
            volando.Clear();
            volandoTipo.Clear();
            minasVistas.Clear();
            paracaidas.Clear();
            hoyos.Clear();
            caidos.Clear();
            arbolDe.Clear();
            matas.Clear();
            sueltosDePie.Clear();
            palos.Clear();
            porCaer.Clear();
        }

        // ---- sucesos -------------------------------------------------------------

        private bool SucesoAcorazado(GameEvent e)
        {
            Vector3 boca, hacia;
            if (e.Type == GameEvent.RocketFired)
            {
                Soldier s = session.Sim.Soldiers[e.A];
                bool mio = s.Id == firstPerson && held != null && held.Visible;
                hacia = new Vector3((float)s.LookX, 0f, -(float)s.LookY).normalized;
                boca = mio ? held.MuzzleWorld : MuzzleOf(s);
                // El rebufo sale por detrás; delante del ojo de quien dispara, casi nada.
                if (particles != null) particles.Rebufo(boca - hacia * 1.5f, -hacia);
                if (particles != null && !mio) particles.Bocanada(boca, hacia);
                Destello(boca, 9f, 4f, 0.09f);
                return true;
            }
            if (e.Type == GameEvent.CannonFired)
            {
                if (!BocaVehiculo(e.B, 0, out boca, out hacia)) return true;
                trucks[e.B].Retroceso = 0.16f;
                if (particles != null)
                {
                    particles.Bocanada(boca, hacia);
                    for (int i = 0; i < 10; i++) particles.Polvareda(trucks[e.B].Root.position + hacia * 2.2f, hacia * 5f, 30f, 2.2f, 0.05f);
                }
                Flash(boca + hacia * 0.5f, new Vector3(0.35f, 0.35f, 1.1f), Quaternion.LookRotation(hacia), new Color(1f, 0.78f, 0.38f), 0.06f);
                Destello(boca, 16f, 6f, 0.1f);
                return true;
            }
            if (e.Type == GameEvent.VehicleGun)
            {
                Soldier s = session.Sim.Soldiers[e.A];
                if (!BocaVehiculo(e.B, s.Seat, out boca, out hacia)) return true;
                if (trucks[e.B].Posado != null) boca += trucks[e.B].Posado.right * (e.Tick % 4 < 2 ? 1.4f : -1.4f);
                else if (s.Seat == 0) boca = trucks[e.B].Canon.TransformPoint(P(0.22f, 0f, 0.5f));
                Vector3 to = session.ToWorld(e.X, e.Y) + Vector3.up * 0.15f;
                float largo = Vector3.Distance(boca, to);
                if (largo < 2f) return true;
                Vector3 d = (to - boca) / largo;
                float paso = Rand(0.15f, 0.7f) * largo;
                Flash(boca + d * paso, new Vector3(0.04f, 0.04f, Mathf.Min(14f, largo * 0.4f)), Quaternion.LookRotation(d), new Color(1f, 0.85f, 0.5f), 0.05f);
                Flash(boca + d * 0.15f, new Vector3(0.14f, 0.14f, 0.3f), Quaternion.LookRotation(d) * Quaternion.Euler(0f, 0f, e.Tick * 37f), new Color(1f, 0.78f, 0.38f), 0.04f);
                if (particles != null) particles.Impacto(to, -new Vector3(d.x, 0f, d.z).normalized, false);
                return true;
            }
            if (e.Type == GameEvent.VehicleHit)
            {
                if (trucks != null && e.A < trucks.Length && particles != null)
                    for (int i = 0; i < 2; i++) particles.Chispas(trucks[e.A].Pos + new Vector3(Rand(-0.8f, 0.8f), Rand(0.8f, 1.8f), Rand(-0.8f, 0.8f)));
                return true;
            }
            if (e.Type == GameEvent.HouseCollapsed) { Derrumbe(e.A); return true; }
            if (e.Type == GameEvent.LooseBroken) { SeRompe(e); return true; }
            if (e.Type == GameEvent.HouseHurt) { CasaTocada(e); return true; }
            if (e.Type == GameEvent.TreeFallen) { TalaArbol(e.A, e.B / 1000f, false); return true; }
            return e.Type == GameEvent.VehicleDestroyed || e.Type == GameEvent.BombDropped || e.Type == GameEvent.MinePlaced;
        }

        /// <summary>Luz breve de un fogonazo.</summary>
        private void Destello(Vector3 at, float range, float intensity, float seconds)
        {
            GameObject flash = new GameObject("Destello");
            flash.transform.SetParent(root.transform, false);
            flash.transform.position = at;
            Light light = flash.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.7f, 0.35f);
            light.range = range;
            light.intensity = intensity;
            effects.Add(new Effect { Item = flash, Born = Time.time, Until = Time.time + seconds });
        }

        /// <summary>Fuego y humo negro de los vehículos destruidos y humo de los muy tocados.</summary>
        private void HumoDeVehiculos(Vector3 eye, float dt)
        {
            if (trucks == null) return;
            foreach (Vehicle v in session.Sim.World.Vehicles)
            {
                TruckFigure t = trucks[v.Id];
                bool tocado = !v.Wrecked && v.Model.Engine && v.Health < v.Model.MaxHealth * 0.4;
                if (!v.Wrecked && !tocado) continue;
                float lejos = Vector3.Distance(t.Root.position, eye);
                if (lejos > 600f) continue;
                float edad = v.Wrecked ? (session.Sim.Tick - v.WreckedTick) / (float)Simulation.TicksPerSecond : 0f;
                float detalle = Prefs.ParticleShare * Mathf.Clamp(60f / Mathf.Max(1f, lejos), 0.3f, 1f), alto = v.Model.Small ? 0.4f : 1.1f;
                Vector3 at = t.Root.position + Vector3.up * alto;
                if (v.Wrecked && edad < 40f) particles.Hoguera(at - Vector3.up * alto * 0.4f, (float)v.Model.Width * 0.4f, 1f - edad / 45f, 0.5f * detalle, dt);
                particles.Humareda(at, (v.Wrecked ? Mathf.Lerp(9f, 3f, edad / 50f) : 5f) * detalle, v.Wrecked ? 1f : 0.45f, v.Model.Small ? 0.5f : 1f, dt);
            }
        }

        // ---- zonas de salida ----------------------------------------------------

        /// <summary>Estacas pintadas alrededor de cada zona de salida: rojas las republicanas, blancas las nacionales.</summary>
        private void CercaZonas(World world)
        {
            foreach (double[] z in world.SafeZones)
            {
                double x = z[0], y = z[1], r = z[2];
                bool rep = z[3] < 0.5;
                PiezaLigera("Zona " + (int)(x * 10.0) + " " + (int)(y * 10.0) + " " + session.Scenario.Name, root.transform, Vector3.zero, 0, k =>
                {
                    int n = Mathf.CeilToInt((float)r * 2f * Mathf.PI / 7f);
                    for (int i = 0; i < n; i++)
                    {
                        double a = i * System.Math.PI * 2.0 / n, px = x + System.Math.Cos(a) * r, py = y + System.Math.Sin(a) * r;
                        if (px < 1.0 || py < 1.0 || px > world.Width - 1.0 || py > world.Height - 1.0 || world.SolidAt(px, py, 0.2)) continue;
                        Vector3 pie = new Vector3((float)px, Cota(world, px, py), (float)(world.Height - py));
                        k.De = Madera;
                        k.Tubo(pie - Vector3.up * 0.2f, pie + Vector3.up * 0.95f, 0.035f, 0.03f, 8, true);
                        k.De = rep ? Bermellon : Encalado;
                        k.Tubo(pie + Vector3.up * 0.62f, pie + Vector3.up * 0.9f, 0.042f, 0.042f, 8, true);
                    }
                }).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
