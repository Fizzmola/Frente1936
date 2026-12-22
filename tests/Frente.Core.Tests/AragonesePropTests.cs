using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P3-06: la utilería de Blender y su cuerpo en el núcleo. Las medidas salen de art/utileria/medidas.json, que
    /// escribe tools/blender/utileria_aragonesa.py con la caja real de cada malla.
    /// </summary>
    public sealed class AragonesePropTests
    {
        private static JsonElement Measures()
        {
            return JsonDocument.Parse(File.ReadAllText("Utileria/medidas.json")).RootElement;
        }

        private static double[] Numbers(JsonElement e)
        {
            return e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }

        [Fact]
        public void HeightDecidesLowOrHighCoverWithTheCoreBodies()
        {
            JsonElement root = Measures();
            JsonElement rule = root.GetProperty("rule");
            // Alta: tapa el cuerpo entero de un hombre de pie. Baja: quien está de pie ve por encima con 10 cm de margen.
            Assert.Equal(Simulation.BodyHeight(false, false), rule.GetProperty("tall_min").GetDouble(), 6);
            Assert.Equal(Simulation.EyeHeight(false, false), rule.GetProperty("eye_stand").GetDouble(), 6);
            Assert.Equal(Simulation.EyeHeight(false, false) - 0.1, rule.GetProperty("low_max").GetDouble(), 6);
            double lowMin = rule.GetProperty("low_min").GetDouble();
            // La cobertura baja más baja tapa más de la mitad de un cuerpo agachado.
            Assert.True(lowMin > Simulation.BodyHeight(true, false) / 2.0);
            int props = 0;
            foreach (JsonProperty p in root.GetProperty("props").EnumerateObject())
            {
                props++;
                Assert.Contains(p.Name, Scenario.SolidDress);
                double h = p.Value.GetProperty("height").GetDouble();
                string cover = p.Value.GetProperty("cover").GetString();
                string order = p.Value.GetProperty("order").GetString();
                if (cover == "alta")
                {
                    Assert.True(h >= Simulation.BodyHeight(false, false), p.Name + " no tapa a un hombre de pie: " + h);
                    Assert.Equal("wall", order);
                }
                else
                {
                    Assert.Equal("baja", cover);
                    Assert.True(h >= lowMin && h <= Simulation.EyeHeight(false, false) - 0.1, p.Name + " mide " + h + " m");
                    Assert.Equal("cover", order);
                }
                // La malla cabe en su huella: el núcleo no deja atravesar nada visible.
                double[] size = Numbers(p.Value.GetProperty("footprint"));
                double[] box = Numbers(p.Value.GetProperty("bbox"));
                Assert.True(box[0] >= -size[0] / 2.0 - 1e-3 && box[1] <= size[0] / 2.0 + 1e-3, p.Name + " se sale a lo ancho");
                Assert.True(box[2] >= -size[1] / 2.0 - 1e-3 && box[3] <= size[1] / 2.0 + 1e-3, p.Name + " se sale a lo hondo");
                // Sin piezas que ocupen la mitad de la huella: lo que el núcleo cree macizo debe verse macizo.
                Assert.True(box[1] - box[0] >= size[0] * 0.8 && box[3] - box[2] >= size[1] * 0.8, p.Name + " ocupa poco de su huella");
                Assert.True(p.Value.GetProperty("triangles").GetInt32() < 1500, p.Name + " no es low-poly");
            }
            Assert.True(props >= 6);
            Assert.Contains(root.GetProperty("props").EnumerateObject(), p => p.Value.GetProperty("cover").GetString() == "alta");
        }

        [Fact]
        public void EachPropGivesTheCoverTheCoreRecognises()
        {
            foreach (JsonProperty p in Measures().GetProperty("props").EnumerateObject())
            {
                double[] size = Numbers(p.Value.GetProperty("footprint"));
                bool tall = p.Value.GetProperty("order").GetString() == "wall";
                const double cx = 20.0, cy = 20.0;
                Obstacle body = new Obstacle(cx - size[0] / 2.0, cy - size[1] / 2.0, cx + size[0] / 2.0, cy + size[1] / 2.0, tall);
                World world = new World(40, 40, new[] { body }, new Sector[0]);
                double behind = body.Y0 - World.BodyRadius - 0.2;
                // Agachado detrás, frente a alguien al otro lado: el núcleo lo cuenta como cobertura baja o alta.
                Assert.Equal(tall ? 2 : 1, world.CoverAgainst(cx, behind, cx, body.Y1 + 12.0));
                // La alta tapa la vista; por encima de la baja se ve.
                Assert.Equal(!tall, world.LineOfSight(cx, behind, cx, body.Y1 + 12.0));
                // Es maciza y se rodea: de un lado al otro hay camino.
                Assert.True(world.Collides(cx, cy), p.Name + " no tiene cuerpo");
                Assert.False(world.Collides(cx, behind), p.Name + ": detrás no cabe un soldado");
                Pathfinder finder = new Pathfinder(world);
                Assert.NotEmpty(finder.Find(world.NearestFree(cx, body.Y0 - 3.0, 1), world.NearestFree(cx, body.Y1 + 3.0, 1), 1));
            }
        }

        [Fact]
        public void APropMustSitOnItsBody()
        {
            const string head = "version 1\nname Utileria\nsize 40 40\nside 0 A\nside 1 B\nsector A 10 20 4\nsector B 30 20 4\n";
            ScenarioResult good = Scenario.Read(head + "cover 18 30 4.4 1.9\ndress carro 18 30 4.4 1.9\nwall 5 5 2.4 1.2\ndress lenera 5 5 2.4 1.2\n");
            Assert.True(good.Scenario != null, good.Error);
            ScenarioResult loose = Scenario.Read(head + "dress barriles 18 30 1.8 1.2\n");
            Assert.Null(loose.Scenario);
            Assert.Contains("no coincide", loose.Error);
        }
    }
}
