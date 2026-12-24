using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Camiones de transporte (F03-023). Solo leen el estado del núcleo: pose, velocidad, giro del volante y
    /// asientos. Adaptación visual Grab3D CC0 de estilo años 40, provisional para 1936, con reserva procedural.
    /// Ejes del modelo: z hacia delante, x a la derecha, y arriba. Cabe en la caja del núcleo, 6 x 2,2 m.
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
            public float WheelR = WheelRadius;
            /// <summary>Lo que se inclina en una moto o una bicicleta, y lo que se mueve con las manos y los pies.</summary>
            public Transform Cuerpo, Volante, Bielas;
            public Transform[] Pedales;
            public Quaternion VolanteReposo;
            public float Vuelco, Volantazo, Pedaleo;
            /// <summary>Carrocería Grab3D; solo presentación, la caja del núcleo no cambia.</summary>
            public bool Imported;
        }

        private TruckFigure[] trucks;
        private Mesh vintageBody, vintageTailgate;
        private Material vintageBodyMaterial, vintageTailgateMaterial;
        private bool vintageChecked;

        // Adaptación del GLB a metros. El morro es +Z y las ruedas conservan su giro actual.
        private const float TruckLengthScale = 5.96f / 5.4440001f;
        private const float TruckWidthScale = 1.1f;
        private const float WheelRadius = 0.4f;
        /// <summary>Altura del suelo de la caja y de la cabina sobre el suelo.</summary>
        private const float BedFloor = 1.06f;
        private const float CabFloor = 0.98f;
        /// <summary>Pintura discreta por bando: verde oliva apagado y arena parda. Sin símbolos.</summary>
        private static readonly Color[] TruckPaint = { new Color(0.30f, 0.35f, 0.24f), new Color(0.52f, 0.47f, 0.34f) };

        /// <summary>Rumbo del núcleo ((cos, sin) hacia delante, y invertida) a guiñada de Unity en grados.</summary>
        public static float TruckYaw(double heading)
        {
            return Mathf.Atan2(Mathf.Cos((float)heading), -Mathf.Sin((float)heading)) * Mathf.Rad2Deg;
        }

        /// <summary>La pose visual sigue los asientos importados; el índice y las reglas de plazas no cambian.</summary>
        private Vector3 SeatLocal(TruckFigure truck, int seat)
        {
            float cadera;
            if (truck.Clase != VehicleModel.Truck) return PlazaLigera(truck.Clase, seat, out cadera);
            if (truck.Imported)
            {
                float[] along = { -0.045f, -1.0f, -1.0f, -1.65f, -1.65f, -2.3f, -2.3f, -2.5f };
                return new Vector3(-(float)Vehicle.SeatAcross[seat], seat == 0 ? 0.243f : 0.418f, along[seat]);
            }
            return new Vector3(-(float)Vehicle.SeatAcross[seat], seat == 0 ? CabFloor : BedFloor, (float)Vehicle.SeatAlong[seat]);
        }

        private void BuildTrucks(World world)
        {
            trucks = new TruckFigure[world.Vehicles.Length];
            for (int i = 0; i < trucks.Length; i++) trucks[i] = world.Vehicles[i].Model == VehicleModel.Truck ? BuildTruck(world.Vehicles[i]) : BuildLigero(world.Vehicles[i]);
        }

        private Transform TruckBox(Transform parent, float x, float y, float z, float sx, float sy, float sz, Material m)
        {
            return Part(Shapes.Cube, parent, new Vector3(x, y, z), new Vector3(sx, sy, sz), m);
        }

        private Transform TruckWheel(Transform parent, float x, float z, float width, Material tire, Material rim, bool steer, System.Collections.Generic.List<Transform> spins, System.Collections.Generic.List<Transform> steers)
        {
            Transform mount = Pivot("Eje", parent, new Vector3(x, WheelRadius, z));
            Transform spin = Pivot("Rueda", mount, Vector3.zero);
            Part(Shapes.Disc, spin, Vector3.zero, new Vector3(WheelRadius * 2f, width, WheelRadius * 2f), tire).localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(Shapes.Disc, spin, Vector3.zero, new Vector3(WheelRadius * 1.1f, width + 0.02f, WheelRadius * 1.1f), rim).localRotation = Quaternion.Euler(0f, 0f, 90f);
            // Dos radios para que se vea girar.
            Part(Shapes.Cube, spin, Vector3.zero, new Vector3(0.09f, width + 0.04f, WheelRadius * 1.5f), rim).localRotation = Quaternion.Euler(0f, 0f, 90f);
            Part(Shapes.Cube, spin, Vector3.zero, new Vector3(WheelRadius * 1.5f, width + 0.04f, 0.09f), rim).localRotation = Quaternion.Euler(0f, 0f, 90f);
            spins.Add(spin);
            if (steer) steers.Add(mount);
            return mount;
        }

        private bool PrepareVintageTruck()
        {
            if (vintageChecked) return vintageBody != null && vintageTailgate != null && vintageBodyMaterial != null && vintageTailgateMaterial != null;
            vintageChecked = true;
            vintageBody = LoadPropMesh("Vega/VegaVintageBody");
            vintageTailgate = LoadPropMesh("Vega/VegaVintageTailgate");
            vintageBodyMaterial = ImportedSurface("Camioneta Grab3D, oliva provisional", "Vega/VegaVintageBody", Color.white);
            vintageTailgateMaterial = ImportedSurface("Portón de madera Grab3D", "Vega/VegaVintageTailgate", Color.white);
            return vintageBody != null && vintageTailgate != null && vintageBodyMaterial != null && vintageTailgateMaterial != null;
        }

        /// <summary>Dos mallas sin colisión. No se monta otra cabina encima de la original.</summary>
        private bool VintageTruckBody(TruckFigure truck)
        {
            if (!PrepareVintageTruck()) return false;
            // El portón conserva su anchura respecto a la caja; solo se ajusta la holgura.
            Transform body = Part(vintageBody, truck.Root, Vector3.up * 0.038f, new Vector3(TruckWidthScale, 1f, TruckLengthScale), vintageBodyMaterial);
            body.name = "Grab3D Vintage Truck · estilo años 40 provisional";
            Transform tailgate = Part(vintageTailgate, truck.Root, new Vector3(0f, 0.038f, -0.032f), new Vector3(1.04f, 1f, 1.03f), vintageTailgateMaterial);
            tailgate.name = "Portón de la caja de madera";
            truck.Imported = true;
            return true;
        }

        /// <summary>Ojos bajo el techo y por delante del respaldo de la cabina importada.</summary>
        private Vector3 RiderEye(TruckFigure truck, int seat, Vector3 seatAt, float yaw)
        {
            if (truck.Clase != VehicleModel.Truck)
            {
                float cadera;
                PlazaLigera(truck.Clase, seat, out cadera);
                return seatAt + (truck.Cuerpo != null ? truck.Cuerpo : truck.Root).up * (cadera + 0.66f) + truck.Root.forward * 0.1f;
            }
            if (truck.Imported && seat == 0)
                return seatAt + Vector3.up * 0.845f + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.18f);
            return seatAt + Vector3.up * (seat == 0 ? 1.1f : 1.15f)
                + (seat == 0 ? Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, 0.15f) : Vector3.zero);
        }

        private TruckFigure BuildTruck(Vehicle v)
        {
            TruckFigure t = new TruckFigure();
            GameObject go = new GameObject("Camión " + v.Id);
            go.transform.SetParent(root.transform, false);
            t.Root = go.transform;
            Material paint = Paint(TruckPaint[v.Side & 1]);
            Material dark = Paint(new Color(0.09f, 0.09f, 0.08f));
            Material woodDark = Paint(new Color(0.34f, 0.24f, 0.14f));
            Material tire = Paint(new Color(0.07f, 0.07f, 0.07f));
            Material rim = Paint(new Color(0.5f, 0.45f, 0.35f));
            Material lamp = Paint(new Color(0.95f, 0.9f, 0.6f));
            Material metal = Paint(new Color(0.5f, 0.5f, 0.46f));
            Material seat = Paint(new Color(0.28f, 0.2f, 0.12f));
            Transform r = t.Root;
            if (VintageTruckBody(t))
            {
                // La carrocería ya tiene bancos: la pose visual se ha ajustado a su altura.
                System.Collections.Generic.List<Transform> importedSpins = new System.Collections.Generic.List<Transform>();
                System.Collections.Generic.List<Transform> importedSteers = new System.Collections.Generic.List<Transform>();
                foreach (int side in new[] { -1, 1 })
                {
                    TruckWheel(r, side * 0.858f, 1.830f, 0.28f, tire, rim, true, importedSpins, importedSteers);
                    TruckWheel(r, side * 0.880f, -1.563f, 0.32f, tire, rim, false, importedSpins, importedSteers);
                }
                t.Spinning = importedSpins.ToArray();
                t.Steered = importedSteers.ToArray();
                return t;
            }
            // Reserva completa si falta el OBJ o su textura: no se deja un vehículo invisible.
            // Chasis y suelo de la caja.
            TruckBox(r, 0f, 0.62f, -0.1f, 1.6f, 0.22f, 5.7f, dark);
            TruckBox(r, 0f, 1.0f, -1.15f, 1.96f, 0.12f, 3.7f, wood);
            // Laterales de tablas (dos tablas por lado con un hueco), portón y testero.
            for (int side = -1; side <= 1; side += 2)
            {
                TruckBox(r, side * 0.95f, 1.2f, -1.15f, 0.07f, 0.24f, 3.7f, wood);
                TruckBox(r, side * 0.95f, 1.48f, -1.15f, 0.07f, 0.24f, 3.7f, woodDark);
            }
            TruckBox(r, 0f, 1.35f, -3.0f, 1.96f, 0.56f, 0.06f, woodDark);
            TruckBox(r, 0f, 1.45f, 0.7f, 1.96f, 0.75f, 0.06f, paint);
            // Bancos: dos laterales largos y uno al fondo.
            TruckBox(r, -0.65f, BedFloor + 0.42f, -0.75f, 0.45f, 0.06f, 2.9f, seat);
            TruckBox(r, 0.65f, BedFloor + 0.42f, -0.75f, 0.45f, 0.06f, 2.9f, seat);
            TruckBox(r, 0f, BedFloor + 0.42f, -2.6f, 1.0f, 0.06f, 0.4f, seat);
            // Cabina: huecos de las ventanillas y del parabrisas delimitados por marcos.
            TruckBox(r, 0f, 0.98f, 1.6f, 1.9f, 0.1f, 1.8f, dark);
            TruckBox(r, 0f, 1.65f, 0.76f, 1.9f, 1.3f, 0.06f, paint);
            for (int side = -1; side <= 1; side += 2)
            {
                TruckBox(r, side * 0.93f, 1.3f, 1.6f, 0.06f, 0.65f, 1.8f, paint);
                TruckBox(r, side * 0.93f, 1.9f, 0.78f, 0.08f, 1.15f, 0.08f, paint);
                TruckBox(r, side * 0.93f, 1.9f, 2.38f, 0.08f, 1.15f, 0.08f, paint);
            }
            TruckBox(r, 0f, 2.3f, 1.62f, 1.96f, 0.08f, 1.95f, paint);
            TruckBox(r, 0f, 2.20f, 2.42f, 1.86f, 0.10f, 0.06f, paint);
            TruckBox(r, 0f, 1.59f, 2.42f, 1.86f, 0.12f, 0.07f, paint);
            TruckBox(r, 0f, 1.3f, 2.5f, 1.9f, 0.5f, 0.1f, paint);
            // Asiento del conductor, volante y salpicadero.
            TruckBox(r, -0.45f, CabFloor + 0.38f, 1.6f, 0.55f, 0.08f, 0.5f, seat);
            TruckBox(r, 0.45f, CabFloor + 0.38f, 1.6f, 0.55f, 0.08f, 0.5f, seat);
            Part(Shapes.Disc, r, new Vector3(-0.45f, 1.62f, 2.28f), new Vector3(0.36f, 0.03f, 0.36f), dark).localRotation = Quaternion.Euler(-60f, 0f, 0f);
            // Revisión 4: salpicadero con dos relojes y palanca de cambios, para que la cabina se lea desde dentro.
            TruckBox(r, 0f, 1.5f, 2.34f, 1.8f, 0.22f, 0.12f, dark);
            for (int g = 0; g < 2; g++)
                Part(Shapes.Disc, r, new Vector3(-0.62f + g * 0.22f, 1.55f, 2.27f), new Vector3(0.14f, 0.02f, 0.14f), metal).localRotation = Quaternion.Euler(-90f, 0f, 0f);
            TruckBox(r, 0f, CabFloor + 0.35f, 1.95f, 0.05f, 0.6f, 0.05f, metal).localRotation = Quaternion.Euler(-20f, 0f, 0f);
            // Morro: capó, radiador, faros y parachoques. Más corto de lo habitual para respetar la caja de 6 m.
            TruckBox(r, 0f, 1.35f, 2.77f, 1.5f, 0.72f, 0.46f, paint);
            TruckBox(r, 0f, 1.32f, 3.0f - 0.03f, 1.1f, 0.62f, 0.05f, metal);
            TruckBox(r, 0f, 0.82f, 2.94f, 2.0f, 0.14f, 0.12f, dark);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(Shapes.Disc, r, new Vector3(side * 0.62f, 1.5f, 2.99f), new Vector3(0.26f, 0.08f, 0.26f), lamp).localRotation = Quaternion.Euler(90f, 0f, 0f);
                // Guardabarros delanteros y estribos.
                TruckBox(r, side * 0.9f, 1.03f, 2.05f, 0.42f, 0.07f, 1.0f, paint);
                TruckBox(r, side * 1.0f, 0.78f, 1.0f, 0.2f, 0.05f, 1.0f, dark);
            }
            // Lona sobre la caja en los camiones pares; los impares van descubiertos.
            if (v.Id % 2 == 0)
            {
                Material canvas = Paint(new Color(0.5f, 0.48f, 0.34f));
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 3; k++) TruckBox(r, side * 0.95f, 2.0f, -2.5f + k * 1.45f, 0.06f, 1.0f, 0.06f, woodDark);
                }
                TruckBox(r, 0f, 2.55f, -1.55f, 1.96f, 0.05f, 3.0f, canvas);
            }
            // Ruedas: delanteras directrices, traseras dobles.
            System.Collections.Generic.List<Transform> spins = new System.Collections.Generic.List<Transform>();
            System.Collections.Generic.List<Transform> steers = new System.Collections.Generic.List<Transform>();
            TruckWheel(r, -0.92f, 2.1f, 0.26f, tire, rim, true, spins, steers);
            TruckWheel(r, 0.92f, 2.1f, 0.26f, tire, rim, true, spins, steers);
            for (int side = -1; side <= 1; side += 2)
            {
                TruckWheel(r, side * 0.95f, -1.5f, 0.22f, tire, rim, false, spins, steers);
                TruckWheel(r, side * 0.68f, -1.5f, 0.22f, tire, rim, false, spins, steers);
            }
            t.Spinning = spins.ToArray();
            t.Steered = steers.ToArray();
            return t;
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
                Quaternion turn = Quaternion.Euler(0f, (float)v.Steer * Mathf.Rad2Deg, 0f);
                if (t.Clase != VehicleModel.Truck) turn = MueveLigero(t, v, dt);
                foreach (Transform w in t.Steered) w.localRotation = turn;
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

        /// <summary>Giro completo de quien va montado y, si no va en camión, dónde apoya manos y pies.</summary>
        public Quaternion RiderTurn(Soldier s, out Vector3[] puntos)
        {
            TruckFigure t = trucks[s.Riding];
            puntos = Apoyos(t, s.Seat, apoyos) ? apoyos : null;
            return t.Cuerpo != null ? t.Cuerpo.rotation : t.Root.rotation;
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
            seat = (t.Cuerpo != null ? t.Cuerpo : t.Root).TransformPoint(SeatLocal(t, s.Seat));
            yaw = t.Yaw;
            return true;
        }

        /// <summary>Punto de vista en la cabina importada o en la reserva, sin cambiar el asiento del núcleo.</summary>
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
