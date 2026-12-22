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
