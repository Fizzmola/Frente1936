using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisión 5: las marcas solo informan a la escuadra cercana de lo que el que marca tiene delante.</summary>
    public sealed class SpotTests
    {
        private static Simulation Vega()
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/pueblo_de_la_vega.scenario"), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario.Start();
        }

        [Fact]
        public void MarkReachesOnlyNearbySquadMates()
        {
            Simulation sim = Vega();
            Soldier me = sim.Soldiers.First(s => s.Side == 0);
            Soldier mate = sim.Soldiers.First(s => s.Side == 0 && s != me && s.SquadIndex == me.SquadIndex);
            Soldier far = sim.Soldiers.Last(s => s.Side == 0 && s.SquadIndex == me.SquadIndex);
            Soldier other = sim.Soldiers.First(s => s.Side == 0 && s.SquadIndex != me.SquadIndex);
            Soldier enemy = sim.Soldiers.First(s => s.Side == 1);
            Assert.True(sim.AssignController(me.Id, 7));
            // Campo abierto al oeste de la base: el enemigo a 20 m delante.
            me.X = 20.0; me.Y = 20.0; me.LookX = 1.0; me.LookY = 0.0;
            enemy.X = 40.0; enemy.Y = 20.0;
            mate.X = 22.0; mate.Y = 24.0;
            far.X = 20.0; far.Y = 140.0;
            other.X = 21.0; other.Y = 22.0;
            foreach (Soldier s in new[] { mate, far, other }) s.Knowledge.Forget(enemy.Id);
            Assert.True(sim.World.LineOfSight(me.X, me.Y, enemy.X, enemy.Y), "sin línea de vista en la prueba");
            Assert.Equal(enemy.Id, sim.Spot(7, me.Id));
            Assert.True(mate.Knowledge.Tick[enemy.Id] >= 0);
            Assert.Equal(-1, far.Knowledge.Tick[enemy.Id]);
            Assert.Equal(-1, other.Knowledge.Tick[enemy.Id]);
            Assert.Contains(sim.Spots, k => k.Target == enemy.Id && k.Side == 0);
        }

        [Fact]
        public void NothingToMarkWhenLookingAway()
        {
            Simulation sim = Vega();
            Soldier me = sim.Soldiers.First(s => s.Side == 0);
            Soldier enemy = sim.Soldiers.First(s => s.Side == 1);
            Assert.True(sim.AssignController(me.Id, 7));
            me.X = 20.0; me.Y = 20.0; me.LookX = -1.0; me.LookY = 0.0;
            enemy.X = 40.0; enemy.Y = 20.0;
            Assert.Equal(-1, sim.Spot(7, me.Id));
            Assert.Empty(sim.Spots);
        }
    }
}
