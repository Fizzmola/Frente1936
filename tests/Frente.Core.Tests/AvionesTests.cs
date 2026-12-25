using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    /// <summary>La IA a los mandos del avión en el Arén grande: despega, ataca, vuelve y no se estrella sola.</summary>
    public class AvionesTests
    {
        private readonly ITestOutputHelper output;
        public AvionesTests(ITestOutputHelper output) { this.output = output; }

        private static Scenario Read(string file)
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game", "Assets"))) folder = Path.GetDirectoryName(folder);
            folder = Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(folder, file)), name => File.ReadAllText(Path.Combine(folder, name)));
            Assert.Equal("", read.Error);
            return read.Scenario;
        }

        [Fact]
        public void BotsFlyBombLandAndRarelyCrash()
        {
            Scenario s = Read("aren_grande.scenario");
            s.Config.Seed = 5;
            Simulation sim = s.Start();
            int bombs = 0, crashes = 0, shot = 0;
            double air = 0;
            Dictionary<int, int> phase = new Dictionary<int, int>();
            int misses = 0;
            double[] health = new double[sim.World.Vehicles.Length];
            int[] byPlane = new int[2];
            for (int t = 0; t < 900 * 20 && !sim.Finished; t++)
            {
                Dictionary<int, string> before = sim.World.Vehicles.Where(v => v.Model.Flies && !v.Wrecked).ToDictionary(v => v.Id, v => (v.Flying ? "vuela" : "suelo") + " fase " + v.TripRetries + " lift " + v.Lift.ToString("0") + " vel " + v.Speed.ToString("0") + " en " + (int)v.X + " " + (int)v.Y + " vida " + (int)v.Health);
                foreach (Vehicle v in sim.World.Vehicles) health[v.Id] = v.Health;
                sim.Step();
                foreach (Vehicle v in sim.World.Vehicles)
                {
                    if (!v.Model.Flies || !v.Flying) continue;
                    air += 0.05;
                    int was;
                    phase.TryGetValue(v.Id, out was);
                    if (was == 4 && v.TripRetries == 3)
                    {
                        misses++;
                        double c = Math.Cos(v.HomeHeading), n = Math.Sin(v.HomeHeading), ax = v.X - v.HomeX, ay = v.Y - v.HomeY;
                        output.WriteLine($"{t / 20,4} s avión {v.Id} no aterriza: a lo largo {ax * c + ay * n:0}, de lado {-ax * n + ay * c:0}, alto {v.Lift:0.0}, vel {v.Speed:0}, giro {(v.Heading - v.HomeHeading) * 57.3:0}°");
                    }
                    phase[v.Id] = v.TripRetries;
                }
                foreach (GameEvent e in sim.Events.Where(e => e.Tick == sim.Tick - 1))
                {
                    if (e.Type == GameEvent.BombDropped) { bombs++; byPlane[sim.World.Vehicles[e.B].Side]++; }
                    if (e.Type == GameEvent.VehicleDestroyed && sim.World.Vehicles[e.A].Model.Flies)
                    {
                        // Acribillado, el piloto salta y el avión cae solo: eso es un derribo.
                        bool own = health[e.A] > VehicleModel.Plane.MaxHealth * 0.15 && (e.B < 0 || sim.Soldiers[e.B].Side == sim.World.Vehicles[e.A].Side);
                        if (own) crashes++; else shot++;
                        output.WriteLine($"{t / 20,4} s avión {e.A} {(own ? "se estrella" : "derribado")}: " + (before.ContainsKey(e.A) ? before[e.A] : "sin piloto"));
                    }
                }
                if (t % 1200 == 0)
                    output.WriteLine($"{t / 20,4} s " + string.Join(" | ", sim.World.Vehicles.Where(v => v.Model.Armed).Select(v => v.Model.Key + v.Side + (v.Wrecked ? " roto" : v.Driver < 0 ? " vacío" : (v.Flying ? " vuela " : " suelo ") + sim.Soldiers[v.Driver].Mind.Reason) + " b" + v.Shells)));
            }
            output.WriteLine($"despegues {sim.Metrics.TakeOffs}, tomas {sim.Metrics.Landings}, bombas {bombs} ({byPlane[0]}/{byPlane[1]}), estrellados solos {crashes}, derribados {shot}, {air:0} s en el aire, casas y tapias rotas {sim.Metrics.StructureChanges}, minuto {sim.Tick / 1200}");
            Assert.True(sim.Metrics.TakeOffs >= 4, "solo despegan " + sim.Metrics.TakeOffs);
            Assert.True(bombs >= 8, "solo sueltan " + bombs + " bombas");
            Assert.True(byPlane[0] > 0 && byPlane[1] > 0);
            Assert.True(sim.Metrics.Landings >= 2, "solo aterrizan " + sim.Metrics.Landings);
            Assert.True(misses <= sim.Metrics.Landings, misses + " intentos de aterrizar fallidos");
            Assert.True(crashes * 3 <= sim.Metrics.TakeOffs, crashes + " estrellados de " + sim.Metrics.TakeOffs);
        }
    }
}
