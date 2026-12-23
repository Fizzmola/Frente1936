using System;
using System.IO;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Puertas libres, ánimo, rendición, relevo y carácter; y las órdenes nuevas de los escenarios.</summary>
    public class SquadBehaviourTests
    {
        private static string Folder()
        {
            string folder = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(folder, "game"))) folder = Path.GetDirectoryName(folder);
            return Path.Combine(folder, "game", "Assets", "StreamingAssets", "Scenarios");
        }

        private static Scenario Load(string name)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.Combine(Folder(), name + ".scenario")), f => File.ReadAllText(Path.Combine(Folder(), f)));
            Assert.True(read.Scenario != null, name + ": " + read.Error);
            return read.Scenario;
        }

        [Theory]
        [InlineData("comarca_galeria")]
        [InlineData("pueblo_de_la_vega")]
        [InlineData("aren_real")]
        public void NadieTieneSuPuestoEnUnaPuerta(string map)
        {
            Simulation sim = Load(map).Start();
            for (int t = 0; t < 1200; t++) sim.Step();
            int slots = 0, doors = 0;
            foreach (Squad q in sim.Squads)
            {
                if (q.SectorIndex < 0) continue;
                for (int m = 0; m < q.SlotX.Length; m++)
                {
                    slots++;
                    if (sim.World.IsNarrow(sim.World.CellAt(q.SlotX[m], q.SlotY[m]))) doors++;
                }
            }
            Assert.True(slots > 0 && doors * 20 <= slots, doors + " de " + slots + " puestos cortan un paso");
        }

        [Fact]
        public void UnHuecoEntreDosMurosEsEstrechoYElCampoAbiertoNo()
        {
            World w = new World(40, 40, new[] { new Obstacle(0, 19, 18, 21, true), new Obstacle(20.6, 19, 40, 21, true) }, new Sector[0]);
            Assert.False(w.IsNarrow(w.CellAt(10, 10)));
            bool any = false;
            for (double x = 17; x < 24; x += 1) any |= w.IsNarrow(w.CellAt(x, 19)) || w.IsNarrow(w.CellAt(x, 21));
            Assert.True(any);
        }

        private static Simulation Lonely(out Soldier alone, out Soldier a, out Soldier b)
        {
            MatchConfig c = new MatchConfig();
            c.Size0 = 2;
            c.Size1 = 2;
            c.Seed = 5;
            Simulation sim = new Simulation(TestField.Create(), c, new Rule[0]);
            alone = sim.Soldiers[0];
            a = sim.Soldiers[2];
            b = sim.Soldiers[3];
            sim.Soldiers[1].Alive = false;
            sim.Soldiers[1].RespawnTick = int.MaxValue;
            a.X = alone.X + 8;
            a.Y = alone.Y;
            b.X = alone.X + 8;
            b.Y = alone.Y + 2;
            foreach (Soldier e in new[] { a, b })
            {
                alone.Knowledge.Learn(e.Id, e.X, e.Y, sim.Tick, 1.0);
                alone.Knowledge.Visible[e.Id] = true;
            }
            alone.Mind.Shaken = true;
            alone.Morale = 0.05;
            alone.Health = 30.0;
            return sim;
        }

        [Fact]
        public void SoloHeridoYSinAnimoSeEntregaYLosEnemigosDejanDeVerleComoAmenaza()
        {
            Soldier alone, a, b;
            Simulation sim = Lonely(out alone, out a, out b);
            sim.Think(alone);
            Assert.True(alone.Surrendered);
            Assert.False(alone.Intent.Fire);
            for (int t = 0; t <= Simulation.SurrenderTicks + 1; t++) sim.Step();
            Assert.False(alone.Alive);
            Assert.Equal(1, sim.Metrics.Surrenders);
            Assert.False(a.Knowledge.Visible[alone.Id]);
        }

        [Fact]
        public void QuienConservaElAnimoOTieneALosSuyosAlLadoNoSeEntrega()
        {
            Soldier alone, a, b;
            Simulation sim = Lonely(out alone, out a, out b);
            sim.Soldiers[1].Alive = true;
            sim.Soldiers[1].X = alone.X - 3;
            sim.Soldiers[1].Y = alone.Y;
            sim.Think(alone);
            Assert.False(alone.Surrendered);
            sim = Lonely(out alone, out a, out b);
            alone.Mind.Shaken = false;
            alone.Morale = 0.9;
            sim.Think(alone);
            Assert.False(alone.Surrendered);
        }

        [Fact]
        public void ElCaracterSeRepiteEnLosDosBandos()
        {
            Simulation sim = new Simulation(TestField.Create(), MatchConfig.Battle32(1), new Rule[0]);
            double sum = 0.0;
            for (int i = 0; i < 32; i++)
            {
                Assert.Equal(sim.Soldiers[i].Temper, sim.Soldiers[32 + i].Temper);
                Assert.InRange(sim.Soldiers[i].Temper, -1.0, 1.0);
                sum += sim.Soldiers[i].Temper;
            }
            Assert.True(Math.Abs(sum) < 6.0, "suma " + sum);
        }

        [Fact]
        public void ElRelevoNoRecaeEnElSanitarioSiHayOtro()
        {
            Simulation sim = new Simulation(TestField.Create(), MatchConfig.Battle32(1), new Rule[0]);
            foreach (Squad q in sim.Squads)
            {
                foreach (Soldier s in q.Members) if (s.Id == q.LeaderId) s.Alive = false;
                q.Update(sim.World, 1);
                foreach (Soldier s in q.Members) if (s.Id == q.LeaderId) Assert.False(s.IsMedic);
            }
        }

        [Fact]
        public void TodosLosMapasTienenClaseYSeConservaAlGuardar()
        {
            foreach (string file in Directory.GetFiles(Folder(), "*.scenario"))
            {
                Scenario s = Load(Path.GetFileNameWithoutExtension(file));
                Assert.Contains(s.Purpose, Scenario.Purposes);
            }
            Assert.Equal("historico", Load("belchite_plaza").Purpose);
            Scenario village = Load("pueblo_mediterraneo");
            Assert.True(village.Tight);
            Assert.True(village.CreateWorld().Fine);
        }

        [Theory]
        [InlineData("pueblo_de_la_vega")]
        [InlineData("pueblo_mediterraneo")]
        public void NingunTaludEntreTerrazasPasaDe45Grados(string map)
        {
            World w = Load(map).CreateWorld();
            for (double x = 2; x < w.Width - 4; x += 2)
                for (double y = 2; y < w.Height - 4; y += 2)
                {
                    if (!w.IsFree(w.CellAt(x, y)) || !w.IsFree(w.CellAt(x + 2, y))) continue;
                    Assert.True(Math.Abs(w.Ground(x + 2, y) - w.Ground(x, y)) <= 2.0, map + " en " + x + "," + y);
                }
        }
    }
}
