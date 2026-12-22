using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisiones 7 y 8: conectividad y relieve del mapa principal, distinto de Arén.</summary>
    public sealed class VegaRouteTests
    {
        private static Scenario Load()
        {
            string path = Path.GetFullPath("Scenarios/pueblo_de_la_vega.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static void Connected(World world, double ax, double ay, double bx, double by, bool truck = false)
        {
            int start = truck ? world.CellAt(ax, ay) : world.NearestFree(ax, ay, 1);
            int goal = truck ? world.CellAt(bx, by) : world.NearestFree(bx, by, 1);
            if (truck)
            {
                Assert.True(world.IsTruckFree(start), "origen de camión inaccesible");
                Assert.True(world.IsTruckFree(goal), "destino de camión inaccesible");
            }
            Assert.NotEmpty(new Pathfinder(world, truck).Find(start, goal, 1));
        }

        [Fact]
        public void EntrancePlazaPatioAndHuertaAreConnected()
        {
            World world = Load().CreateWorld();
            Connected(world, 52, 77, 111, 76);
            Connected(world, 111, 76, 96, 100);
            Connected(world, 96, 100, 80, 110);
            Connected(world, 80, 110, 99, 114);
            Connected(world, 99, 114, 94, 128);
            // Las puertas reales están al sur y al este; las paredes norte y oeste permanecen cerradas.
            House passage = Array.Find(world.Houses, h => h.X0 == 86 && h.Y0 == 108);
            Assert.NotNull(passage);
            Assert.Equal(2, passage.Doors.Length);
            Assert.False(world.Collides(90, 114));
            Assert.False(world.Collides(96, 113));
            Assert.True(world.Collides(90, 108.2));
            Assert.True(world.Collides(86.2, 112));
        }

        [Fact]
        public void TheWellIsTheExistingLowCoverAndTheTownHallHasTwoDoors()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Contains(scenario.Dresses, d => d.Kind == "well" && d.X0 == 106 && d.Y0 == 67 && d.X1 == 108 && d.Y1 == 69);
            Obstacle well = Array.Find(world.Obstacles, o => o.X0 == 106 && o.Y0 == 67 && o.X1 == 108 && o.Y1 == 69);
            Assert.NotNull(well);
            Assert.False(well.Tall);
            House hall = Array.Find(world.Houses, h => h.X0 == 118 && h.Y0 == 88);
            Assert.NotNull(hall);
            Assert.Equal(2, hall.Doors.Length);
            Connected(world, 123, 86, 117, 94);
            Assert.Equal(4, scenario.Cameras.Count);
            foreach (ScenarioCamera camera in scenario.Cameras)
            {
                Assert.True(camera.Height > 0);
                if (camera.Height < 3) Assert.False(world.Collides(camera.X, camera.Y), camera.Name + " está dentro de un muro");
            }
        }

        [Fact]
        public void BothTrucksReachTheEntranceAndSouthwestDropoff()
        {
            World world = Load().CreateWorld();
            Assert.Equal(2, world.Vehicles.Length);
            foreach (Vehicle truck in world.Vehicles)
            {
                double[][] drops = Array.FindAll(world.Dropoffs, d => (int)d[2] == truck.Side);
                Assert.NotEmpty(drops);
                foreach (double[] drop in drops)
                {
                    Connected(world, truck.X, truck.Y, drop[0], drop[1], true);
                    Assert.False(Vehicle.Blocked(world, drop[0], drop[1], truck.Heading));
                }
            }
        }

        [Fact]
        public void RaisedCenterAndLowCountryShareTheSameTerrain()
        {
            Scenario scenario = Load();
            Assert.Single(scenario.Mesas);
            World world = scenario.CreateWorld();
            Assert.Equal(5.5, world.Ground(111, 70), 2);
            Assert.Equal(5.5, world.Ground(106, 55), 2);
            string vegaHeights = "Plaza=" + world.Ground(111, 70) + " iglesia=" + world.Ground(106, 55)
                + " era=" + world.Ground(47, 72) + " huerta=" + world.Ground(111, 122) + " este=" + world.Ground(146, 109);
            Assert.True(world.Ground(47, 72) < 1.0, vegaHeights);
            Assert.True(world.Ground(94, 128) < 1.0, vegaHeights);
            Assert.Equal(0.0, world.Ground(8, 75), 2);
            Assert.Equal(0.0, world.Ground(208, 83), 2);
            // El casco llega también bajo las casas orientales; no es una plataforma solo de la Plaza.
            // Revisión 10: la casa (146,104) asienta en una terraza a la media de sus esquinas, a media ladera.
            Assert.True(world.Ground(146, 109) > 2.0, vegaHeights);
            // El relieve cambia la visión sin convertir el mapa en un muro: se valida con una
            // meseta equivalente al sur del casco, sin confundir una colisión rectangular con la loma.
            World slope = new World(100, 100, new Obstacle[0], new Sector[0]);
            slope.SetRelief(new[] { new Mesa(50, 50, 12, 34, 5.5) });
            Assert.Equal(5.5, slope.Ground(50, 50), 2);
            Assert.True(slope.Ground(50, 90) < 1.0);
            string profile = "base=" + slope.Ground(50, 85) + " centro=" + slope.Ground(50, 50) + " borde=" + slope.Ground(50, 20)
                + " mitad=" + slope.Ground(50, 52) + " ladera=" + slope.Ground(50, 65);
            Assert.False(slope.TerrainClear(50, 85, 50, 20), profile);
            // Todas las esquinas de cada casa comparten la misma rejilla y tienen cimiento.
            foreach (House h in world.Houses)
            {
                foreach (double[] p in new[] { new[] { h.X0, h.Y0 }, new[] { h.X1, h.Y0 }, new[] { h.X1, h.Y1 }, new[] { h.X0, h.Y1 } })
                {
                    Assert.True(world.Ground(p[0], p[1]) >= 0.0);
                    Assert.False(world.Collides(p[0], p[1]) == false && double.IsNaN(world.Ground(p[0], p[1])));
                }
            }
        }

        [Fact]
        public void ChurchAndHallAreUsefulInteriorsWithTwoDoors()
        {
            World world = Load().CreateWorld();
            House church = Array.Find(world.Houses, h => h.X0 == 97 && h.Y0 == 49);
            Assert.NotNull(church);
            Assert.Equal(2, church.Doors.Length);
            Assert.False(world.Collides(106, 61), "entrada sur de la iglesia");
            Assert.False(world.Collides(115, 54), "salida este de la iglesia");
            Assert.True(world.Collides(106, 49.2), "el altar no es una puerta falsa");
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(106, 64, 1), world.NearestFree(117, 54, 1), 1));
            House hall = Array.Find(world.Houses, h => h.X0 == 118 && h.Y0 == 88);
            Assert.NotNull(hall);
            Assert.Equal(2, hall.Doors.Length);
            Assert.False(world.Collides(123, 88));
            Assert.False(world.Collides(118, 94));
            House passage = Array.Find(world.Houses, h => h.X0 == 86 && h.Y0 == 108);
            Assert.NotNull(passage);
            Assert.Equal(2, passage.Doors.Length);
            Assert.False(world.Collides(90, 114));
            Assert.False(world.Collides(96, 113));
        }

        [Fact]
        public void PatioIsAFootShortcutNotATruckRoad()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Contains(scenario.Dresses, d => d.Kind == "steps" && d.X0 == 76.5 && d.Y0 == 108);
            Assert.False(world.Collides(77.5, 111));
            Assert.True(world.Touches(77.5, 111, 1.15), "el camión no cabe por los escalones");
            Assert.False(world.IsTruckFree(world.CellAt(77.5, 111)));
            Connected(world, 106, 76, 77, 105);
            Connected(world, 77, 105, 99, 114);
            Connected(world, 99, 114, 94, 128);
            // La calzada paralela sí es un recorrido de camiones de principio a fin.
            Connected(world, 8, 75, 94, 128, true);
            Connected(world, 208, 83, 94, 128, true);
            Assert.Equal(47, world.Sectors[0].X);
            Assert.Equal(72, world.Sectors[0].Y);
        }

        [Fact]
        public void SharedStreetsCoverNoBuildingsOrCoversAndJoinWithoutOverlap()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.NotEmpty(world.Streets);
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
            for (int i = 0; i < world.Houses.Length; i++)
            {
                House a = world.Houses[i];
                for (int j = i + 1; j < world.Houses.Length; j++)
                {
                    House b = world.Houses[j];
                    double width = Math.Max(0.0, Math.Min(a.X1, b.X1) - Math.Max(a.X0, b.X0));
                    double height = Math.Max(0.0, Math.Min(a.Y1, b.Y1) - Math.Max(a.Y0, b.Y0));
                    Assert.True(width * height <= 1e-7, "casas superpuestas " + width * height + " m²: (" + a.X0 + "," + a.Y0 + ")-(" + a.X1 + "," + a.Y1 + ") y (" + b.X0 + "," + b.Y0 + ")-(" + b.X1 + "," + b.Y1 + ")");
                }
            }
            Assert.Contains(world.Streets, s => s.Area == "interior" && s.Ax == 90 && s.Ay == 113 && s.Bx == 96 && s.By == 113);
            ScenarioResult saved = Scenario.Read(Scenario.Write(scenario));
            Assert.Equal("", saved.Error);
            Assert.Equal(world.Streets.Length, saved.Scenario.Streets.Count);
            Assert.Equal(world.Streets.Length, saved.Scenario.CreateWorld().Streets.Length);
        }

        [Fact]
        public void ChapelShortcutAndSouthwestDropoffDoNotDuplicateOrCrossRoads()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
            Assert.False(world.Collides(116.8, 58.3), "acceso sur del Callejón");
            Assert.False(world.Collides(116.8, 53.5), "acceso norte del Callejón");
            Assert.False(world.Collides(77.6, 109.5), "escalones del atajo");
            Assert.True(world.Touches(77.6, 109.5, 1.15), "los escalones no admiten camiones");
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(116.8, 58.3, 1), world.NearestFree(116.8, 53.5, 1), 1));
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(54, 126, 1), world.NearestFree(77.6, 111, 1), 1));
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(90, 114, 1), world.NearestFree(96, 128, 1), 1));
        }

        [Fact]
        public void PlazaLandmarksHaveFrontAndFlankAccess()
        {
            World world = Load().CreateWorld();
            Assert.True(world.WalkableLine(106, 63, 106, 57), "portada de la iglesia");
            Assert.True(world.WalkableLine(106, 57, 113, 54), "nave de la iglesia");
            Assert.True(world.WalkableLine(113, 54, 116.8, 54), "salida lateral de la iglesia");
            Assert.True(world.WalkableLine(123, 85.5, 123, 91), "entrada del ayuntamiento desde la Plaza");
            Assert.True(world.WalkableLine(123, 91, 120, 94), "interior del ayuntamiento");
            Assert.True(world.WalkableLine(120, 94, 116, 94), "salida lateral del ayuntamiento hacia la Ronda");
            Assert.False(world.Collides(109, 81), "cámara de la Plaza");
            Assert.False(world.Collides(79, 105.5), "cámara de la bajada a la Huerta");
        }

        [Fact]
        public void InteriorRoutesAreClearAndEachLandmarkOffersLowCover()
        {
            World world = Load().CreateWorld();
            House church = Array.Find(world.Houses, h => h.X0 == 97 && h.Y0 == 49);
            House hall = Array.Find(world.Houses, h => h.X0 == 118 && h.Y0 == 88);
            House labor = Array.Find(world.Houses, h => h.X0 == 86 && h.Y0 == 108);
            foreach (House h in new[] { church, hall, labor })
            {
                Assert.NotNull(h);
                // Cada edificio con paso declara su recorrido: el atrezo de Unity se coloca fuera de él.
                Assert.Contains(world.Streets, s => s.Area == "interior" && h.Inside((s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0));
            }
            foreach (StreetSegment s in world.Streets.Where(s => s.Area != "exterior"))
            {
                string label = s.Area + " (" + s.Ax + "," + s.Ay + ")→(" + s.Bx + "," + s.By + ")";
                Assert.True(world.WalkableLine(s.Ax, s.Ay, s.Bx, s.By), label + " no es transitable");
                foreach (Obstacle o in world.Obstacles)
                {
                    if (o.Open || o.Water) continue;
                    Assert.False(s.Touches(o.X0, o.Y0, o.X1, o.Y1), label + " toca " + Geometry.BlockLabel(o));
                }
            }
            // Mostrador del ayuntamiento y sacos de la casa de labor: coberturas bajas dentro de su casa.
            foreach (var (house, x0, y0) in new[] { (hall, 126.0, 91.0), (labor, 93.0, 115.5) })
            {
                Obstacle cover = Array.Find(world.Obstacles, o => o.X0 == x0 && o.Y0 == y0);
                Assert.NotNull(cover);
                Assert.False(cover.Tall);
                Assert.True(house.Inside(cover.X0, cover.Y0) && house.Inside(cover.X1 - 0.01, cover.Y1), "cobertura fuera de su casa");
            }
            // El campanario es macizo por fuera del muro norte; la nave queda libre donde antes solo había imagen.
            Assert.True(world.Collides(99, 47), "base del campanario");
            Assert.False(world.Collides(99, 51), "nave de la iglesia");
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(106, 64, 1), world.NearestFree(117, 54, 1), 1));
            Assert.NotEmpty(new Pathfinder(world).Find(world.NearestFree(123, 85, 1), world.NearestFree(115, 94, 1), 1));
        }


        [Theory]
        [InlineData(135.5, 32.5, 131.5, 38, 150.5, 37, 2)] // Cortijo
        [InlineData(141.7, 67.1, 147, 71, 140, 80.04, 3)] // Taller
        [InlineData(152.6, 107.2, 143.5, 110, 151, 101.5, 2)] // Almazara
        public void NewInteriorsHavePassagesAndRealCover(double coverX, double coverY,
            double entryX, double entryY, double exitX, double exitY, int doors)
        {
            World world = Load().CreateWorld();
            House house = Assert.Single(world.Houses, h => h.Inside(coverX, coverY));
            Assert.Equal(doors, house.Doors.Length);
            Assert.Contains(world.Obstacles, o => !o.Tall && o.X0 == coverX && o.Y0 == coverY);
            Assert.Contains(world.Streets, s => s.Area == "interior"
                && house.Inside((s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0));
            Assert.Contains(world.Streets, s => s.Area == "threshold" && s.Ax == entryX && s.Ay == entryY);
            Assert.Contains(world.Streets, s => s.Area == "threshold" && s.Bx == exitX && s.By == exitY);
            int entry = world.NearestFree(entryX, entryY, 1);
            int exit = world.NearestFree(exitX, exitY, 1);
            StreetSegment passage = world.Streets.First(s => s.Area == "interior"
                && house.Inside((s.Ax + s.Bx) / 2.0, (s.Ay + s.By) / 2.0));
            int inside = world.NearestFree((passage.Ax + passage.Bx) / 2.0, (passage.Ay + passage.By) / 2.0, 1);
            Assert.True(house.Inside(world.CellX(inside), world.CellY(inside)));
            Pathfinder finder = new Pathfinder(world);
            Assert.NotEmpty(finder.Find(entry, inside, 1));
            Assert.NotEmpty(finder.Find(inside, exit, 1));
        }

        /// <summary>
        /// P3-09: cada puerta de la Vega tiene un umbral transitable. A 1,5 m a cada lado del muro el suelo no salta
        /// más de 0,8 m, la casilla de fuera llega a la Plaza y la de dentro queda dentro de la casa. La puerta este
        /// de la casa de la era sur (58,84) daba a un talud de 1,85 m en 2 m contra la terraza de (73,84).
        /// </summary>
        [Fact]
        public void EveryDoorHasALevelReachableThreshold()
        {
            World world = Load().CreateWorld();
            Pathfinder finder = new Pathfinder(world);
            int plaza = world.NearestFree(111, 76, 1);
            int doors = 0;
            foreach (House h in world.Houses)
            {
                foreach (Door d in h.Doors)
                {
                    double nx = d.Edge == 0 ? -1 : d.Edge == 1 ? 1 : 0;
                    double ny = d.Edge == 2 ? -1 : d.Edge == 3 ? 1 : 0;
                    double wx = d.Edge == 0 ? h.X0 : d.Edge == 1 ? h.X1 : h.X0 + d.Offset;
                    double wy = d.Edge == 2 ? h.Y0 : d.Edge == 3 ? h.Y1 : h.Y0 + d.Offset;
                    string label = "casa (" + h.X0 + "," + h.Y0 + ") puerta " + House.EdgeNames[d.Edge] + "@" + d.Offset;
                    double step = Math.Abs(world.Ground(wx + nx * 1.5, wy + ny * 1.5) - world.Ground(wx - nx * 1.5, wy - ny * 1.5));
                    Assert.True(step <= 0.8, label + ": el umbral salva " + step.ToString("F2") + " m");
                    Assert.False(world.Collides(wx, wy), label + " no tiene hueco");
                    int outside = world.NearestFree(wx + nx * 1.5, wy + ny * 1.5, 1, true);
                    int inside = world.NearestFree(wx - nx * 1.5, wy - ny * 1.5, 1);
                    Assert.True(h.Inside(world.CellX(inside), world.CellY(inside)), label + ": sin casilla interior");
                    Assert.NotEmpty(finder.Find(outside, inside, 1));
                    Assert.NotEmpty(finder.Find(outside, plaza, 1));
                    doors++;
                }
            }
            Assert.True(doors >= 30, doors + " puertas");
            House eraSur = Assert.Single(world.Houses, h => h.X0 == 58 && h.Y0 == 84);
            Assert.DoesNotContain(eraSur.Doors, d => d.Edge == 1);
            Assert.Equal(2, eraSur.Doors.Length);
        }

        [Fact]
        public void ChurchAlleyOpensAReachableShortcut()
        {
            World world = Load().CreateWorld();
            Barricade barricade = Assert.Single(world.Barricades);
            Assert.False(world.WalkableLine(116.8, 58.3, 116.8, 53.5));
            world.SetOpen(barricade, true);
            Assert.True(world.WalkableLine(116.8, 58.3, 116.8, 53.5));
            world.SetOpen(barricade, false);
            Assert.False(world.WalkableLine(116.8, 58.3, 116.8, 53.5));
        }

        [Fact]
        public void TruckCanFollowTheRoundWithItsRealCollisionBody()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            // F03-044: la Ronda es la cadena de calzadas que empieza en la era; la calle este es otra calzada aparte.
            StreetSegment[] all = world.Streets.Where(s => s.Kind == "road").ToArray();
            System.Collections.Generic.List<StreetSegment> chain = new System.Collections.Generic.List<StreetSegment> { all[0] };
            for (StreetSegment next = all.FirstOrDefault(s => s.Ax == all[0].Bx && s.Ay == all[0].By); next != null;
                 next = all.FirstOrDefault(s => s.Ax == chain[chain.Count - 1].Bx && s.Ay == chain[chain.Count - 1].By))
                chain.Add(next);
            StreetSegment[] road = chain.ToArray();
            Assert.True(road.Length >= 10, "la Ronda tiene " + road.Length + " tramos");
            // La calle este lleva el camión nacional hasta su desembarco y al borde de la Plaza.
            StreetSegment[] east = all.Where(s => s.Ay == 82.8 && s.By == 82.8).ToArray();
            Assert.Equal(2, east.Length);
            Vehicle national = Assert.Single(world.Vehicles, v => v.Side == 1);
            Assert.NotEmpty(new Pathfinder(world, true).Find(world.CellAt(national.X, national.Y), world.CellAt(164, 83), -1));
            Assert.True(world.IsTruckFree(world.CellAt(125, 82.8)), "la calle este admite el camión junto a la Plaza");
            Vehicle truck = world.Vehicles[0];
            Sector huerta = Assert.Single(world.Sectors, s => s.Name == "Huerta");
            Assert.True(Math.Pow(road[^1].Bx - huerta.X, 2) + Math.Pow(road[^1].By - huerta.Y, 2) <= huerta.Radius * huerta.Radius);
            double speed = 0.0, steering = 0.0;
            foreach (StreetSegment segment in road)
            {
                double[] target = { segment.Bx, segment.By };
                for (int tick = 0; tick < 1200; tick++)
                {
                    double dx = target[0] - truck.X, dy = target[1] - truck.Y;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    if (distance < 1.2) break;
                    Assert.True(tick < 1199, "camión atascado al llegar a " + target[0] + "," + target[1] + " en " + truck.X + "," + truck.Y + " rumbo " + truck.Heading);
                    double wanted = Math.Atan2(dy, dx) - truck.Heading;
                    while (wanted > Math.PI) wanted -= Math.PI * 2.0;
                    while (wanted < -Math.PI) wanted += Math.PI * 2.0;
                    double turn = Math.Max(-1.0, Math.Min(1.0, wanted * 2.5));
                    steering += Math.Max(-Vehicle.SteerRate / 20.0, Math.Min(Vehicle.SteerRate / 20.0, turn * Vehicle.MaxSteer - steering));
                    speed = Math.Min(3.5, speed + Vehicle.Acceleration / 20.0);
                    double heading = truck.Heading + speed / Vehicle.Wheelbase * Math.Tan(steering) / 20.0;
                    double x = truck.X + Math.Cos(heading) * speed / 20.0;
                    double y = truck.Y + Math.Sin(heading) * speed / 20.0;
                    Assert.False(Vehicle.Blocked(world, x, y, heading),
                        $"colisión del camión hacia ({target[0]:F2}, {target[1]:F2}) en ({x:F2}, {y:F2})");
                    truck.X = x;
                    truck.Y = y;
                    truck.Heading = heading;
                }
                Assert.True(Math.Sqrt((truck.X - target[0]) * (truck.X - target[0]) + (truck.Y - target[1]) * (truck.Y - target[1])) < 2.0,
                    "no se alcanza el punto " + target[0] + "," + target[1]);
            }
        }

        [Fact]
        public void TheBlockMetadataDoesNotChangeTheBattle()
        {
            Scenario scenario = Load();
            Assert.Equal("Pueblo de la Vega", scenario.MapName);
            Assert.Equal(216, scenario.Width);
            Assert.Equal(150, scenario.Height);
            Assert.Equal(6, scenario.Features.Count);
            Assert.DoesNotContain(scenario.Features, f => f.Contains("Arén"));
            scenario.Config.Seed = 57;
            Simulation sim = scenario.Start();
            // F03-040: el trazado está en vega_layout.inc; se quitan los metadatos de los dos archivos.
            Func<string, string> strip = text => System.Text.RegularExpressions.Regex.Replace(text, "(?m)^(map|about|feature|camera) .*\r?\n", "");
            string plain = strip(File.ReadAllText("Scenarios/pueblo_de_la_vega.scenario"));
            Scenario without = Scenario.Read(plain, relative => strip(File.ReadAllText(Path.Combine("Scenarios", relative)))).Scenario;
            Assert.NotNull(without);
            without.Config.Seed = 57;
            Simulation other = without.Start();
            for (int tick = 0; tick < 600; tick++)
            {
                sim.Step();
                other.Step();
            }
            Assert.Equal(other.Checksum(), sim.Checksum());
        }
    }
}
