using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Vehículos en pantalla (F03-023). Solo leen el estado del núcleo: pose, velocidad, giro del volante y asientos.
    /// Ejes del modelo: z hacia delante, x a la derecha, y arriba.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private sealed class TruckFigure
        {
            public Transform Root;
            public Transform[] Steered;
            public Transform[] Spinning;
            public Vector3 Prev, Cur;
            public float PrevYaw, CurYaw;
            public int Tick = -1;
            public float Roll;
            /// <summary>Pose mostrada, ya interpolada entre dos pasos de la simulación.</summary>
            public Vector3 Pos;
            public float Yaw;
            public VehicleModel Clase = VehicleModel.Truck;
            public float WheelR;
            /// <summary>Lo que se inclina en una moto o una bicicleta, y lo que se mueve con las manos y los pies.</summary>
            public Transform Cuerpo, Volante, Bielas;
            public Transform[] Pedales;
            public Quaternion VolanteReposo;
            public float Vuelco, Volantazo, Pedaleo;
            /// <summary>Tanque y avión: torre, cañón que sube y baja, cuerpo del avión sobre sus ruedas, hélice y bombas colgadas.</summary>
            public Transform Torre, Canon, Posado, Helice;
            public Transform[] Bombas;
            /// <summary>Distintivo de cada bando en el cañón de posición: se ve el de quien lo tiene.</summary>
            public Transform[] Distintivos;
            public float PrevTorre, CurTorre, PrevAlza, CurAlza, PrevAlto, CurAlto, PrevMorro, CurMorro, PrevLadeo, CurLadeo;
            public float Retroceso, Cola, Giro, Vuelta, Caida, CaeA;
            public bool Roto;
            /// <summary>Dónde se dibujó en el fotograma anterior: si lo derriban, cae desde ahí.</summary>
            public Vector3 Vista;
            public Renderer[] Vestido;
            public Material[][] Pintado;
        }

        private TruckFigure[] trucks;

        /// <summary>Rumbo del núcleo ((cos, sin) hacia delante, y invertida) a guiñada de Unity en grados.</summary>
        public static float TruckYaw(double heading)
        {
            return Mathf.Atan2(Mathf.Cos((float)heading), -Mathf.Sin((float)heading)) * Mathf.Rad2Deg;
        }

        /// <summary>La pose visual sigue los asientos del modelo; el índice y las reglas de plazas no cambian.</summary>
        private Vector3 SeatLocal(TruckFigure truck, int seat)
        {
            float cadera;
            return truck.Clase == VehicleModel.Truck ? PlazaCamion(seat, out cadera) : PlazaLigera(truck.Clase, seat, out cadera);
        }

        private void BuildTrucks(World world)
        {
            trucks = new TruckFigure[world.Vehicles.Length];
            for (int i = 0; i < trucks.Length; i++) trucks[i] = BuildLigero(world.Vehicles[i]);
        }

        /// <summary>Ojos a la altura del asiento y algo por delante del respaldo.</summary>
        private Vector3 RiderEye(TruckFigure truck, int seat, Vector3 seatAt, float yaw)
        {
            if (truck.Clase.Armed) return OjoAcorazado(truck, seat);
            float cadera;
            if (truck.Clase == VehicleModel.Truck) PlazaCamion(seat, out cadera);
            else PlazaLigera(truck.Clase, seat, out cadera);
            return seatAt + (truck.Cuerpo != null ? truck.Cuerpo : truck.Root).up * (cadera + 0.66f) + truck.Root.forward * 0.1f;
        }

        /// <summary>Coloca cada camión con el estado del núcleo, interpolado como los soldados, y hace girar las ruedas.</summary>
        private void UpdateTrucks(float dt)
        {
            if (trucks == null) return;
            int tick = session.Sim.Tick;
            foreach (Vehicle v in session.Sim.World.Vehicles)
            {
                TruckFigure t = trucks[v.Id];
                if (t.Tick != tick)
                {
                    Vector3 now = session.ToWorld(v.X, v.Y);
                    float yaw = TruckYaw(v.Heading);
                    // Primera vez o salto grande (partida cargada): sin interpolar.
                    bool jump = t.Tick < 0 || Vector3.Distance(t.Cur, now) > 5f;
                    t.Prev = jump ? now : t.Cur;
                    t.PrevYaw = jump ? yaw : t.CurYaw;
                    t.Cur = now;
                    t.CurYaw = yaw;
                    Recuerda(t, v, jump);
                    t.Tick = tick;
                }
                t.Pos = Vector3.Lerp(t.Prev, t.Cur, session.Blend);
                t.Yaw = Mathf.LerpAngle(t.PrevYaw, t.CurYaw, session.Blend);
                t.Root.position = t.Pos;
                t.Root.rotation = Asienta(t, v);
                // Ruedas: giro según la velocidad (adelante = rodar hacia delante) y volante.
                t.Roll += (float)v.Speed * dt / t.WheelR * Mathf.Rad2Deg;
                t.Roll = t.Roll % 360f;
                Quaternion roll = Quaternion.Euler(t.Roll, 0f, 0f);
                foreach (Transform w in t.Spinning) w.localRotation = roll;
                // Un giro positivo del núcleo corresponde a una guiñada positiva en Unity.
                Quaternion turn = MueveLigero(t, v, dt);
                foreach (Transform w in t.Steered) w.localRotation = turn;
                MueveAcorazado(t, v, dt);
                t.Vista = t.Root.position;
            }
        }

        /// <summary>Se apoya en el suelo que pisa: en cuesta sube el morro y, con cuatro ruedas, se ladea.</summary>
        private Quaternion Asienta(TruckFigure t, Vehicle v)
        {
            Quaternion recto = Quaternion.Euler(0f, t.Yaw, 0f);
            float largo = (float)v.Model.Wheelbase * 0.5f, ancho = (float)v.Model.Width * 0.42f, alto = (float)session.Sim.World.Height;
            Vector3 f = recto * Vector3.forward * largo, r = recto * Vector3.right * ancho;
            World w = session.Sim.World;
            float delante = Suelo(w, t.Pos + f, alto), detras = Suelo(w, t.Pos - f, alto), der = Suelo(w, t.Pos + r, alto), izq = Suelo(w, t.Pos - r, alto);
            float cabeceo = Mathf.Atan2(detras - delante, largo * 2f) * Mathf.Rad2Deg, ladeo = v.Model.Small ? 0f : Mathf.Atan2(der - izq, ancho * 2f) * Mathf.Rad2Deg;
            t.Root.position = new Vector3(t.Pos.x, (delante + detras) * 0.5f, t.Pos.z);
            return recto * Quaternion.Euler(Mathf.Clamp(cabeceo, -35f, 35f), 0f, Mathf.Clamp(ladeo, -20f, 20f));
        }

        private static float Suelo(World w, Vector3 p, float alto)
        {
            return (float)w.Ground(p.x, alto - p.z);
        }

        /// <summary>Se tumba en las curvas, descansa en su pata cuando está sola y pedalea. Devuelve el giro de la dirección.</summary>
        private static Quaternion MueveLigero(TruckFigure t, Vehicle v, float dt)
        {
            float rapidez = (float)v.Speed, giro = (float)v.Steer;
            bool sola = v.Driver < 0 && Mathf.Abs(rapidez) < 0.2f;
            t.Volantazo = Mathf.Lerp(t.Volantazo, sola && t.Cuerpo != null ? -0.4f : giro, 1f - Mathf.Exp(-9f * dt));
            if (t.Volante != null) t.Volante.localRotation = t.VolanteReposo * Quaternion.Euler(0f, 0f, -t.Volantazo * Mathf.Rad2Deg * 3f);
            if (t.Cuerpo != null)
            {
                float curva = rapidez * rapidez * Mathf.Tan(giro) / (float)v.Model.Wheelbase / 9.8f;
                t.Vuelco = Mathf.Lerp(t.Vuelco, sola ? 9f : -Mathf.Clamp(Mathf.Atan(curva) * Mathf.Rad2Deg, -32f, 32f), 1f - Mathf.Exp(-6f * dt));
                t.Cuerpo.localRotation = Quaternion.Euler(0f, 0f, t.Vuelco);
            }
            if (t.Bielas != null)
            {
                // Una vuelta de pedal, unos cinco metros; cuesta abajo o parado no se pedalea.
                if (v.Driver >= 0 && rapidez > 0.1f) t.Pedaleo = (t.Pedaleo + rapidez * dt * 72f) % 360f;
                t.Bielas.localRotation = Quaternion.Euler(t.Pedaleo, 0f, 0f);
                foreach (Transform p in t.Pedales) p.localRotation = Quaternion.Euler(-t.Pedaleo, 0f, 0f);
            }
            return Quaternion.Euler(0f, t.Volantazo * Mathf.Rad2Deg, 0f);
        }

        public VehicleModel VehicleModelOf(int id) { return session.Sim.World.Vehicles[id].Model; }

        private readonly Vector3[] apoyos = new Vector3[4];

        /// <summary>Giro completo de quien va montado y dónde apoya manos y pies.</summary>
        public Quaternion RiderTurn(Soldier s, out Vector3[] puntos)
        {
            TruckFigure t = trucks[s.Riding];
            puntos = !t.Clase.Armed && Apoyos(t, s.Seat, apoyos) ? apoyos : null;
            return t.Clase.Fixed ? t.Torre.rotation : t.Cuerpo != null ? t.Cuerpo.rotation : t.Root.rotation;
        }

        /// <summary>Si el soldado va montado: punto del suelo de su asiento (mundo) y rumbo del camión (grados).</summary>
        public bool RiderPose(int soldierId, out Vector3 seat, out float yaw)
        {
            seat = Vector3.zero;
            yaw = 0f;
            if (trucks == null || session == null || session.Sim == null) return false;
            Soldier s = session.Sim.Soldiers[soldierId];
            if (s.Riding < 0 || s.Riding >= trucks.Length || s.Seat < 0) return false;
            TruckFigure t = trucks[s.Riding];
            seat = t.Clase.Armed ? PuestoAcorazado(t, s.Seat) : (t.Cuerpo != null ? t.Cuerpo : t.Root).TransformPoint(SeatLocal(t, s.Seat));
            yaw = t.Yaw;
            return true;
        }

        /// <summary>Punto de vista de quien va montado, sin cambiar el asiento del núcleo.</summary>
        public bool RiderEye(int soldierId, out Vector3 eye)
        {
            eye = Vector3.zero;
            Vector3 seatAt;
            float yaw;
            if (!RiderPose(soldierId, out seatAt, out yaw)) return false;
            Soldier s = session.Sim.Soldiers[soldierId];
            eye = RiderEye(trucks[s.Riding], s.Seat, seatAt, yaw);
            return true;
        }

        /// <summary>Posición mostrada del camión, para el sonido y la cámara.</summary>
        public bool TruckAt(int vehicleId, out Vector3 position, out float yaw)
        {
            position = Vector3.zero;
            yaw = 0f;
            if (trucks == null || vehicleId < 0 || vehicleId >= trucks.Length) return false;
            position = trucks[vehicleId].Pos;
            yaw = trucks[vehicleId].Yaw;
            return true;
        }
    }
}
