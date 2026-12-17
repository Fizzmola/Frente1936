using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Camiones de transporte (F03-023). Solo leen el estado del núcleo: pose, velocidad, giro del volante y
    /// asientos. Modelo procedimental low-poly de los años 30 (no hay recurso CC0 de época accesible).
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
        }

        private TruckFigure[] trucks;

        private const float WheelRadius = 0.45f;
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

        /// <summary>Posición del asiento en el modelo: x a la derecha (el núcleo mide a la izquierda), z adelante.</summary>
        private static Vector3 SeatLocal(int seat)
        {
            return new Vector3(-(float)Vehicle.SeatAcross[seat], seat == 0 ? CabFloor : BedFloor, (float)Vehicle.SeatAlong[seat]);
        }

        private void BuildTrucks(World world)
        {
            trucks = new TruckFigure[world.Vehicles.Length];
            for (int i = 0; i < trucks.Length; i++) trucks[i] = BuildTruck(world.Vehicles[i]);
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
                t.Root.rotation = Quaternion.Euler(0f, t.Yaw, 0f);
                // Ruedas: giro según la velocidad (adelante = rodar hacia delante) y volante.
                t.Roll += (float)v.Speed * dt / WheelRadius * Mathf.Rad2Deg;
                t.Roll = t.Roll % 360f;
                Quaternion roll = Quaternion.Euler(t.Roll, 0f, 0f);
                foreach (Transform w in t.Spinning) w.localRotation = roll;
                // Un giro positivo del núcleo corresponde a una guiñada positiva en Unity.
                Quaternion turn = Quaternion.Euler(0f, (float)v.Steer * Mathf.Rad2Deg, 0f);
                foreach (Transform w in t.Steered) w.localRotation = turn;
            }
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
            seat = t.Root.TransformPoint(SeatLocal(s.Seat));
            yaw = t.Yaw;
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
