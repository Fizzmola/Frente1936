using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// L0-01 · Campo de pruebas plano (campo_de_pruebas.scenario): blancos a distancias marcadas y una pista con
    /// muro, parapeto, escalón, ventana, puerta y rampa. Las alturas que dibuja Unity (FlatRange) se contrastan
    /// aquí con lo que el núcleo lee de verdad: tipo de cuerpo, vista, franqueo, rutas y relieve.
    /// </summary>
    public sealed class FlatRangeTests
    {
        private const double FiringLine = 80.0;

        private static Scenario Load()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/campo_de_pruebas.scenario"));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario;
        }

        private static Dressing Piece(Scenario s, string kind)
        {
            return s.Dresses.Single(d => d.Kind == kind);
        }

        private static Obstacle Body(World w, Dressing d)
        {
            return w.Obstacles.Single(o => !o.Water && o.X0 == d.X0 && o.Y0 == d.Y0 && o.X1 == d.X1 && o.Y1 == d.Y1);
        }

        [Fact]
        public void TheRangeIsAFlatTrainingMapWithInspectionCameras()
        {
            Scenario s = Load();
            Assert.True(s.Config.Training);
            Assert.Equal("Campo de pruebas plano", s.Name);
            Assert.Equal("Campo de pruebas plano (L0)", s.MapName);
            Assert.Equal(FiringLine, s.Base0);
            // F6, F7, F8 y F10 saltan a las cuatro primeras.
            Assert.Equal(new[] { "Pista", "Galeria", "Ventana", "Referencia" }, s.Cameras.Take(4).Select(c => c.Name).ToArray());
            World w = s.CreateWorld();
            foreach (ScenarioCamera c in s.Cameras)
            {
                if (c.Height < 3) Assert.False(w.Collides(c.X, c.Y), "cámara dentro de un obstáculo: " + c.Name);
            }
            // Despejado: toda la pista queda detrás de la línea de tiro y la galería es llana.
            foreach (Obstacle o in w.Obstacles) Assert.True(o.X1 < FiringLine - 10.0, "obstáculo en la galería en x " + o.X0);
            Assert.Single(s.Mesas);
            for (double x = FiringLine; x < w.Width; x += 5.0)
                for (double y = 2.0; y < w.Height; y += 5.0) Assert.Equal(0.0, w.Ground(x, y));
            string once = Scenario.Write(s);
            Assert.Equal(once, Scenario.Write(Scenario.Read(once).Scenario));
        }

        [Fact]
        public void APieceOnTheWrongKindOfBodyIsRejected()
        {
            string ok = "version 1\nname X\nsize 100 80\nsector A 50 40 10\nforce 0 5 5\nforce 1 5 5\n";
            Assert.Equal("", Scenario.Read(ok + "wall 10 10 0.4 4\ndress muro 10 10 0.4 4\ncover 20 10 1 4\ndress escalon 20 10 1 4\n").Error);
            Assert.Contains("va sobre un 'cover'", Scenario.Read(ok + "wall 10 10 0.4 4\ndress ventana 10 10 0.4 4\n").Error);
            Assert.Contains("va sobre un 'wall'", Scenario.Read(ok + "cover 10 10 0.4 4\ndress muro 10 10 0.4 4\n").Error);
            Assert.Contains("no coincide", Scenario.Read(ok + "dress parapeto 10 10 0.6 4\n").Error);
            Assert.Equal("", Scenario.Read(ok + "dress marca 10 10 0.4 60\n").Error);
        }

        [Fact]
        public void TargetsStandOnTheMarkedDistances()
        {
            Scenario s = Load();
            Simulation sim = s.Start();
            Soldier[] targets = sim.Soldiers.Where(t => t.Side == 1).ToArray();
            Assert.Equal(24, targets.Length);
            double[] marks = s.Dresses.Where(d => d.Kind == "marca" && d.X1 - d.X0 < 1.0).Select(d => (d.X0 + d.X1) / 2.0 - FiringLine).ToArray();
            Assert.Contains(0.0, marks);
            Assert.Contains(25.0, marks);
            foreach (double distance in FlatRange.TargetDistances)
            {
                Assert.Contains(distance, marks);
                Soldier[] line = targets.Where(t => Math.Abs(t.X - FiringLine - distance) <= 1.0 + 1e-9).ToArray();
                Assert.True(line.Length == 6, distance + " m: " + line.Length + " blancos");
                Assert.Contains(s.Landmarks, l => l.Name == distance + " m" && l.X == FiringLine + distance);
            }
            // Los reclutas aparecen en la línea de tiro.
            foreach (Soldier r in sim.Soldiers.Where(t => t.Side == 0)) Assert.True(Math.Abs(r.X - FiringLine) <= 1.0 + 1e-9, "recluta en x " + r.X);
        }

        [Fact]
        public void DeclaredHeightsAgreeWithWhatTheCoreReads()
        {
            Scenario s = Load();
            World w = s.CreateWorld();
            double stand = Simulation.BodyHeight(false, false) + Simulation.BodyHeightMargin;

            // Cada pieza va sobre el tipo de cuerpo que corresponde a su altura.
            foreach (Dressing d in s.Dresses.Where(d => FlatRange.IsPiece(d.Kind)))
                Assert.Equal(FlatRange.TallKinds.Contains(d.Kind), Body(w, d).Tall);

            // Muro: tapa a un soldado de pie entero, y el núcleo corta la vista a través de él.
            Assert.True(FlatRange.WallHeight > stand);
            Dressing wall = s.Dresses.First(d => d.Kind == "muro" && d.X0 == 56);
            double wy = (wall.Y0 + wall.Y1) / 2.0;
            Assert.False(w.LineOfSight(wall.X0 - 3.0, wy, wall.X1 + 3.0, wy));

            // Parapeto: por encima de los ojos de quien está tumbado y por debajo de los de quien está agachado.
            Assert.True(FlatRange.LowCoverHeight > Simulation.EyeHeight(false, true));
            Assert.True(FlatRange.LowCoverHeight < Simulation.EyeHeight(true, false));
            Dressing parapet = Piece(s, "parapeto");
            double py = (parapet.Y0 + parapet.Y1) / 2.0;
            Assert.True(w.LineOfSight(parapet.X0 - 3.0, py, parapet.X1 + 3.0, py));
            Assert.Equal(1, w.CoverAgainst(parapet.X0 - 0.6, py, parapet.X1 + 20.0, py));

            // Escalón: más bajo que el parapeto y con fondo suficiente para aterrizar al otro lado.
            Dressing step = Piece(s, "escalon");
            Assert.True(FlatRange.StepHeight < FlatRange.LowCoverHeight);
            Assert.True(step.X1 - step.X0 < Simulation.VaultLanding);

            // Ventana: el hueco de 1,2 m entre dos tramos de muro; los ojos de pie quedan dentro del hueco.
            Dressing window = Piece(s, "ventana");
            Assert.Equal(FlatRange.WindowWidth, window.Y1 - window.Y0, 6);
            Assert.True(w.Obstacles.Any(o => o.Tall && o.X0 == window.X0 && o.Y1 == window.Y0), "falta el muro sur de la ventana");
            Assert.True(w.Obstacles.Any(o => o.Tall && o.X0 == window.X0 && o.Y0 == window.Y1), "falta el muro norte de la ventana");
            Assert.True(FlatRange.WindowSill < Simulation.EyeHeight(true, false));
            Assert.True(Simulation.EyeHeight(false, false) < FlatRange.WindowTop && FlatRange.WindowTop < FlatRange.WallHeight);
            double cy = (window.Y0 + window.Y1) / 2.0;
            Assert.True(w.LineOfSight(window.X0 - 3.0, cy, window.X1 + 3.0, cy), "por la ventana se ve");
            Assert.False(w.LineOfSight(window.X0 - 3.0, window.Y0 - 1.0, window.X1 + 3.0, window.Y0 - 1.0), "por el muro de al lado, no");
            // Una ventana no es un paso: la IA no salta y su ruta no la atraviesa.
            Assert.False(w.WalkableLine(window.X0 - 2.0, cy, window.X1 + 2.0, cy));

            // Puerta: la de las casas del núcleo, 3 m de ancho; el dintel deja pasar a un soldado de pie.
            House house = w.Houses.Single();
            Assert.Equal(2, house.Doors.Length);
            JsonElement core = JsonDocument.Parse(File.ReadAllText("Casas/medidas.json")).RootElement.GetProperty("core");
            Assert.Equal(House.DoorWidth, core.GetProperty("door_width").GetDouble(), 6);
            Assert.Equal(FlatRange.DoorClear, core.GetProperty("unity_door_clear").GetDouble(), 6);
            Assert.True(FlatRange.DoorClear >= stand);
            double doorY = house.Y0 + house.Doors[0].Offset;
            Assert.True(w.WalkableLine(house.X0 - 2.0, doorY, house.X1 + 2.0, doorY), "no se cruza la casa de puerta a puerta");
            int west = w.NearestFree(house.X0 - 3.0, doorY, 1), east = w.NearestFree(house.X1 + 3.0, doorY, 1);
            int[] route = new Pathfinder(w).Find(west, east, 1);
            Assert.Contains(route, cell => house.Inside(w.CellX(cell), w.CellY(cell)));

            // Rampa: 1,5 m arriba, llano al pie y una pendiente que se sube andando (menos de 17 grados).
            Mesa ramp = s.Mesas[0];
            Assert.Equal(1.5, w.Ground(ramp.X, ramp.Y), 3);
            Assert.Equal(0.0, w.Ground(ramp.X + ramp.Base + 1.0, ramp.Y), 6);
            double steepest = 0.0;
            for (double d = 0.0; d < ramp.Base + 2.0; d += 0.5)
                steepest = Math.Max(steepest, Math.Abs(w.Ground(ramp.X + d + 0.5, ramp.Y) - w.Ground(ramp.X + d, ramp.Y)) / 0.5);
            Assert.True(steepest < Math.Tan(17.0 * Math.PI / 180.0), "pendiente " + steepest);

            // Zona del soldado de referencia: libre, llana y a la vista de su cámara.
            Dressing zone = s.Dresses.Single(d => d.Kind == "marca" && d.X1 - d.X0 > 1.0);
            ScenarioCamera eye = s.Cameras.Single(c => c.Name == "Referencia");
            for (double x = zone.X0 + 0.5; x < zone.X1; x += 1.0)
                for (double y = zone.Y0 + 0.5; y < zone.Y1; y += 1.0)
                {
                    Assert.False(w.Collides(x, y));
                    Assert.Equal(0.0, w.Ground(x, y));
                    Assert.True(w.LineOfSight(eye.X, eye.Y, x, y));
                }
        }

        private static (Simulation sim, Soldier me) Player(double x, double y)
        {
            Simulation sim = Load().Start();
            Soldier me = sim.Soldiers.First(t => t.Side == 0);
            Assert.True(sim.AssignController(me.Id, 7));
            me.X = x;
            me.Y = y;
            return (sim, me);
        }

        /// <summary>Corre hacia dirX y pulsa Espacio; devuelve la altura máxima del arco y deja al soldado aterrizado.</summary>
        private static double Jump(Simulation sim, Soldier me, double dirX)
        {
            Intent go = new Intent { LookX = dirX, LookY = 0.0, MoveX = dirX, MoveY = 0.0, Jump = true };
            sim.Submit(7, me.Id, go);
            sim.Step();
            double peak = 0.0;
            for (int i = 0; i < Simulation.JumpTicks + 2; i++)
            {
                peak = Math.Max(peak, sim.JumpHeight(me, 0.0));
                sim.Submit(7, me.Id, new Intent { LookX = dirX, LookY = 0.0 });
                sim.Step();
            }
            Assert.False(sim.Airborne(me));
            Assert.False(sim.Collides(me.X, me.Y));
            return peak;
        }

        [Fact]
        public void ThePlayerVaultsTheStepTheParapetAndTheWindowButNotTheWall()
        {
            Scenario s = Load();
            foreach (string kind in new[] { "escalon", "parapeto", "ventana" })
            {
                Dressing d = Piece(s, kind);
                double y = (d.Y0 + d.Y1) / 2.0;
                // El escalón y el parapeto se cruzan hacia el oeste; la ventana, hacia el este.
                bool west = kind != "ventana";
                var (sim, me) = Player(west ? d.X1 + 0.9 : d.X0 - 0.7, y);
                double peak = Jump(sim, me, west ? -1.0 : 1.0);
                Assert.True(west ? me.X < d.X0 : me.X > d.X1, kind + ": aterriza en x " + me.X);
                Assert.True(peak >= FlatRange.Height(kind), kind + ": el arco sube " + peak + " m");
            }
            Dressing wall = s.Dresses.First(d => d.Kind == "muro" && d.X0 == 56);
            var (simWall, meWall) = Player(wall.X1 + 0.9, (wall.Y0 + wall.Y1) / 2.0);
            double jump = Jump(simWall, meWall, -1.0);
            Assert.True(meWall.X > wall.X1, "atraviesa el muro: x " + meWall.X);
            Assert.True(jump < FlatRange.WallHeight);
        }

        [Fact]
        public void AHeadlessDrillRunsToTheEnd()
        {
            Scenario s = Load();
            Simulation sim = s.Start();
            int limit = s.Config.MaxMinutes * 60 * Simulation.TicksPerSecond;
            while (!sim.Finished && sim.Tick <= limit + 10) sim.Step();
            Assert.True(sim.Finished, "la práctica no termina en " + s.Config.MaxMinutes + " min");
            int firstTarget = s.Config.Size0;
            Assert.Contains(sim.Events, e => e.Type == GameEvent.Death && e.A >= firstTarget);
            Assert.DoesNotContain(sim.Events, e => e.Type == GameEvent.Shot && e.A >= firstTarget);
        }
    }
}
