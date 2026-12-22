using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P3-03: la casa aragonesa de Blender y la casa del núcleo son la misma planta. Las medidas salen de
    /// art/casas/medidas.json, que el script de Blender escribe lanzando rayos contra la malla montada.
    /// </summary>
    public sealed class AragoneseHouseTests
    {
        private static JsonElement Measures()
        {
            return JsonDocument.Parse(File.ReadAllText("Casas/medidas.json")).RootElement;
        }

        private static double[] Rect(JsonElement e)
        {
            return e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }

        /// <summary>La casa en (10, 10) de un mundo vacío, con su escalera (muro alto) y la cadiera (cobertura baja).</summary>
        private static (World world, House house) Build(JsonElement casa)
        {
            double[] size = Rect(casa.GetProperty("footprint"));
            Door[] doors = casa.GetProperty("doors").EnumerateArray()
                .Select(d => new Door(Array.IndexOf(House.EdgeNames, d.GetProperty("edge").GetString()), d.GetProperty("offset").GetDouble())).ToArray();
            House house = new House(10, 10, 10 + size[0], 10 + size[1], doors);
            JsonElement inside = casa.GetProperty("interior");
            double[] stair = Rect(inside.GetProperty("stair_wall"));
            double[] hearth = Rect(inside.GetProperty("hearth_cover"));
            Obstacle[] all = house.Walls().Concat(new[]
            {
                new Obstacle(10 + stair[0], 10 + stair[1], 10 + stair[0] + stair[2], 10 + stair[1] + stair[3], true),
                new Obstacle(10 + hearth[0], 10 + hearth[1], 10 + hearth[0] + hearth[2], 10 + hearth[1] + hearth[3], false),
            }).ToArray();
            World world = new World(40, 40, all, new Sector[0]);
            world.Houses = new[] { house };
            return (world, house);
        }

        [Fact]
        public void TheBlenderScriptUsesTheCoreMeasures()
        {
            JsonElement core = Measures().GetProperty("core");
            Assert.Equal(House.WallThickness, core.GetProperty("wall_thickness").GetDouble(), 6);
            Assert.Equal(House.DoorWidth, core.GetProperty("door_width").GetDouble(), 6);
            Assert.Equal(World.BodyRadius + 0.05, core.GetProperty("body_clearance").GetDouble(), 6);
            Assert.Equal(Simulation.BodyHeight(false, false), core.GetProperty("stand_height").GetDouble(), 6);
        }

        [Fact]
        public void DoorsAreWideAndTallEnoughAndTheMeshMatchesTheCoreWalls()
        {
            JsonElement root = Measures();
            JsonElement casa = root.GetProperty("casa_aragonesa");
            double needed = Math.Max(root.GetProperty("core").GetProperty("unity_door_clear").GetDouble(),
                Simulation.BodyHeight(false, false) + Simulation.BodyHeightMargin);
            Assert.Equal(2, casa.GetProperty("doors").GetArrayLength());
            foreach (JsonElement d in casa.GetProperty("doors").EnumerateArray())
            {
                Assert.Equal(House.DoorWidth, d.GetProperty("width").GetDouble(), 6);
                Assert.True(d.GetProperty("clear_height_walkable").GetDouble() >= needed, d.GetProperty("kind").GetString());
            }
            JsonElement measured = casa.GetProperty("measured");
            // Más de 300 rayos: donde el núcleo pone muro la malla tapa, y en la banda de paso de cada puerta está libre.
            Assert.True(measured.GetProperty("wall_samples").GetInt32() > 300);
            Assert.Equal(0, measured.GetProperty("wall_mismatches").GetInt32());
            Assert.True(measured.GetProperty("passage_free").GetBoolean(), "algo de la malla tapa el zaguán");
            foreach (JsonProperty door in measured.GetProperty("door_clear_height").EnumerateObject())
                Assert.True(door.Value.GetDouble() >= needed, door.Name + ": " + door.Value.GetDouble() + " m libres");
            Assert.Equal(2, measured.GetProperty("door_clear_height").EnumerateObject().Count());
            Assert.True(casa.GetProperty("interior").GetProperty("ceiling").GetDouble() >= needed, "las vigas a menos altura que una puerta");
        }

        [Fact]
        public void TheEntranceLeadsThroughTheHallToTheYard()
        {
            JsonElement casa = Measures().GetProperty("casa_aragonesa");
            (World world, House house) = Build(casa);
            double x = house.X0 + 5.0;
            Pathfinder finder = new Pathfinder(world);
            int street = world.NearestFree(x, house.Y1 + 3.0, 1);
            int hall = world.NearestFree(x, (house.Y0 + house.Y1) / 2.0, 1);
            int yard = world.NearestFree(x, house.Y0 - 3.0, 1);
            Assert.True(house.Inside(world.CellX(hall), world.CellY(hall)));
            Assert.NotEmpty(finder.Find(street, hall, 1));
            Assert.NotEmpty(finder.Find(hall, yard, 1));
            // Recto de la calle al corral, por el eje y a 0,95 m a cada lado: WalkableLine exige 0,5 m de holgura a las jambas.
            Assert.True(world.WalkableLine(x, house.Y1 + 1.5, x, house.Y0 - 1.5));
            Assert.True(world.WalkableLine(x - 0.95, house.Y1 + 1.5, x - 0.95, house.Y0 - 1.5));
            Assert.True(world.WalkableLine(x + 0.95, house.Y1 + 1.5, x + 0.95, house.Y0 - 1.5));
            // La escalera es maciza y la cadiera una cobertura baja junto al hogar, dentro de la casa.
            double[] s = Rect(casa.GetProperty("interior").GetProperty("stair_wall"));
            Obstacle stair = world.Obstacles.Single(o => o.Tall && o.X0 == house.X0 + s[0] && o.Y0 == house.Y0 + s[1]);
            Obstacle hearth = world.Obstacles.Single(o => !o.Tall);
            Assert.True(stair.X1 <= x - 1.1 - World.BodyRadius && hearth.X0 >= x + 1.1 + World.BodyRadius, "el zaguán no tiene 2,2 m libres");
            Assert.True(world.Collides((stair.X0 + stair.X1) / 2.0, (stair.Y0 + stair.Y1) / 2.0));
            Assert.True(house.Inside(hearth.X0, hearth.Y0) && house.Inside(hearth.X1 - 0.01, hearth.Y1 - 0.01));
            Assert.NotEmpty(finder.Find(hall, world.NearestFree(hearth.X0 - 0.8, (hearth.Y0 + hearth.Y1) / 2.0, 1), 1));
            // Detrás de la cadiera, hacia el corral, se está a cubierto (bajo) de quien entra por la portada.
            Assert.Equal(1, world.CoverAgainst((hearth.X0 + hearth.X1) / 2.0, hearth.Y0 - 0.4, x, house.Y1 + 2.0));
        }

        [Fact]
        public void WindowsAreClosedLikeTheCoreWalls()
        {
            JsonElement casa = Measures().GetProperty("casa_aragonesa");
            (World world, House house) = Build(casa);
            foreach (JsonElement w in casa.GetProperty("windows").EnumerateArray())
                Assert.True(w.GetProperty("closed").GetBoolean(), "una ventana abierta dejaría ver lo que el núcleo tapa");
            // Las ventanas bajas de la fachada (x 2 y 8): muro para el núcleo, sin línea de visión.
            foreach (double wx in new[] { 2.0, 8.0 })
            {
                Assert.True(world.Collides(house.X0 + wx, house.Y1 - 0.2));
                Assert.False(world.LineOfSight(house.X0 + wx, house.Y1 + 3.0, house.X0 + wx, house.Y1 - 2.0));
            }
            // Por la portada sí se ve el zaguán.
            Assert.True(world.LineOfSight(house.X0 + 5.0, house.Y1 + 3.0, house.X0 + 5.0, house.Y1 - 2.0));
        }

        [Fact]
        public void ThePajarIsASealedFacade()
        {
            JsonElement pajar = Measures().GetProperty("pajar_aragones");
            Assert.True(pajar.GetProperty("sealed").GetBoolean());
            Assert.Equal(0, pajar.GetProperty("doors").GetArrayLength());
        }
    }
}

