using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Hoyo que deja una explosión fuerte. Agachado dentro se está algo más a cubierto.</summary>
    public sealed class Crater
    {
        public const int Most = 80;
        public double X, Y, Radius;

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

        public void SetPlantaBodies(Obstacle[][] bodies)
        {
            plantaBodies = bodies;
            PlantaDamage = new double[bodies.Length];
            PlantaRuined = new bool[bodies.Length];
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
            foreach (Obstacle o in plantaBodies[i]) SetLowered(o, true);
            Edificios[houses.Length + i].Ruined = true;
        }

        private void RaisePlanta(int i)
        {
            if (!PlantaRuined[i]) return;
            PlantaRuined[i] = false;
            foreach (Obstacle o in plantaBodies[i]) SetLowered(o, false);
            Edificios[houses.Length + i].Ruined = false;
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
        }
    }
}
