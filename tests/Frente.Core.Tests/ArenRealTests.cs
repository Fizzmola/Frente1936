using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Arén con sus plantas reales: edificios girados, relieve medido, callejones y casas con puerta.</summary>
    public class ArenRealTests
    {
        private static readonly Lazy<Scenario> Town = new Lazy<Scenario>(() => Read("aren_real.scenario"));

        private static Scenario Read(string file)
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game", "Assets"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(folder, file)), name => File.ReadAllText(Path.Combine(folder, name)));
            Assert.Equal("", read.Error);
            return read.Scenario;
        }

        private const string Base = "version 1\nname Prueba\nsize 60 60\nsector A 30 50 5\nforce 0 2 0\nforce 1 2 0\n";

        [Fact]
        public void EscribirYLeerConservaElPueblo()
        {
            string text = Scenario.Write(Town.Value);
            ScenarioResult again = Scenario.Read(text);
            Assert.Equal("", again.Error);
            Assert.Equal(text, Scenario.Write(again.Scenario));
            Assert.Equal(Town.Value.Plantas.Count, again.Scenario.Plantas.Count);
            World a = Town.Value.CreateWorld(), b = again.Scenario.CreateWorld();
            for (int cell = 0; cell < a.Columns * a.Rows; cell++) Assert.Equal(a.IsFree(cell), b.IsFree(cell));
            Assert.Equal(a.Ground(210.3, 201.7), b.Ground(210.3, 201.7), 9);
        }

        [Fact]
        public void SeLlegaATodasLasCallesDesdeLasDosBases()
        {
            World w = Town.Value.CreateWorld();
            bool[] seen = new bool[w.Columns * w.Rows];
            int[] queue = new int[seen.Length];
            int head = 0, tail = 0;
            queue[tail++] = w.NearestFree(w.BaseX[0], w.BaseMiddle(0), 1);
            seen[queue[0]] = true;
            while (head < tail)
            {
                int cell = queue[head++];
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if ((dx == 0 && dy == 0) || !w.Linked(cell, dx, dy)) continue;
                        int next = cell + dy * w.Columns + dx;
                        if (seen[next]) continue;
                        seen[next] = true;
                        queue[tail++] = next;
                    }
            }
            Assert.True(seen[w.NearestFree(w.BaseX[1], w.BaseMiddle(1), 1)], "las bases no se comunican");
            int paved = 0, reached = 0;
            string lost = "";
            for (int cell = 0; cell < seen.Length; cell++)
            {
                if (!w.IsFree(cell) || w.Paving[(int)w.CellY(cell) * (int)w.Width + (int)w.CellX(cell)] == 0) continue;
                paved++;
                if (seen[cell]) reached++;
                else lost += " " + w.CellX(cell).ToString("0") + "," + w.CellY(cell).ToString("0");
            }
            Assert.True(paved > 1500, "calle con paso: " + paved);
            Assert.True(reached >= paved * 0.985, reached + " de " + paved + " casillas de calle; faltan" + lost);
        }

        [Fact]
        public void ElMapaGrandeEsElPuebloCorridoAlSurYSeCruzaEntero()
        {
            Scenario big = Read("aren_sobrecastell.scenario");
            World a = Town.Value.CreateWorld(), b = big.CreateWorld();
            Assert.Equal("", Scenario.Read(Scenario.Write(big)).Error);
            double south = b.Height - a.Height;
            Assert.Equal(1000.0, south);
            // Edificios, alturas y calles del pueblo, los mismos y en el mismo sitio.
            int north = b.Plantas.Length - a.Plantas.Length;
            // Las hileras de Sobrecastell y las granjas de las afueras, partidas en casas.
            Assert.Equal(72, north);
            for (int i = 0; i < a.Plantas.Length; i++)
            {
                Assert.Equal(a.Plantas[i].X0, b.Plantas[north + i].X0, 6);
                Assert.Equal(a.Plantas[i].Y0 + south, b.Plantas[north + i].Y0, 6);
                Assert.Equal(a.Plantas[i].Eaves, b.Plantas[north + i].Eaves);
            }
            for (double y = 1; y < a.Height; y += 7)
                for (double x = 1; x < a.Width; x += 7)
                {
                    Assert.Equal(a.Ground(x, y), b.Ground(x, y + south), 6);
                    Assert.Equal(a.Paving[(int)y * (int)a.Width + (int)x], b.Paving[(int)(y + south) * (int)b.Width + (int)x]);
                }
            // Sin escalón en la junta.
            for (double x = 1; x < a.Width; x += 3) Assert.True(Math.Abs(b.Ground(x, south - 2) - b.Ground(x, south)) < 3.0, "escalón en " + x);
            Assert.Empty(Scenario.Unreachable(b));
            Pathfinder finder = new Pathfinder(b);
            int from = b.NearestFree(b.BaseX[0], b.BaseMiddle(0), 1);
            foreach (Sector s in b.Sectors) Assert.True(finder.Find(from, b.NearestFree(s.X, s.Y, 1), 1).Length > 0, "no se llega a " + s.Name);
        }

        [Fact]
        public void ElMapaDeBerganuyEsElPuebloCorridoAlEsteYSeCruzaEntero()
        {
            Scenario big = Read("aren_berganuy.scenario");
            World a = Town.Value.CreateWorld(), b = big.CreateWorld();
            Assert.Equal("", Scenario.Read(Scenario.Write(big)).Error);
            double east = b.Width - a.Width;
            Assert.Equal(3100.0, east);
            Assert.Equal(a.Height, b.Height);
            // Edificios, alturas y calles del pueblo, los mismos y en el mismo sitio.
            int west = b.Plantas.Length - a.Plantas.Length;
            Assert.Equal(44, west);
            for (int i = 0; i < a.Plantas.Length; i++)
            {
                Assert.Equal(a.Plantas[i].X0 + east, b.Plantas[west + i].X0, 6);
                Assert.Equal(a.Plantas[i].Y0, b.Plantas[west + i].Y0, 6);
                Assert.Equal(a.Plantas[i].Eaves, b.Plantas[west + i].Eaves);
            }
            for (double y = 1; y < a.Height; y += 7)
                for (double x = 1; x < a.Width; x += 7)
                {
                    Assert.Equal(a.Ground(x, y), b.Ground(x + east, y), 6);
                    Assert.Equal(a.Paving[(int)y * (int)a.Width + (int)x], b.Paving[(int)y * (int)b.Width + (int)(x + east)]);
                }
            // Sin escalón en la junta.
            for (double y = 1; y < a.Height; y += 3) Assert.True(Math.Abs(b.Ground(east - 2, y) - b.Ground(east, y)) < 3.0, "escalón en " + y);
            Assert.Empty(Scenario.Unreachable(b));
            Pathfinder finder = new Pathfinder(b);
            int from = b.NearestFree(b.BaseX[0], b.BaseMiddle(0), 1);
            foreach (Sector s in b.Sectors) Assert.True(finder.Find(from, b.NearestFree(s.X, s.Y, 1), 1).Length > 0, "no se llega a " + s.Name);
        }

        [Fact]
        public void DesplazaExplicaLoQueNoSabeCorrer()
        {
            Scenario e = Scenario.Read("version 1\nname Prueba\nsize 90 60\ndesplaza 0 40\nsector A 30 20 5\ntapia 1 10 10 20 12\nmueble roca 12 14 1 1 0\ndesplaza 0\nsector B 30 20 5\nforce 0 2 0\nforce 1 2 0\n").Scenario;
            Assert.Equal(70.0, e.Sectors[0].X);
            Assert.Equal(20.0, e.Sectors[0].Y);
            Assert.Equal(30.0, e.Sectors[1].X);
            Assert.Equal(new[] { 50.0, 10.0, 60.0, 12.0 }, e.Tapias[0].Points);
            Assert.Equal(52.0, e.Muebles[0].X);
            Assert.Contains("desplaza", Scenario.Read(Base + "desplaza 0 9000\n").Error);
            Assert.Contains("desplaza", Scenario.Read(Base + "desplaza 10\nwall 1 1 5 5\n").Error);
            Scenario s = Scenario.Read("version 1\nname Prueba\nsize 60 90\ndesplaza 30\nsector A 30 20 5\ntapia 1 10 10 20 12\ndesplaza 0\nsector B 30 20 5\nforce 0 2 0\nforce 1 2 0\n").Scenario;
            Assert.Equal(50.0, s.Sectors[0].Y);
            Assert.Equal(20.0, s.Sectors[1].Y);
            Assert.Equal(42.0, s.Tapias[0].Points[3]);
        }

        [Fact]
        public void LasCasasConPuertaTienenElSueloLlanoYSeEntraEnElPaso()
        {
            World w = Town.Value.CreateWorld();
            int hollow = 0;
            foreach (Planta p in w.Plantas)
            {
                if (!p.Hollow) continue;
                hollow++;
                double[] sill = p.AtDoor(0.2);
                Assert.False(w.Collides(sill[0], sill[1]));
                double low = 1e9, high = -1e9;
                for (double y = p.Y0; y < p.Y1; y += 0.5)
                    for (double x = p.X0; x < p.X1; x += 0.5)
                    {
                        if (!p.Contains(x, y)) continue;
                        low = Math.Min(low, w.Ground(x, y));
                        high = Math.Max(high, w.Ground(x, y));
                    }
                Assert.True(high - low < 0.35, "suelo en rampa junto a " + sill[0] + " " + sill[1] + ": " + (high - low));
                double[] outside = p.AtDoor(-1.0), inside = p.AtDoor(1.0);
                Assert.True(w.LineOfSight(outside[0], outside[1], inside[0], inside[1]));
            }
            Assert.True(hollow >= 20, "casas con puerta: " + hollow);
        }

        [Fact]
        public void UnaPlantaRectaSeComportaComoUnaCaja()
        {
            Obstacle box = new Obstacle(10, 10, 20, 16, true), planta = new Obstacle(new double[] { 10, 10, 20, 10, 20, 16, 10, 16 }, true);
            Random random = new Random(7);
            for (int i = 0; i < 20000; i++)
            {
                double ax = random.NextDouble() * 30, ay = random.NextDouble() * 30, bx = random.NextDouble() * 30, by = random.NextDouble() * 30;
                Assert.Equal(box.Enter(ax, ay, bx, by), planta.Enter(ax, ay, bx, by), 6);
                Assert.Equal(box.Distance(ax, ay), planta.Distance(ax, ay), 6);
                // Con margen solo cambian las esquinas: la caja las deja en punta y la planta, redondas.
                if (planta.Enter(ax, ay, bx, by, 0.5) <= 1.0) Assert.True(box.Enter(ax, ay, bx, by, 0.5) <= 1.0);
            }
        }

        [Fact]
        public void LaVistaPorZonasEsLaDeRecorrerlosTodos()
        {
            World w = Town.Value.CreateWorld();
            Random random = new Random(11);
            int hidden = 0;
            for (int i = 0; i < 4000; i++)
            {
                double ax = random.NextDouble() * w.Width, ay = random.NextDouble() * w.Height;
                double bx = Math.Max(0, Math.Min(w.Width, ax + random.NextDouble() * 160 - 80)), by = Math.Max(0, Math.Min(w.Height, ay + random.NextDouble() * 160 - 80));
                double nearest = 1.0;
                foreach (Obstacle o in w.Obstacles)
                    if (o.Tall && !o.Open) nearest = Math.Min(nearest, o.Enter(ax, ay, bx, by));
                double length = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                Assert.Equal(nearest * length, w.Reach(ax, ay, (bx - ax) / length, (by - ay) / length, length), 6);
                if (nearest < 1.0)
                {
                    hidden++;
                    Assert.False(w.LineOfSight(ax, ay, bx, by));
                }
            }
            Assert.InRange(hidden, 500, 3900);
        }

        [Fact]
        public void EnOblicuoContraUnaFachadaGiradaSeResbala()
        {
            World w = Scenario.Read(Base + "solar revoco 6 20 30 30 20 40 30 30 40\n").Scenario.CreateWorld();
            // Fachada a 45 grados: el empujón hacia el sur choca por los dos ejes, pero avanza a lo largo.
            double[] slide = w.Slide(24.6, 24.7, 0.02, 0.15);
            Assert.NotNull(slide);
            Assert.True(Math.Sqrt(slide[0] * slide[0] + slide[1] * slide[1]) > 0.05);
            Assert.False(w.Collides(24.6 + slide[0], 24.7 + slide[1]));
        }

        [Theory]
        [InlineData("solar revoco 6 20 40 30 40 30 20 20 20", "sentido de las agujas")]
        [InlineData("casa revoco 6 9@3 20 20 30 20 30 40 20 40", "lado que no existe")]
        [InlineData("casa revoco 6 0@0.2 20 20 30 20 30 40 20 40", "no cabe")]
        [InlineData("solar barro 6 20 20 30 20 30 40 20 40", "se esperaba")]
        [InlineData("solar revoco 6 50 20 70 20 70 40 50 40", "fuera del mapa")]
        [InlineData("tapia 2 10 10", "se esperaba")]
        [InlineData("ruina 2 9 10 10 20 10", "se esperaba: ruina")]
        [InlineData("ruina 2 1 10 10 10 10", "repite un punto")]
        [InlineData("cortado 10 10", "se esperaba: cortado")]
        [InlineData("base 5 55 30 40", "franja de despliegue")]
        [InlineData("cotas 1 2 3", "filas de 'cotas'")]
        [InlineData("symmetry 180\ntapia 2 10 10 20 10", "symmetry")]
        public void ExplicaLosErrores(string order, string expected)
        {
            Assert.Contains(expected, Scenario.Read(Base + order + "\n").Error);
        }

        [Fact]
        public void ElCortadoNoSeCruzaPeroDejaVerYLaRuinaTapaSegunSuAltura()
        {
            World w = Scenario.Read(Base + "cortado 0 20 60 20\nruina 2.5 1.5 10 35 25 35\nruina 0.8 1.5 35 35 50 35\n").Scenario.CreateWorld();
            Assert.Empty(new Pathfinder(w).Find(w.CellAt(30, 10), w.CellAt(30, 30), 1));
            Assert.True(w.LineOfSight(30, 10, 30, 30));
            Assert.False(w.LineOfSight(18, 30, 18, 40));
            Assert.True(w.LineOfSight(42, 30, 42, 40));
            Assert.True(w.Collides(18, 35.6));
            Assert.False(w.Collides(18, 36.5));
        }

        [Fact]
        public void SeSubeAlCastilloYNadieDespliegaTrasElBarranco()
        {
            Simulation sim = Read("aren_real.scenario").Start();
            World w = sim.World;
            Sector castle = w.Sectors[w.Sectors.Length - 1];
            Assert.Equal("Castillo", castle.Name);
            int ruins = 0;
            foreach (Tapia t in w.Tapias) if (t.Kind == "ruina") ruins++;
            Assert.True(ruins > 100, "trozos de ruina: " + ruins);
            Pathfinder finder = new Pathfinder(w);
            int goal = w.NearestFree(castle.X, castle.Y, 1), church = w.NearestFree(410, 113, 1);
            Assert.NotEmpty(finder.Find(goal, church, 1));
            foreach (Soldier s in sim.Soldiers)
                Assert.True(finder.Find(w.NearestFree(s.X, s.Y, 1), goal, 1).Length > 0, "sin camino al castillo desde " + s.X + " " + s.Y);
        }

        [Fact]
        public void SePasaPorDebajoDelArcoEntreLaIglesiaYLaCalleDelSol()
        {
            World w = Town.Value.CreateWorld();
            int[] path = new Pathfinder(w).Find(w.NearestFree(291, 301, 1), w.NearestFree(299, 315, 1), 1);
            Assert.NotEmpty(path);
            // En línea recta son 16 m; rodeando la manzana, bastante más del doble.
            double walked = 0;
            for (int i = 1; i < path.Length; i++)
                walked += Math.Sqrt(Math.Pow(w.CellX(path[i]) - w.CellX(path[i - 1]), 2) + Math.Pow(w.CellY(path[i]) - w.CellY(path[i - 1]), 2));
            Assert.True(walked < 30, "el pasadizo no se cruza: rodeo de " + walked + " m");
        }

        [Fact]
        public void ElSoportalSePisaEntreLosPilaresYTapaDetras()
        {
            Scenario s = Scenario.Read(Base + "soportal mamposteria 8 2@3@2.8 20 20 40 20 40 30 20 30\n").Scenario;
            World w = s.CreateWorld();
            Assert.False(w.Collides(26.6, 28.6));
            Assert.False(w.Collides(33.4, 28.6));
            Assert.True(w.Collides(39.6, 29.6));
            Assert.True(w.Collides(20.4, 29.6));
            Assert.True(w.Collides(30, 24));
            Assert.False(w.LineOfSight(30, 15, 30, 35));
            Assert.Contains("soportal mamposteria 8 2@3@2.8", Scenario.Write(s));
        }

        [Theory]
        [InlineData(242, 218.5, 252.5, 236.5, 26)]    // Arco de Simó: Calle Mayor - San Martín
        [InlineData(226.5, 172.8, 239, 172, 18)]      // Calle Castillo
        [InlineData(182, 213, 196, 216.5, 20)]        // Entrada de poniente a la Plaza Mayor
        public void SeCruzanLosPasadizosDelCasco(double ax, double ay, double bx, double by, double most)
        {
            World w = Town.Value.CreateWorld();
            int[] path = new Pathfinder(w).Find(w.NearestFree(ax, ay, 1), w.NearestFree(bx, by, 1), 1);
            Assert.NotEmpty(path);
            double walked = 0;
            for (int i = 1; i < path.Length; i++)
                walked += Math.Sqrt(Math.Pow(w.CellX(path[i]) - w.CellX(path[i - 1]), 2) + Math.Pow(w.CellY(path[i]) - w.CellY(path[i - 1]), 2));
            Assert.True(walked < most, "rodeo de " + walked + " m");
        }

        [Fact]
        public void SePasaBajoLosArcosVoladosYSeCabeEnLosSoportales()
        {
            World w = Town.Value.CreateWorld();
            int arches = 0;
            foreach (Mueble m in w.Muebles)
            {
                if (m.Kind != "arco") continue;
                arches++;
                Assert.False(m.Solid);
                Assert.False(w.Collides(m.X, m.Y), "arco cegado en " + m.X + " " + m.Y);
            }
            Assert.Equal(8, arches);
            foreach (Planta p in w.Plantas)
            {
                if (!p.Arcade) continue;
                double[] s = p.Side(p.DoorEdge);
                double bay = (s[4] - Planta.Pillar) / p.Arches, along = Planta.Pillar / 2.0 + bay / 2.0;
                Assert.False(w.Collides(s[0] + s[2] * along - s[3] * 1.2, s[1] + s[3] * along + s[2] * 1.2), "soportal cegado en " + s[0] + " " + s[1]);
            }
        }

        [Fact]
        public void LaParcelaDeCuatroEsquinasSeLeeSeEscribeYSePisa()
        {
            Scenario s = Scenario.Read(Base + "parcela trigo 20 20 60 22 58 40 22 38\n").Scenario;
            Assert.Equal(8, s.Muebles[0].Corners.Length);
            Assert.False(s.Muebles[0].Solid);
            string written = Scenario.Write(s);
            Assert.Contains("parcela trigo 20", written);
            Assert.Equal(written, Scenario.Write(Scenario.Read(written).Scenario));
            Assert.Contains("convexa", Scenario.Read(Base + "parcela trigo 20 20 22 38 58 40 60 22\n").Error);
            Assert.Contains("se esperaba: parcela", Scenario.Read(Base + "parcela banco 20 20 60 22 58 40 22 38\n").Error);
        }
        [Fact]
        public void ElRemateDelSoportalSeLeeYSeEscribe()
        {
            Scenario s = Scenario.Read(Base + "soportal mamposteria 8 2@3@2.8@apuntado 20 20 40 20 40 30 20 30\n").Scenario;
            Assert.Equal("apuntado", s.Plantas[0].Shape);
            string written = Scenario.Write(s);
            Assert.True(written.Contains("2@3@2.800@apuntado "), written);
            Assert.Null(Scenario.Read(Base + "soportal mamposteria 8 2@3@2.8@torcido 20 20 40 20 40 30 20 30\n").Scenario);
        }

        [Fact]
        public void SeEntraEnElHuertoPorLaVerjaYEnLosSoportalesDeLaPlaza()
        {
            World w = Town.Value.CreateWorld();
            Pathfinder finder = new Pathfinder(w);
            int road = w.NearestFree(214, 287, 1), garden = w.NearestFree(227.5, 280.5, 1), square = w.NearestFree(205, 198, 1), porch = w.NearestFree(215.4, 192.2, 1);
            int[] path = finder.Find(road, garden, 1);
            Assert.NotEmpty(path);
            Assert.True(path.Length < 20, "se rodea la tapia: " + path.Length + " casillas");
            Assert.True(Math.Abs(w.CellX(porch) - 215.4) < 2 && w.CellY(porch) < 193.6, "no se cabe bajo los arcos");
            Assert.NotEmpty(finder.Find(square, porch, 1));
        }

        [Fact]
        public void LasCallesNoTienenEscalones()
        {
            World w = Town.Value.CreateWorld();
            int width = (int)w.Width, steep = 0, street = 0;
            for (int y = 1; y < (int)w.Height - 1; y++)
                for (int x = 1; x < width - 1; x++)
                {
                    if (w.Paving[y * width + x] != 1) continue;
                    double dx = w.Ground(x + 1.5, y + 0.5) - w.Ground(x - 0.5, y + 0.5), dy = w.Ground(x + 0.5, y + 1.5) - w.Ground(x + 0.5, y - 0.5);
                    street++;
                    if (Math.Sqrt(dx * dx + dy * dy) / 2.0 > 0.5) steep++;
                }
            Assert.True(steep < street * 0.012, steep + " de " + street + " m² de empedrado a más del 50 %");
        }

        [Fact]
        public void LasBanderasTienenSitioAlrededor()
        {
            World world = Read("aren_real.scenario").Start().World;
            foreach (Sector q in world.Sectors)
                foreach (Obstacle o in world.Obstacles)
                    Assert.False(o.Near(q.X, q.Y, 2.0), "bandera de " + q.Name + " pegada a un muro");
        }

        /// <summary>Puntos de dentro de edificios que faltaban: el año del Catastro o el borde del mapa los borraban.</summary>
        [Theory]
        [InlineData(334, 282, "Plaza de la Iglesia")]
        [InlineData(330, 323, "manzana 63")]
        [InlineData(376, 331, "manzana 65")]
        [InlineData(393, 351, "manzana 66")]
        [InlineData(215, 253, "manzana 45")]
        [InlineData(246, 329, "manzana 61")]
        [InlineData(43, 159, "poniente")]
        [InlineData(446, 330, "borde de levante")]
        [InlineData(210, 156, "tejado sin Catastro")]
        [InlineData(366, 402, "el colegio")]
        [InlineData(320, 296, "sur de la Plaza de la Iglesia")]
        [InlineData(430, 449, "Calle Ribagorza")]
        [InlineData(630, 414, "granjas")]
        [InlineData(870, 500, "naves de la carretera")]
        public void NoFaltanCasasEnLasManzanasAntiguas(double x, double y, string place)
        {
            Assert.True(Array.Exists(Town.Value.CreateWorld().Plantas, p => p.Contains(x, y)), "falta el edificio de " + place);
        }

        [Fact]
        public void ElMapaLlegaALaCarreteraNacionalYSeEntraEnElColegio()
        {
            World w = Town.Value.CreateWorld();
            Assert.Equal(3, w.Paving[865 * (int)w.Width + 1100]);
            Planta school = Array.Find(w.Plantas, p => p.Style == "escuela");
            Assert.NotNull(school);
            Assert.True(school.Hollow);
            double[] hall = school.AtDoor(1.4);
            // Desde la calzada, por la verja: sin rodear la manzana.
            int[] path = new Pathfinder(w).Find(w.NearestFree(361, 417, 1), w.NearestFree(hall[0], hall[1], 1), 1);
            Assert.InRange(path.Length, 1, 25);
        }

        [Fact]
        public void CadaBandoSaleDeSuEsquinaDelMapa()
        {
            Simulation sim = Read("aren_real.scenario").Start();
            foreach (Soldier s in sim.Soldiers) Assert.True(s.Side == 0 ? s.X < 80 && s.Y < 380 : s.X > 1060 && s.Y > 720, s.Side + ": " + s.X + " " + s.Y);
        }

        [Fact]
        public void LosRelevosEntranPorElSectorPropioMasAvanzadoSiEstaTranquilo()
        {
            string map = "version 1\nname Prueba\nsize 400 100\nbase 10 390 20 60 40 80\nrelevos\nsector A 100 50 8\nsector B 180 50 8\nsector C 300 50 8\nforce 0 4 20\nforce 1 4 20\n";
            Scenario read = Scenario.Read(map).Scenario;
            Assert.Contains("relevos", Scenario.Write(read));
            Assert.Contains("base 10 390 20 60 40 80", Scenario.Write(read));
            Simulation sim = read.Start();
            Soldier mine = Array.Find(sim.Soldiers, s => s.Side == 0);
            double home = mine.X;
            sim.Advance(mine);
            Assert.Equal(home, mine.X);
            sim.World.Sectors[0].Owner = sim.World.Sectors[1].Owner = 0;
            sim.Advance(mine);
            Assert.InRange(mine.X, 150, 180);
            foreach (Soldier s in sim.Soldiers) if (s.Side == 1) { s.X = 200; s.Y = 50; }
            sim.Advance(mine);
            Assert.InRange(mine.X, 70, 100);
        }

        [Fact]
        public void NadieApareceEnUnPatioSinSalida()
        {
            Simulation sim = Read("aren_real.scenario").Start();
            foreach (Soldier s in sim.Soldiers) Assert.True(sim.World.IsFree(sim.World.StandCell(s.X, s.Y, s.Side == 0 ? 1 : -1)), "encerrado en " + s.X + " " + s.Y);
        }

        [Fact]
        public void LosBotsDisputanElPuebloSinAtascarse()
        {
            Scenario s = Read("aren_real.scenario");
            s.Config.Seed = 3;
            Simulation sim = s.Start();
            while (!sim.Finished && sim.Tick < 6 * 60 * Simulation.TicksPerSecond) sim.Step();
            int taken = 0;
            foreach (Sector q in sim.World.Sectors) if (q.Owner >= 0) taken++;
            Assert.True(taken >= 4, "sectores tomados a los 6 minutos: " + taken);
            Assert.True(sim.Metrics.StuckDecisions < sim.Metrics.TravelDecisions * 0.16, sim.Metrics.StuckDecisions + " de " + sim.Metrics.TravelDecisions);
        }
    }
}
