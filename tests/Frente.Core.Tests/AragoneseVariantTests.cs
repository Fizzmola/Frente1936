using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P3-07: variantes de la casa aragonesa con los mismos módulos de Blender. Las medidas salen de
    /// art/casas/medidas.json, que tools/blender/casa_aragonesa.py escribe lanzando rayos contra cada malla.
    /// </summary>
    public sealed class AragoneseVariantTests
    {
        private static readonly string[] Variants = { "casa_baja_corral", "casa_esquina" };

        private static JsonElement Measures()
        {
            return JsonDocument.Parse(File.ReadAllText("Casas/medidas.json")).RootElement;
        }

        private static double[] Numbers(JsonElement e)
        {
            return e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }

        /// <summary>La variante en (20, 20) de un mundo vacío, con las tapias de su corral si las tiene.</summary>
        internal static (World world, House house) Build(JsonElement casa, double x = 20.0, double y = 20.0)
        {
            double[] size = Numbers(casa.GetProperty("footprint"));
            Door[] doors = casa.GetProperty("doors").EnumerateArray()
                .Select(d => new Door(Array.IndexOf(House.EdgeNames, d.GetProperty("edge").GetString()), d.GetProperty("offset").GetDouble())).ToArray();
            House house = new House(x, y, x + size[0], y + size[1], doors);
            List<Obstacle> all = house.Walls().ToList();
            if (casa.TryGetProperty("corral", out JsonElement corral))
                foreach (JsonElement w in corral.GetProperty("walls").EnumerateArray())
                {
                    double[] r = Numbers(w);
                    all.Add(new Obstacle(x + r[0], y + r[1], x + r[0] + r[2], y + r[1] + r[3], true));
                }
            World world = new World(60, 60, all.ToArray(), new Sector[0]);
            world.Houses = new[] { house };
            return (world, house);
        }

        [Fact]
        public void VariantsAreBuiltOnlyFromTheSharedModules()
        {
            JsonElement root = Measures();
            string[] library = root.GetProperty("module_library").EnumerateArray().Select(m => m.GetString()).ToArray();
            string[] labor = root.GetProperty("casa_aragonesa").GetProperty("modules").EnumerateArray().Select(m => m.GetString()).ToArray();
            var plans = new List<string>();
            foreach (string name in Variants)
            {
                JsonElement v = root.GetProperty(name);
                string[] used = v.GetProperty("modules").EnumerateArray().Select(m => m.GetString()).ToArray();
                Assert.All(used, m => Assert.Contains(m, library));
                // Muros, huecos, tejado, alero y esquinales: los mismos que la casa de labor.
                foreach (string m in new[] { "mod_muro", "mod_vano_corral", "mod_vano_ventana", "mod_tejado_dos_aguas", "mod_alero", "mod_esquinal" })
                    Assert.Contains(m, used);
                Assert.True(used.Intersect(labor).Count() >= 9, name + " comparte pocos módulos con la casa de labor");
                // Planta distinta: otra huella u otra combinación de puertas, para no repetir fachada.
                double[] size = Numbers(v.GetProperty("footprint"));
                string doors = string.Join(",", v.GetProperty("doors").EnumerateArray().Select(d => d.GetProperty("edge").GetString() + "@" + d.GetProperty("offset").GetDouble()));
                plans.Add(size[0] + "x" + size[1] + " " + doors + " " + v.GetProperty("eave_height").GetDouble());
            }
            JsonElement c = root.GetProperty("casa_aragonesa");
            plans.Add(string.Join("x", Numbers(c.GetProperty("footprint"))) + " " + string.Join(",", c.GetProperty("doors").EnumerateArray().Select(d => d.GetProperty("edge").GetString() + "@" + d.GetProperty("offset").GetDouble())) + " " + c.GetProperty("eave_height").GetDouble());
            Assert.Equal(plans.Count, plans.Distinct().Count());
        }

        [Fact]
        public void TheMeshesMatchTheCoreWallsAndDoorsAreTallEnough()
        {
            JsonElement root = Measures();
            double needed = Math.Max(root.GetProperty("core").GetProperty("unity_door_clear").GetDouble(),
                Simulation.BodyHeight(false, false) + Simulation.BodyHeightMargin);
            foreach (string name in Variants)
            {
                JsonElement v = root.GetProperty(name);
                JsonElement measured = v.GetProperty("measured");
                Assert.True(measured.GetProperty("wall_samples").GetInt32() > 300, name);
                Assert.Equal(0, measured.GetProperty("wall_mismatches").GetInt32());
                Assert.True(measured.GetProperty("passage_free").GetBoolean(), name + ": algo de la malla tapa un recorrido");
                int openings = v.GetProperty("doors").GetArrayLength() + (v.TryGetProperty("corral", out _) ? 1 : 0);
                Assert.Equal(openings, measured.GetProperty("door_clear_height").EnumerateObject().Count());
                foreach (JsonProperty door in measured.GetProperty("door_clear_height").EnumerateObject())
                    Assert.True(door.Value.GetDouble() >= needed, name + " " + door.Name + ": " + door.Value.GetDouble() + " m libres");
                foreach (JsonElement d in v.GetProperty("doors").EnumerateArray())
                    Assert.Equal(House.DoorWidth, d.GetProperty("width").GetDouble(), 6);
                Assert.True(v.GetProperty("interior").GetProperty("ceiling").GetDouble() >= needed, name + ": vigas bajas");
            }
            // La tapia del corral tapa a un hombre de pie: muro alto para el núcleo.
            Assert.True(root.GetProperty("casa_baja_corral").GetProperty("corral").GetProperty("wall_height").GetDouble() >= Simulation.BodyHeight(false, false));
        }

        [Fact]
        public void TheLowHouseLeadsFromTheStreetThroughTheYardAndOutOfTheGate()
        {
            JsonElement casa = Measures().GetProperty("casa_baja_corral");
            (World world, House house) = Build(casa);
            JsonElement corral = casa.GetProperty("corral");
            double depth = corral.GetProperty("depth").GetDouble();
            double gateX = house.X0 + corral.GetProperty("gate").GetProperty("offset").GetDouble();
            double x = house.X0 + 4.0;
            Pathfinder finder = new Pathfinder(world);
            int street = world.NearestFree(x, house.Y1 + 3.0, 1);
            int inside = world.NearestFree(x, (house.Y0 + house.Y1) / 2.0, 1);
            int yard = world.NearestFree(x, house.Y0 - depth / 2.0, 1);
            int lane = world.NearestFree(gateX, house.Y0 - depth - 3.0, 1);
            Assert.True(house.Inside(world.CellX(inside), world.CellY(inside)));
            Assert.NotEmpty(finder.Find(street, inside, 1));
            Assert.NotEmpty(finder.Find(inside, yard, 1));
            Assert.NotEmpty(finder.Find(yard, lane, 1));
            // Recto de la calle al callejón de atrás: puerta, casa, puerta del corral, corral y portón.
            foreach (double dx in new[] { -0.95, 0.0, 0.95 })
                Assert.True(world.WalkableLine(x + dx, house.Y1 + 1.5, x + dx, house.Y0 - depth - 1.5), "carril " + dx);
            // El corral está cerrado salvo por la casa y el portón: desde fuera, por el lado, no se ve dentro.
            Assert.False(world.LineOfSight(house.X0 - 3.0, house.Y0 - depth / 2.0, house.X0 + 2.0, house.Y0 - depth / 2.0));
            Assert.True(world.Collides(house.X0 + 0.2, house.Y0 - depth / 2.0));
            // Junto a la tapia, por dentro, hay cobertura alta frente a quien está fuera.
            Assert.Equal(2, world.CoverAgainst(house.X0 + 0.4 + World.BodyRadius + 0.1, house.Y0 - depth / 2.0, house.X0 - 6.0, house.Y0 - depth / 2.0));
        }

        [Fact]
        public void TheCornerHouseOpensToTheStreetAndToTheLane()
        {
            JsonElement casa = Measures().GetProperty("casa_esquina");
            (World world, House house) = Build(casa);
            Assert.Contains(house.Doors, d => House.EdgeNames[d.Edge] == "y1");
            Assert.Contains(house.Doors, d => House.EdgeNames[d.Edge] == "x1");
            Pathfinder finder = new Pathfinder(world);
            double cx = (house.X0 + house.X1) / 2.0, cy = (house.Y0 + house.Y1) / 2.0;
            double front = house.X0 + house.Doors.Single(d => House.EdgeNames[d.Edge] == "y1").Offset;
            double side = house.Y0 + house.Doors.Single(d => House.EdgeNames[d.Edge] == "x1").Offset;
            int street = world.NearestFree(front, house.Y1 + 3.0, 1);
            int inside = world.NearestFree(cx, cy, 1);
            int lane = world.NearestFree(house.X1 + 3.0, side, 1);
            Assert.True(house.Inside(world.CellX(inside), world.CellY(inside)));
            Assert.NotEmpty(finder.Find(street, inside, 1));
            Assert.NotEmpty(finder.Find(inside, lane, 1));
            Assert.True(world.WalkableLine(front, house.Y1 + 1.5, front, side));
            Assert.True(world.WalkableLine(front, side, house.X1 + 1.5, side));
            // La medianera (x0) y la trasera (y0) son ciegas.
            Assert.DoesNotContain(house.Doors, d => House.EdgeNames[d.Edge] == "x0" || House.EdgeNames[d.Edge] == "y0");
            Assert.False(world.LineOfSight(house.X0 - 2.0, cy, cx, cy));
        }
    }
}