namespace Frente.Core.Tests
{
    /// <summary>P3-04 y P3-05: el tramo de calle es un escenario aparte, con las huellas de las piezas de Blender.</summary>
    public sealed class AragoneseStreetTests
    {
        private static Scenario Load()
        {
            string path = Path.GetFullPath("Scenarios/tramo_casa_aragonesa.scenario");
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static double[] Rect(JsonElement e)
        {
            return e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }

        [Fact]
        public void TheStreetUsesTheBlenderFootprints()
        {
            JsonElement root = JsonDocument.Parse(File.ReadAllText("Casas/medidas.json")).RootElement;
            JsonElement casa = root.GetProperty("casa_aragonesa");
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Dressing house = Assert.Single(scenario.Dresses, d => d.Kind == "aragonesa");
            House h = Assert.Single(world.Houses, x => x.X0 == house.X0 && x.Y0 == house.Y0 && x.X1 == house.X1 && x.Y1 == house.Y1);
            double[] size = Rect(casa.GetProperty("footprint"));
            Assert.Equal(size[0], h.X1 - h.X0, 6);
            Assert.Equal(size[1], h.Y1 - h.Y0, 6);
            foreach (JsonElement d in casa.GetProperty("doors").EnumerateArray())
                Assert.Contains(h.Doors, door => House.EdgeNames[door.Edge] == d.GetProperty("edge").GetString()
                    && Math.Abs(door.Offset - d.GetProperty("offset").GetDouble()) < 1e-6);
            Assert.Equal(casa.GetProperty("doors").GetArrayLength(), h.Doors.Length);
            foreach (var (key, tall) in new[] { ("stair_wall", true), ("hearth_cover", false) })
            {
                double[] r = Rect(casa.GetProperty("interior").GetProperty(key));
                Assert.Contains(world.Obstacles, o => o.Tall == tall && Math.Abs(o.X0 - (h.X0 + r[0])) < 1e-6 && Math.Abs(o.Y0 - (h.Y0 + r[1])) < 1e-6
                    && Math.Abs(o.X1 - o.X0 - r[2]) < 1e-6 && Math.Abs(o.Y1 - o.Y0 - r[3]) < 1e-6);
            }
            // Los dos pajares son fachadas cerradas de 8 × 8 m.
            double[] barn = Rect(root.GetProperty("pajar_aragones").GetProperty("footprint"));
            Assert.Equal(2, scenario.Dresses.Count(d => d.Kind == "pajar"));
            foreach (Dressing d in scenario.Dresses.Where(d => d.Kind == "pajar"))
            {
                House p = Assert.Single(world.Houses, x => x.X0 == d.X0 && x.Y0 == d.Y0);
                Assert.Empty(p.Doors);
                Assert.Equal(barn[0], p.X1 - p.X0, 6);
                Assert.Equal(barn[1], p.Y1 - p.Y0, 6);
            }
            // La fuente: pilón bajo con las medidas del modelo y pilar alto detrás.
            JsonElement fuente = root.GetProperty("fuente_aragonesa");
            Dressing f = Assert.Single(scenario.Dresses, d => d.Kind == "fuente");
            double[] basin = Rect(fuente.GetProperty("basin"));
            Obstacle pilon = Assert.Single(world.Obstacles, o => o.X0 == f.X0 && o.Y0 == f.Y0 && o.X1 == f.X1 && o.Y1 == f.Y1);
            Assert.False(pilon.Tall);
            Assert.Equal(basin[0], f.X1 - f.X0, 6);
            Assert.Equal(basin[1], f.Y1 - f.Y0, 6);
            double[] pillar = Rect(fuente.GetProperty("pillar_core"));
            Assert.Contains(world.Obstacles, o => o.Tall && Math.Abs(o.X0 - (f.X0 + pillar[0])) < 1e-6 && Math.Abs(o.Y0 - (f.Y0 + pillar[1])) < 1e-6
                && Math.Abs(o.X1 - o.X0 - pillar[2]) < 1e-6 && Math.Abs(o.Y1 - o.Y0 - pillar[3]) < 1e-6);
        }

        [Fact]
        public void TheStreetLeadsThroughTheHouseAndTheFountainClosesTheView()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
            foreach (StreetSegment s in world.Streets.Where(s => s.Area != "exterior"))
            {
                Assert.True(world.WalkableLine(s.Ax, s.Ay, s.Bx, s.By), s.Area + " no es transitable");
                foreach (Obstacle o in world.Obstacles)
                    Assert.False(s.Touches(o.X0, o.Y0, o.X1, o.Y1), s.Area + " toca " + Geometry.BlockLabel(o));
            }
            Pathfinder finder = new Pathfinder(world);
            int west = world.NearestFree(2, 23.6, 1);
            int hall = world.NearestFree(31, 16, 1);
            int yard = world.NearestFree(31, 6, 1);
            int fountain = world.NearestFree(57, 23.6, 1);
            Assert.NotEmpty(finder.Find(west, hall, 1));
            Assert.NotEmpty(finder.Find(hall, yard, 1));
            Assert.NotEmpty(finder.Find(yard, fountain, 1));
            // La calle va recta hasta la fuente: desde su arranque se ve el pilar al fondo del eje.
            StreetSegment road = Assert.Single(world.Streets, s => s.Kind == "road");
            Assert.Equal(road.Ay, road.By, 6);
            Obstacle pillar = Assert.Single(world.Obstacles, o => o.Tall && o.X0 > road.Bx);
            Assert.True(pillar.Y0 <= road.Ay + road.Width / 2.0 && pillar.Y1 >= road.Ay - road.Width / 2.0, "el pilar no remata la calle");
            Assert.True(world.LineOfSight(road.Ax + 8.0, road.Ay, (pillar.X0 + pillar.X1) / 2.0 - 0.6, (pillar.Y0 + pillar.Y1) / 2.0));
            Assert.Equal(4, scenario.Cameras.Count);
            foreach (ScenarioCamera c in scenario.Cameras)
                if (c.Height < 3) Assert.False(world.Collides(c.X, c.Y), c.Name + " está dentro de un muro");
            Assert.True(world.Houses.Single(h => h.Doors.Length > 0).Inside(scenario.Cameras[2].X, scenario.Cameras[2].Y), "la cámara del zaguán no está dentro");
        }

        [Fact]
        public void TheVillageDoesNotUseTheNewPieces()
        {
            // Mantener los cambios en el tramo: ni la Vega ni su Ofensiva colocan piezas aragonesas.
            foreach (string name in new[] { "pueblo_de_la_vega.scenario", "pueblo_de_la_vega_ofensiva.scenario" })
            {
                string path = Path.GetFullPath("Scenarios/" + name);
                Scenario vega = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), r))).Scenario;
                Assert.DoesNotContain(vega.Dresses, d => d.Kind == "aragonesa" || d.Kind == "pajar" || d.Kind == "fuente");
            }
            Assert.DoesNotContain("include", File.ReadAllText("Scenarios/tramo_casa_aragonesa.scenario").Split('\n').Select(l => l.Split(' ')[0]));
            ScenarioResult again = Scenario.Read(Scenario.Write(Load()));
            Assert.Equal("", again.Error);
        }
    }
}
