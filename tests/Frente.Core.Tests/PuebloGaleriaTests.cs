using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// Mapa de pruebas con los edificios de la galería: la orden 'edificio' crea un muro alto macizo con el modelo encima,
    /// se conserva al reescribir el escenario y el pueblo queda conectado entre las bases y los tres sectores.
    /// </summary>
    public sealed class PuebloGaleriaTests
    {
        private static Scenario Load(string file = "pueblo_galeria")
        {
            string path = Path.GetFullPath("Scenarios/" + file + ".scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(path));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void EachBuildingIsATallSolidBlockWithItsModel(string file)
        {
            Scenario s = Load(file);
            Dressing[] buildings = s.Dresses.Where(d => d.Kind.StartsWith("edificio:")).ToArray();
            Assert.True(buildings.Length >= 25);
            foreach (Dressing d in s.Dresses.Where(d => d.Kind.StartsWith("decorado:")))
                Assert.DoesNotContain(s.Pieces, o => o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
            World world = s.CreateWorld();
            foreach (Dressing d in buildings)
            {
                if (d.Hollow)
                {
                    // Hueco: sus paredes reales (sin dibujo propio) están en el mundo, dentro de la huella.
                    Assert.Contains(world.Obstacles, o => o.Unseen && o.Tall && o.X0 >= d.X0 - 1.0 && o.X1 <= d.X1 + 1.0 && o.Y0 >= d.Y0 - 1.0 && o.Y1 <= d.Y1 + 1.0);
                    continue;
                }
                Assert.Contains(world.Obstacles, o => o.Tall && o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
                Assert.True(world.Collides((d.X0 + d.X1) / 2.0, (d.Y0 + d.Y1) / 2.0), d.Kind + " no es macizo");
            }
        }

        /// <summary>
        /// Las casas de la comarca se pueden pisar por dentro: desde la calle, a pasos de 0,25 m y con el cuerpo del
        /// núcleo, se llega a un punto a más de 1,5 m de dentro de la fachada en casi todas.
        /// </summary>
        [Fact]
        public void HousesCanBeEnteredFromTheStreet()
        {
            Scenario s = Load("comarca_galeria");
            World world = s.CreateWorld();
            int casas = 0, entran = 0;
            var cerradas = new System.Collections.Generic.List<string>();
            foreach (Dressing d in s.Dresses.Where(d => d.Kind.StartsWith("edificio:Casas__casa_") && d.Hollow))
            {
                casas++;
                const double step = 0.25, margin = 3.0;
                double x0 = d.X0 - margin, y0 = d.Y0 - margin;
                int nx = (int)((d.X1 - d.X0 + 2 * margin) / step), ny = (int)((d.Y1 - d.Y0 + 2 * margin) / step);
                bool[] seen = new bool[nx * ny];
                var queue = new System.Collections.Generic.Queue<int>();
                for (int i = 0; i < nx; i++)
                    foreach (int j in new[] { 0, ny - 1 })
                    {
                        int c = j * nx + i;
                        if (!seen[c] && !world.Collides(x0 + (i + 0.5) * step, y0 + (j + 0.5) * step)) { seen[c] = true; queue.Enqueue(c); }
                    }
                bool inside = false;
                while (queue.Count > 0 && !inside)
                {
                    int c = queue.Dequeue();
                    int i = c % nx, j = c / nx;
                    double x = x0 + (i + 0.5) * step, y = y0 + (j + 0.5) * step;
                    if (x > d.X0 + 1.5 && x < d.X1 - 1.5 && y > d.Y0 + 1.5 && y < d.Y1 - 1.5) inside = true;
                    foreach (int k in new[] { c - 1, c + 1, c - nx, c + nx })
                    {
                        if (k < 0 || k >= seen.Length || seen[k] || (k % nx == 0 && i == nx - 1) || (i == 0 && k == c - 1)) continue;
                        if (world.Collides(x0 + (k % nx + 0.5) * step, y0 + (k / nx + 0.5) * step)) continue;
                        seen[k] = true;
                        queue.Enqueue(k);
                    }
                }
                if (inside) entran++; else if (!cerradas.Contains(d.Kind)) cerradas.Add(d.Kind);
            }
            Assert.True(casas >= 100, "casas huecas: " + casas);
            Assert.True(entran >= casas * 0.8, entran + " de " + casas + " casas se pueden pisar; cerradas: " + string.Join(", ", cerradas));
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void BuildingsDoNotOverlapEachOther(string file)
        {
            Dressing[] b = Load(file).Dresses.Where(d => d.Kind.StartsWith("edificio:")).ToArray();
            for (int i = 0; i < b.Length; i++)
                for (int j = i + 1; j < b.Length; j++)
                {
                    bool overlap = b[i].X0 < b[j].X1 && b[j].X0 < b[i].X1 && b[i].Y0 < b[j].Y1 && b[j].Y0 < b[i].Y1;
                    Assert.False(overlap, b[i].Kind + " se solapa con " + b[j].Kind);
                }
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void BothBasesReachEverySector(string file)
        {
            Scenario s = Load(file);
            World world = s.CreateWorld();
            foreach (double bx in new[] { s.Base0, s.Base1 })
                foreach (Sector q in world.Sectors)
                {
                    int start = world.NearestFree(bx, world.Height / 2.0, 1);
                    int goal = world.NearestFree(q.X, q.Y, 1);
                    Assert.NotEmpty(new Pathfinder(world, false).Find(start, goal, 1));
                }
            foreach (ScenarioCamera camera in s.Cameras)
                if (camera.Height < 3) Assert.False(world.Collides(camera.X, camera.Y), camera.Name + " está dentro de un muro");
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void RewritingKeepsTheBuildings(string file)
        {
            Scenario s = Load(file);
            ScenarioResult again = Scenario.Read(Scenario.Write(s));
            Assert.True(again.Scenario != null, again.Error);
            Assert.Equal(s.Dresses.Count(d => d.Kind.StartsWith("edificio:")), again.Scenario.Dresses.Count(d => d.Kind.StartsWith("edificio:")));
            Assert.Equal(s.Dresses.Count(d => d.Kind.StartsWith("decorado:")), again.Scenario.Dresses.Count(d => d.Kind.StartsWith("decorado:")));
            Assert.Equal(s.Pieces.Count, again.Scenario.Pieces.Count);
        }

        /// <summary>Una casa no se planta en una cuesta, el decorado no pisa edificios y cada bandera está en llano
        /// (su suelo se dibuja plano: en una ladera quedaría flotando).</summary>
        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void BuildingsAndFlagsSitOnLevelGround(string file)
        {
            Scenario s = Load(file);
            World world = s.CreateWorld();
            Dressing[] edif = s.Dresses.Where(d => d.Kind.StartsWith("edificio:")).ToArray();
            foreach (Dressing d in edif)
            {
                double lo = double.MaxValue, hi = double.MinValue;
                for (int i = 0; i <= 4; i++)
                    for (int j = 0; j <= 4; j++)
                    {
                        double g = world.Ground(d.X0 + (d.X1 - d.X0) * i / 4.0, d.Y0 + (d.Y1 - d.Y0) * j / 4.0);
                        lo = Math.Min(lo, g);
                        hi = Math.Max(hi, g);
                    }
                Assert.True(hi - lo <= 1.2, d.Kind + " está en una cuesta de " + (hi - lo).ToString("0.0") + " m");
            }
            foreach (Dressing d in s.Dresses.Where(d => d.Kind.StartsWith("decorado:")))
                foreach (Dressing e in edif)
                    Assert.False(d.X0 < e.X1 && e.X0 < d.X1 && d.Y0 < e.Y1 && e.Y0 < d.Y1, d.Kind + " pisa " + e.Kind);
            foreach (Sector q in world.Sectors)
            {
                double lo = double.MaxValue, hi = double.MinValue;
                for (int k = 0; k < 16; k++)
                {
                    double g = world.Ground(q.X + Math.Cos(k * Math.PI / 8) * q.Radius, q.Y + Math.Sin(k * Math.PI / 8) * q.Radius);
                    lo = Math.Min(lo, g);
                    hi = Math.Max(hi, g);
                }
                Assert.True(hi - lo <= 0.5, "la bandera " + q.Name + " está en una ladera");
            }
        }

        /// <summary>
        /// Mapa grande: con la misma distancia a pie para los dos bandos, el del este ganaba 29 de 32 batallas, porque el
        /// oeste cruza más casas. El oeste sale por eso 18 m más adelante y nunca tiene el camino más largo (salvo 5 m de
        /// rejilla), pero tampoco más de 50 m de ventaja. Medidas en docs/evidence/revision-comarca/README.md.
        /// </summary>
        [Fact]
        public void TheWestWalksLessButNotByMuch()
        {
            Scenario s = Load("comarca_galeria");
            World world = s.CreateWorld();
            Func<double, string, double> walk = (bx, name) =>
            {
                Sector q = world.Sectors.First(x => x.Name == name);
                int[] p = new Pathfinder(world, false).Find(world.NearestFree(bx, world.Height / 2.0, 1), world.NearestFree(q.X, q.Y, 1), 1);
                Assert.NotEmpty(p);
                double d = 0;
                for (int i = 1; i < p.Length; i++)
                    d += Math.Sqrt(Math.Pow(world.CellX(p[i]) - world.CellX(p[i - 1]), 2) + Math.Pow(world.CellY(p[i]) - world.CellY(p[i - 1]), 2));
                return d;
            };
            foreach (string[] par in new[] { new[] { "Plaza", "Plaza" }, new[] { "Huerta", "Huerta" }, new[] { "Estacion", "Masada" }, new[] { "Bodega", "Era" } })
            {
                double rep = walk(s.Base0, par[0]), nac = walk(s.Base1, par[1]);
                Assert.True(nac - rep >= -5 && nac - rep <= 50, par[0] + " " + rep.ToString("0") + " m frente a " + par[1] + " " + nac.ToString("0") + " m");
            }
        }

        /// <summary>
        /// Lo que dibuja el juego: el firme de cada tramo (con su orilla en las carreteras) y el disco de cada unión no
        /// toca el modelo de ningún edificio (0,3 m de vuelo sobre la huella) ni los decorados, salvo el puente.
        /// </summary>
        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void StreetsDoNotRunThroughBuildings(string file)
        {
            Scenario s = Load(file);
            World world = s.CreateWorld();
            foreach (Dressing d in s.Dresses)
            {
                bool edificio = d.Kind.StartsWith("edificio:");
                if (!edificio && !(d.Kind.StartsWith("decorado:") && !d.Kind.Contains("puente"))) continue;
                double m = edificio ? 0.3 : 0.0;
                double x0 = d.X0 - m, y0 = d.Y0 - m, x1 = d.X1 + m, y1 = d.Y1 + m;
                double[][] box = { new[] { x0, y0 }, new[] { x1, y0 }, new[] { x1, y1 }, new[] { x0, y1 } };
                foreach (StreetSegment c in world.Streets)
                {
                    double orilla = c.Kind == "road" ? 0.55 : 0.0;
                    StreetSegment firme = new StreetSegment(c.Ax, c.Ay, c.Bx, c.By, c.Width + orilla, c.Kind) { JoinStart = c.JoinStart, JoinEnd = c.JoinEnd };
                    Assert.False(Geometry.ConvexOverlap(box, firme.Polygon()), d.Kind + " pisa la calle " + c.Ax + "," + c.Ay);
                    if (!c.JoinEnd) continue;
                    double dx = Math.Max(Math.Max(x0 - c.Bx, 0.0), c.Bx - x1), dy = Math.Max(Math.Max(y0 - c.By, 0.0), c.By - y1);
                    Assert.True(Math.Sqrt(dx * dx + dy * dy) >= (c.Width + orilla) / 2.0, d.Kind + " pisa la unión " + c.Bx + "," + c.By);
                }
            }
        }

        [Fact]
        public void ARotationThatIsNotAQuarterTurnIsRefused()
        {
            ScenarioResult read = Scenario.Read("version 1\nname x\nsize 50 50\nedificio Casas__casa_aragonesa 10 10 8 8 45\nsector A 25 25 5\nmode conquest\n");
            Assert.Null(read.Scenario);
            Assert.Contains("90", read.Error);
        }

        [Theory]
        [InlineData("pueblo_galeria")]
        [InlineData("comarca_galeria")]
        public void TwoMinutesOfBattleRunAndSomeoneTakesASector(string file)
        {
            Simulation sim = Load(file).Start();
            for (int i = 0; i < 120 * Simulation.TicksPerSecond && !sim.Finished; i++) sim.Step();
            Assert.True(sim.SectorsOwned(0) + sim.SectorsOwned(1) > 0, "nadie ha tomado un sector en dos minutos");
        }
    }
}
