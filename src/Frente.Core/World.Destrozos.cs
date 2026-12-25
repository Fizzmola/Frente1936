using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Hoyo que deja una explosión fuerte. Agachado dentro se está algo más a cubierto.</summary>
    public sealed class Crater
    {
        public const int Most = 160;
        /// <summary>Hondura en el centro por metro de radio.</summary>
        public const double Steep = 0.3;
        public double X, Y, Radius;

        /// <summary>Cuánto baja el suelo ahí: un cuenco, sin pasar de lo que se cava en tierra.</summary>
        public double DepthAt(double x, double y)
        {
            double t = ((x - X) * (x - X) + (y - Y) * (y - Y)) / (Radius * Radius);
            return t >= 1.0 ? 0.0 : Radius * Steep * (1.0 - t);
        }

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            Radius = c.Real(Radius);
        }
    }

    /// <summary>Lo que cambia del mapa en la partida: casas derruidas, árboles tumbados y hoyos. Y las zonas de salida de cada bando.</summary>
    public sealed partial class World
    {
        /// <summary>x, y, radio y bando. Los del otro bando no entran.</summary>
        public double[][] SafeZones = new double[0][];

        /// <summary>Zona de salida de ese bando que contiene el punto, o null.</summary>
        public double[] SafeZoneAt(double x, double y, int side)
        {
            foreach (double[] z in SafeZones)
                if ((int)z[3] == side && (x - z[0]) * (x - z[0]) + (y - z[1]) * (y - z[1]) < z[2] * z[2]) return z;
            return null;
        }

        // ---- casas ----

        private Obstacle[][] plantaBodies = new Obstacle[0][];
        /// <summary>Daño acumulado de cada casa y si ya se vino abajo. En el orden de Plantas.</summary>
        public double[] PlantaDamage = new double[0];
        public bool[] PlantaRuined = new bool[0];
        /// <summary>Tocada: sigue en pie, pero con el tejado abierto. Se deduce del daño.</summary>
        public bool[] PlantaHurt = new bool[0];

        public void SetPlantaBodies(Obstacle[][] bodies)
        {
            plantaBodies = bodies;
            PlantaDamage = new double[bodies.Length];
            PlantaRuined = new bool[bodies.Length];
            PlantaHurt = new bool[bodies.Length];
        }

        /// <summary>Lo que aguanta: más cuanto mayor es; la iglesia y las torres, mucho.</summary>
        public double PlantaHealth(int i)
        {
            Planta p = plantas[i];
            double area = Math.Min(400.0, Math.Abs(Polygon.SignedArea(p.Points)));
            return (420.0 + area * 3.2 + p.Eaves * 25.0) * (p.Style == "silleria" || p.Style == "campanario" ? 3.0 : 1.0);
        }

        /// <summary>La casa se viene abajo: queda el arranque de los muros, que protege pero deja ver, y ya no hay techo.</summary>
        public void RuinPlanta(int i)
        {
            if (PlantaRuined[i]) return;
            PlantaRuined[i] = true;
            Hold();
            foreach (Obstacle o in plantaBodies[i]) SetLowered(o, true);
            Release();
            Edificios[houses.Length + i].Ruined = true;
        }

        private void RaisePlanta(int i)
        {
            if (!PlantaRuined[i]) return;
            PlantaRuined[i] = false;
            Hold();
            foreach (Obstacle o in plantaBodies[i]) SetLowered(o, false);
            Release();
            Edificios[houses.Length + i].Ruined = false;
        }

        // ---- tapias y trastos ----

        private Obstacle[][] tapiaBodies = new Obstacle[0][], muebleBodies = new Obstacle[0][];
        /// <summary>Daño de cada trozo de tapia, en el orden de Tapias, y de cada mueble.</summary>
        public double[][] TapiaDamage = new double[0][];
        public double[] MuebleDamage = new double[0];

        public void SetLooseBodies(Obstacle[][] fences, Obstacle[][] things)
        {
            tapiaBodies = fences;
            muebleBodies = things;
            TapiaDamage = new double[fences.Length][];
            for (int i = 0; i < fences.Length; i++) TapiaDamage[i] = new double[fences[i].Length];
            MuebleDamage = new double[things.Length];
        }

        /// <summary>0 entera, 1 rota a media altura (protege agachado), 2 por los suelos.</summary>
        public int TapiaState(int i, int piece)
        {
            double damage = TapiaDamage[i][piece], health = Tapias[i].Health;
            return damage < health ? 0 : Tapias[i].Height >= Tapia.TallFrom && damage < health * 2.2 ? 1 : 2;
        }

        public bool MuebleBroken(int i) { return MuebleDamage[i] >= Muebles[i].Health; }

        private void SettleTapia(int i, int piece)
        {
            int state = TapiaState(i, piece);
            SetLowered(tapiaBodies[i][piece], state == 1);
            SetOpen(tapiaBodies[i][piece], state == 2);
        }

        private void SettleMueble(int i)
        {
            foreach (Obstacle o in muebleBodies[i]) SetOpen(o, MuebleBroken(i));
        }

        /// <summary>
        /// Rompe tapias y trastos a esa distancia. 'power' es el daño en el centro. Devuelve en 'broken' lo que ha cambiado: el índice de
        /// la tapia o, en negativo, -1 menos el del mueble.
        /// </summary>
        public void HurtLoose(double x, double y, double reach, double power, List<int> broken)
        {
            broken.Clear();
            Hold();
            for (int i = 0; i < tapiaBodies.Length; i++)
            {
                if (Tapias[i].Kind == "cortado") continue;
                for (int k = 0; k < tapiaBodies[i].Length; k++)
                {
                    Obstacle o = tapiaBodies[i][k];
                    if (o.Open || x < o.X0 - reach || x > o.X1 + reach || y < o.Y0 - reach || y > o.Y1 + reach) continue;
                    double d = o.Distance(x, y);
                    if (d >= reach) continue;
                    int before = TapiaState(i, k);
                    TapiaDamage[i][k] += power * (d < 1.0 ? 1.0 : 1.0 - (d - 1.0) / Math.Max(0.1, reach - 1.0));
                    if (TapiaState(i, k) == before) continue;
                    SettleTapia(i, k);
                    broken.Add(i);
                }
            }
            for (int i = 0; i < Muebles.Length && i < MuebleDamage.Length; i++)
            {
                Mueble m = Muebles[i];
                double r = reach + Math.Max(m.Width, m.Depth) / 2.0, dx = m.X - x, dy = m.Y - y, d = Math.Sqrt(dx * dx + dy * dy);
                if (d >= r || !m.Breaks || MuebleBroken(i)) continue;
                MuebleDamage[i] += power * Math.Min(1.0, 1.3 * (1.0 - d / r));
                if (!MuebleBroken(i)) continue;
                SettleMueble(i);
                broken.Add(-1 - i);
            }
            Release();
        }

        private void SyncLoose(StateCodec c)
        {
            if (c.Writing())
            {
                List<double[]> hurt = new List<double[]>();
                for (int i = 0; i < TapiaDamage.Length; i++)
                    for (int k = 0; k < TapiaDamage[i].Length; k++) if (TapiaDamage[i][k] > 0.0) hurt.Add(new double[] { i, k, TapiaDamage[i][k] });
                for (int i = 0; i < MuebleDamage.Length; i++) if (MuebleDamage[i] > 0.0) hurt.Add(new double[] { i, -1, MuebleDamage[i] });
                c.Whole(hurt.Count);
                foreach (double[] h in hurt) { c.Whole((int)h[0]); c.Whole((int)h[1]); c.Real(h[2]); }
                return;
            }
            for (int i = 0; i < TapiaDamage.Length; i++)
                for (int k = 0; k < TapiaDamage[i].Length; k++) if (TapiaDamage[i][k] > 0.0) { TapiaDamage[i][k] = 0.0; SettleTapia(i, k); }
            for (int i = 0; i < MuebleDamage.Length; i++) if (MuebleDamage[i] > 0.0) { MuebleDamage[i] = 0.0; SettleMueble(i); }
            int count = c.Whole(0);
            for (int n = 0; n < count; n++)
            {
                int i = c.Whole(0), k = c.Whole(0);
                double damage = c.Real(0.0);
                if (k < 0 && i >= 0 && i < MuebleDamage.Length) { MuebleDamage[i] = damage; SettleMueble(i); }
                else if (k >= 0 && i >= 0 && i < TapiaDamage.Length && k < TapiaDamage[i].Length) { TapiaDamage[i][k] = damage; SettleTapia(i, k); }
            }
        }

        // ---- árboles ----

        private const double TreeZone = 16.0;
        /// <summary>x, y y radio de copa, como en el escenario.</summary>
        public double[][] Trees = new double[0][];
        private int[] treeFirst, treeNext;
        private int treeColumns, treeRows;
        /// <summary>Árboles tumbados: índice y rumbo de la caída.</summary>
        public readonly Dictionary<int, double> Fallen = new Dictionary<int, double>();

        public void SetTrees(List<double[]> trees)
        {
            Trees = trees.ToArray();
            treeColumns = (int)(Width / TreeZone) + 1;
            treeRows = (int)(Height / TreeZone) + 1;
            treeFirst = new int[treeColumns * treeRows];
            treeNext = new int[Trees.Length];
            for (int i = 0; i < treeFirst.Length; i++) treeFirst[i] = -1;
            for (int i = Trees.Length - 1; i >= 0; i--)
            {
                int c = Math.Max(0, Math.Min(treeColumns - 1, (int)(Trees[i][0] / TreeZone))), r = Math.Max(0, Math.Min(treeRows - 1, (int)(Trees[i][1] / TreeZone)));
                treeNext[i] = treeFirst[r * treeColumns + c];
                treeFirst[r * treeColumns + c] = i;
            }
        }

        /// <summary>Radio del tronco según la copa.</summary>
        public static double Trunk(double crown) { return 0.08 + 0.05 * crown; }

        /// <summary>Árboles en pie con el tronco a menos de 'reach' del punto.</summary>
        public void TreesNear(double x, double y, double reach, List<int> found)
        {
            found.Clear();
            if (Trees.Length == 0) return;
            int c0 = Math.Max(0, (int)((x - reach) / TreeZone)), c1 = Math.Min(treeColumns - 1, (int)((x + reach) / TreeZone));
            int r0 = Math.Max(0, (int)((y - reach) / TreeZone)), r1 = Math.Min(treeRows - 1, (int)((y + reach) / TreeZone));
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                    for (int i = treeFirst[r * treeColumns + c]; i >= 0; i = treeNext[i])
                    {
                        double dx = Trees[i][0] - x, dy = Trees[i][1] - y;
                        if (dx * dx + dy * dy < reach * reach && !Fallen.ContainsKey(i)) found.Add(i);
                    }
        }

        // ---- hoyos ----

        public readonly List<Crater> Craters = new List<Crater>();

        // Por cuadros de 16 m. Se cambia entero, nunca se retoca: la vista lee el suelo desde otro hilo.
        private const double PitZone = 16.0;
        private Dictionary<int, Crater[]> pits;

        private static int PitKey(double x, double y) { return (int)(y / PitZone) * 100000 + (int)(x / PitZone); }

        /// <summary>Hay que llamarlo siempre que cambien los hoyos: el suelo se hunde con ellos.</summary>
        public void SinkCraters()
        {
            if (Craters.Count == 0) { pits = null; return; }
            Dictionary<int, List<Crater>> by = new Dictionary<int, List<Crater>>();
            foreach (Crater k in Craters)
                for (int c = (int)(Math.Max(0.0, k.X - k.Radius) / PitZone); c <= (int)((k.X + k.Radius) / PitZone); c++)
                    for (int r = (int)(Math.Max(0.0, k.Y - k.Radius) / PitZone); r <= (int)((k.Y + k.Radius) / PitZone); r++)
                    {
                        List<Crater> l;
                        if (!by.TryGetValue(r * 100000 + c, out l)) by[r * 100000 + c] = l = new List<Crater>();
                        l.Add(new Crater { X = k.X, Y = k.Y, Radius = k.Radius });
                    }
            Dictionary<int, Crater[]> done = new Dictionary<int, Crater[]>();
            foreach (KeyValuePair<int, List<Crater>> p in by) done[p.Key] = p.Value.ToArray();
            pits = done;
        }

        /// <summary>Lo que los hoyos bajan el suelo en ese punto. Dos que se pisan no se suman: manda el más hondo.</summary>
        public double PitAt(double x, double y)
        {
            Dictionary<int, Crater[]> now = pits;
            Crater[] near;
            if (now == null || !now.TryGetValue(PitKey(x, y), out near)) return 0.0;
            double deep = 0.0;
            foreach (Crater k in near) deep = Math.Max(deep, k.DepthAt(x, y));
            return deep;
        }

        public bool InCrater(double x, double y)
        {
            foreach (Crater k in Craters)
                if ((x - k.X) * (x - k.X) + (y - k.Y) * (y - k.Y) < k.Radius * k.Radius) return true;
            return false;
        }

        // ---- proyectiles ----

        /// <summary>Algo macizo a esa altura sobre el suelo: un muro, una casa hasta su alero o un parapeto.</summary>
        public bool SolidAt(double x, double y, double above)
        {
            if (x < 0.0 || y < 0.0 || x >= Width || y >= Height) return false;
            foreach (Obstacle o in zones[Zone(x, y)])
            {
                if (o.Open || o.PedestrianOnly || o.Water) continue;
                double top = !o.Tall ? 1.0 : o.Top > 0.0 ? o.Top + 1.0 : 3.0;
                if (above < top && o.Near(x, y, 0.02)) return true;
            }
            return false;
        }

        public void SyncDamage(StateCodec c)
        {
            int count = c.Whole(PlantaDamage.Length);
            for (int i = 0; i < count; i++)
            {
                bool mine = i < PlantaDamage.Length;
                double damage = c.Real(mine ? PlantaDamage[i] : 0.0);
                bool ruined = c.Flag(mine && PlantaRuined[i]);
                if (c.Writing() || !mine) continue;
                PlantaDamage[i] = damage;
                PlantaHurt[i] = damage >= PlantaHealth(i) * 0.4;
                if (ruined) RuinPlanta(i);
                else RaisePlanta(i);
            }
            int fallen = c.Whole(Fallen.Count);
            if (c.Writing())
            {
                List<int> keys = new List<int>(Fallen.Keys);
                keys.Sort();
                foreach (int k in keys) { c.Whole(k); c.Real(Fallen[k]); }
            }
            else
            {
                Fallen.Clear();
                for (int i = 0; i < fallen; i++)
                {
                    int k = c.Whole(0);
                    Fallen[k] = c.Real(0.0);
                }
            }
            int holes = c.Whole(Craters.Count);
            if (!c.Writing())
            {
                Craters.Clear();
                for (int i = 0; i < holes && i < Crater.Most; i++) Craters.Add(new Crater());
            }
            foreach (Crater k in Craters) k.Sync(c);
            if (!c.Writing()) SinkCraters();
            if (c.FormatVersion >= 27) SyncLoose(c);
        }
    }
}
