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
    /// P3-08: el tramo con las variantes de casa y la utilería es un escenario aparte, con las huellas de Blender.
    /// Aberturas transitables, cobertura que el núcleo reconoce y un camino libre por la calle.
    /// </summary>
    public sealed class AragoneseUtilityStreetTests
    {
        private const string File_ = "Scenarios/tramo_utileria_aragonesa.scenario";

        private static Scenario Load()
        {
            string path = Path.GetFullPath(File_);
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), relative => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), relative)));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static double[] Numbers(JsonElement e)
        {
            return e.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        }

        private static JsonElement Props()
        {
            return JsonDocument.Parse(File.ReadAllText("Utileria/medidas.json")).RootElement.GetProperty("props");
        }

        private static JsonElement Houses()
        {
            return JsonDocument.Parse(File.ReadAllText("Casas/medidas.json")).RootElement;
        }

        private static Obstacle BodyOf(World world, Dressing d)
        {
            return Assert.Single(world.Obstacles, o => o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
        }

        [Fact]
        public void EveryPieceSitsOnTheBlenderFootprint()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            JsonElement props = Props();
            var kinds = new HashSet<string>();
            foreach (Dressing d in scenario.Dresses.Where(d => props.TryGetProperty(d.Kind, out _)))
            {
                kinds.Add(d.Kind);
                JsonElement p = props.GetProperty(d.Kind);
                double[] size = Numbers(p.GetProperty("footprint"));
                // Girada 90°, la huella cambia ancho por fondo.
                bool turned = Math.Abs(d.Turn % 180.0) > 1e-6;
                Assert.True(Math.Abs(d.Turn % 90.0) < 1e-6, d.Kind + ": solo giros de 90°");
                Assert.Equal(turned ? size[1] : size[0], d.X1 - d.X0, 6);
                Assert.Equal(turned ? size[0] : size[1], d.Y1 - d.Y0, 6);
                Assert.Equal(p.GetProperty("order").GetString() == "wall", BodyOf(world, d).Tall);
            }
            // Toda la utilería de P3-06 aparece al menos una vez.
            Assert.Equal(props.EnumerateObject().Select(p => p.Name).OrderBy(n => n), kinds.OrderBy(n => n));

            JsonElement root = Houses();
            foreach (var (kind, key) in new[] { ("casabaja", "casa_baja_corral"), ("esquina", "casa_esquina"), ("aragonesa", "casa_aragonesa") })
            {
                JsonElement casa = root.GetProperty(key);
                Dressing d = Assert.Single(scenario.Dresses, x => x.Kind == kind);
                Assert.Equal(0.0, d.Turn, 6);
                House h = Assert.Single(world.Houses, x => x.X0 == d.X0 && x.Y0 == d.Y0 && x.X1 == d.X1 && x.Y1 == d.Y1);
                double[] size = Numbers(casa.GetProperty("footprint"));
                Assert.Equal(size[0], h.X1 - h.X0, 6);
                Assert.Equal(size[1], h.Y1 - h.Y0, 6);
                Assert.Equal(casa.GetProperty("doors").GetArrayLength(), h.Doors.Length);
                foreach (JsonElement door in casa.GetProperty("doors").EnumerateArray())
                    Assert.Contains(h.Doors, x => House.EdgeNames[x.Edge] == door.GetProperty("edge").GetString()
                        && Math.Abs(x.Offset - door.GetProperty("offset").GetDouble()) < 1e-6);
                if (!casa.TryGetProperty("corral", out JsonElement corral)) continue;
                // Las tapias del corral son las de la malla, muros altos en su sitio.
                foreach (JsonElement w in corral.GetProperty("walls").EnumerateArray())
                {
                    double[] r = Numbers(w);
                    Assert.Contains(world.Obstacles, o => o.Tall && Math.Abs(o.X0 - (h.X0 + r[0])) < 1e-6 && Math.Abs(o.Y0 - (h.Y0 + r[1])) < 1e-6
                        && Math.Abs(o.X1 - o.X0 - r[2]) < 1e-6 && Math.Abs(o.Y1 - o.Y0 - r[3]) < 1e-6);
                }
            }
            // Cuatro fachadas distintas a la calle, de los mismos módulos.
            Assert.Equal(4, scenario.Dresses.Count(d => d.Kind == "casabaja" || d.Kind == "pajar" || d.Kind == "aragonesa" || d.Kind == "esquina"));
        }

        [Fact]
        public void DoorsGatesAndLanesAreWalkable()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            Assert.Empty(Geometry.RoadProblems(world, world.Streets));
            Assert.Empty(Geometry.DuplicateRoads(world.Streets));
            foreach (StreetSegment s in world.Streets.Where(s => s.Kind == "path"))
            {
                Assert.True(world.WalkableLine(s.Ax, s.Ay, s.Bx, s.By), s.Area + " " + s.Ax + "," + s.Ay + " no es transitable");
                foreach (Obstacle o in world.Obstacles)
                    Assert.False(s.Touches(o.X0, o.Y0, o.X1, o.Y1), s.Area + " toca " + Geometry.BlockLabel(o));
            }
            House baja = world.Houses.Single(h => h.X0 == 10);
            House esquina = world.Houses.Single(h => h.X0 == 36);
            Pathfinder finder = new Pathfinder(world);
            int street = world.NearestFree(2, 23.6, 1);
            int insideBaja = world.NearestFree(14, 16.5, 1);
            int yard = world.NearestFree(14, 10, 1);
            int backLane = world.NearestFree(14, 4, 1);
            int alley = world.NearestFree(47, 12, 1);
            int insideEsquina = world.NearestFree(40.5, 15.5, 1);
            int fountain = world.NearestFree(57, 23.6, 1);
            Assert.True(baja.Inside(world.CellX(insideBaja), world.CellY(insideBaja)));
            Assert.True(esquina.Inside(world.CellX(insideEsquina), world.CellY(insideEsquina)));
            Assert.NotEmpty(finder.Find(street, insideBaja, 1));
            Assert.NotEmpty(finder.Find(insideBaja, yard, 1));
            Assert.NotEmpty(finder.Find(yard, backLane, 1));
            Assert.NotEmpty(finder.Find(backLane, alley, 1));
            Assert.NotEmpty(finder.Find(alley, insideEsquina, 1));
            Assert.NotEmpty(finder.Find(insideEsquina, fountain, 1));
            // De la calle al camino de atrás en línea recta: puerta, casa, puerta del corral, corral y portón.
            foreach (double dx in new[] { -0.95, 0.0, 0.95 })
                Assert.True(world.WalkableLine(14 + dx, 21.5, 14 + dx, 4.0), "carril " + dx + " de la casa baja");
            // Por la casa de esquina, de la portada a la puerta del callejón.
            Assert.True(world.WalkableLine(39, 21.5, 39, 15.5));
            Assert.True(world.WalkableLine(39, 15.5, 46.5, 15.5));
        }

        [Fact]
        public void EveryPropGivesTheCoverTheCoreRecognisesAndCanBeReached()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            JsonElement props = Props();
            Pathfinder finder = new Pathfinder(world);
            int street = world.NearestFree(2, 23.6, 1);
            foreach (Dressing d in scenario.Dresses.Where(d => props.TryGetProperty(d.Kind, out _)))
            {
                Obstacle body = BodyOf(world, d);
                int expected = body.Tall ? 2 : 1;
                double cx = (body.X0 + body.X1) / 2.0, cy = (body.Y0 + body.Y1) / 2.0;
                double gap = World.BodyRadius + 0.2;
                // Un lado libre de la pieza desde el que, frente a alguien al otro lado, el núcleo da su cobertura.
                var sides = new[]
                {
                    (x: cx, y: body.Y1 + gap, tx: cx, ty: body.Y0 - 10.0),
                    (x: cx, y: body.Y0 - gap, tx: cx, ty: body.Y1 + 10.0),
                    (x: body.X1 + gap, y: cy, tx: body.X0 - 10.0, ty: cy),
                    (x: body.X0 - gap, y: cy, tx: body.X1 + 10.0, ty: cy),
                };
                bool found = false;
                foreach (var s in sides)
                {
                    if (world.Collides(s.x, s.y) || world.CoverAgainst(s.x, s.y, s.tx, s.ty) != expected) continue;
                    // Que no sea por otra pieza: en los 3 m que mira CoverAgainst no hay nada alto.
                    double reach = 3.0 / Math.Sqrt((s.tx - s.x) * (s.tx - s.x) + (s.ty - s.y) * (s.ty - s.y));
                    if (!body.Tall && !world.LineOfSight(s.x, s.y, s.x + (s.tx - s.x) * reach, s.y + (s.ty - s.y) * reach)) continue;
                    Assert.NotEmpty(finder.Find(street, world.NearestFree(s.x, s.y, 1), 1));
                    found = true;
                    break;
                }
                Assert.True(found, d.Kind + " en " + d.X0 + "," + d.Y0 + " no da cobertura " + (body.Tall ? "alta" : "baja") + " desde ningún lado libre");
            }
            // Desde la acera, los sacos protegen de quien dispara desde la portada, y por encima se ve.
            Dressing sacos = Assert.Single(scenario.Dresses, d => d.Kind == "sacos");
            double sx = (sacos.X0 + sacos.X1) / 2.0;
            Assert.Equal(1, world.CoverAgainst(sx, sacos.Y1 + 0.6, 31, 21));
            Assert.True(world.LineOfSight(sx, sacos.Y1 + 0.6, 31, 21));
            // La leñera del corral tapa la vista de quien se esconde detrás.
            Dressing lenera = Assert.Single(scenario.Dresses, d => d.Kind == "lenera");
            Assert.False(world.LineOfSight(lenera.X1 + 0.6, (lenera.Y0 + lenera.Y1) / 2.0, lenera.X0 - 0.2, (lenera.Y0 + lenera.Y1) / 2.0));
        }

        [Fact]
        public void TheStreetStaysClearToTheFountain()
        {
            Scenario scenario = Load();
            World world = scenario.CreateWorld();
            StreetSegment road = Assert.Single(world.Streets, s => s.Kind == "road");
            Assert.Equal(road.Ay, road.By, 6);
            // Tres carriles a lo largo de toda la calle: la utilería está en la acera, no en la calzada.
            foreach (double dy in new[] { -2.0, 0.0, 2.0 })
                Assert.True(world.WalkableLine(road.Ax + 4.0, road.Ay + dy, road.Bx, road.Ay + dy), "carril " + dy);
            foreach (Obstacle o in world.Obstacles)
                Assert.False(road.Touches(o.X0, o.Y0, o.X1, o.Y1), "la calzada toca " + Geometry.BlockLabel(o));
            Pathfinder finder = new Pathfinder(world);
            Assert.NotEmpty(finder.Find(world.NearestFree(2, 23.6, 1), world.NearestFree(57, 23.6, 1), 1));
            // La fuente sigue rematando el eje y se ve desde el arranque.
            Obstacle pillar = Assert.Single(world.Obstacles, o => o.Tall && o.X0 > road.Bx);
            Assert.True(world.LineOfSight(road.Ax + 8.0, road.Ay, (pillar.X0 + pillar.X1) / 2.0 - 0.6, (pillar.Y0 + pillar.Y1) / 2.0));
            // Cámaras a pie fuera de los muros; la del corral ve la puerta trasera de la casa baja por el portón.
            Assert.Equal(4, scenario.Cameras.Count);
            foreach (ScenarioCamera c in scenario.Cameras)
                if (c.Height < 3) Assert.False(world.Collides(c.X, c.Y), c.Name + " está dentro de un muro");
            ScenarioCamera corral = Assert.Single(scenario.Cameras, c => c.Name == "Corral");
            Assert.True(world.LineOfSight(corral.X, corral.Y, 14, 13.6));
        }

        [Fact]
        public void TheOtherMapsDoNotChange()
        {
            string[] mine = { "casabaja", "esquina", "carro", "barriles", "sacos", "abrevadero", "lenera", "tinajas" };
            // La Vega, su Ofensiva y el tramo de P3 no usan las piezas nuevas.
            foreach (string name in new[] { "pueblo_de_la_vega.scenario", "pueblo_de_la_vega_ofensiva.scenario", "tramo_casa_aragonesa.scenario" })
            {
                string path = Path.GetFullPath("Scenarios/" + name);
                Scenario other = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), r))).Scenario;
                Assert.DoesNotContain(other.Dresses, d => mine.Contains(d.Kind));
            }
            Assert.DoesNotContain("include", File.ReadAllText(File_).Split('\n').Select(l => l.Split(' ')[0]));
            ScenarioResult again = Scenario.Read(Scenario.Write(Load()));
            Assert.Equal("", again.Error);
        }
    }
}
