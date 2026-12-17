using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Revisión 5, bloque C: muros y vallas destructibles por estados, con mapa, rutas y guardado.</summary>
    public sealed class BreakableTests
    {
        private const string Field = "version 1\nname Muro\nsize 80 60\nbase 10 70\nside 0 A\nside 1 B\n"
            + "squadsize 4\nsquad rifle rifle rifle engineer\n"
            + "sector Centro 40 30 6\n"
            + "breakable 39 24 1 12 wall\n"
            + "breakable 20 45 8 0.3 fence\n";

        private static Scenario Battle()
        {
            ScenarioResult result = Scenario.Read(Field);
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        /// <summary>Sin enemigos: el campo de prueba es abierto y nadie debe interrumpir la obra.</summary>
        private static Simulation Start()
        {
            Simulation sim = Battle().Start();
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side != 1) continue;
                s.Alive = false;
                s.RespawnTick = int.MaxValue;
            }
            return sim;
        }

        private static void Blast(Simulation sim, Soldier thrower, double x, double y)
        {
            sim.Grenades.Add(new Grenade { X = x, Y = y, FromX = x, FromY = y, Owner = thrower.Id, Side = thrower.Side, ThrowTick = sim.Tick + 1 - Grenade.FuseTicks, LandTick = sim.Tick });
            for (int i = 0; i < 3; i++) sim.Step();
        }

        [Fact]
        public void ScenarioKeepsBreakablesWhenWritten()
        {
            Scenario s = Scenario.Read(Field).Scenario;
            ScenarioResult again = Scenario.Read(Scenario.Write(s));
            Assert.Equal("", again.Error);
            Assert.Equal(2, again.Scenario.Breakables.Count);
            Assert.True(again.Scenario.Breakables[0].Tall);
            Assert.False(again.Scenario.Breakables[1].Tall);
        }

        [Fact]
        public void WallGoesThroughStatesAndOpensTheWay()
        {
            Simulation sim = Start();
            Breakable wall = sim.World.Breakables[0];
            Soldier rifle = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Assert.Equal(Breakable.Intact, wall.State);
            Assert.False(sim.World.LineOfSight(30, 30, 50, 30));
            Assert.True(sim.World.Collides(39.5, 30));

            Blast(sim, rifle, 37.5, 30);
            Assert.Equal(Breakable.Damaged, wall.State);
            Assert.False(sim.World.LineOfSight(30, 30, 50, 30));

            Blast(sim, rifle, 37.5, 30);
            Assert.Equal(Breakable.Partial, wall.State);
            // Medio derruido: deja ver y protege como cobertura baja, pero aún corta el paso.
            Assert.True(sim.World.LineOfSight(30, 30, 50, 30));
            Assert.Equal(1, sim.World.CoverAgainst(38.0, 30, 50, 30));
            Assert.True(sim.World.Collides(39.5, 30));

            Blast(sim, rifle, 37.5, 30);
            Assert.Equal(Breakable.Destroyed, wall.State);
            Assert.False(sim.World.Collides(39.5, 30));
            Assert.Contains(sim.Events, e => e.Type == GameEvent.StructureChanged);
            Assert.Equal(3, sim.Metrics.StructureChanges);
        }

        [Fact]
        public void EngineerChargeDemolishesFaster()
        {
            Simulation sim = Start();
            Soldier engineer = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Arsenal.Engineer);
            Blast(sim, engineer, 37.5, 30);
            Assert.Equal(Breakable.Destroyed, sim.World.Breakables[0].State);
        }

        [Fact]
        public void FenceBreaksAndEngineerRebuildsOnceWithSupplies()
        {
            Simulation sim = Start();
            Breakable fence = sim.World.Breakables[1];
            Soldier engineer = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Arsenal.Engineer);
            Assert.Equal(Simulation.EngineerSupplies, engineer.Supplies);
            Blast(sim, engineer, 24, 43.5);
            Assert.Equal(Breakable.Destroyed, fence.State);

            Assert.True(sim.AssignController(engineer.Id, 3));
            engineer.X = 24; engineer.Y = 47; engineer.Riding = -1;
            Assert.Equal(Simulation.BreakTarget + 1, sim.RebuildSite(engineer));
            for (int i = 0; i <= Breakable.RepairTicks + 2; i++)
            {
                Assert.True(sim.Submit(3, engineer.Id, new Intent { Rebuild = true, LookY = -1.0 }));
                sim.Step();
                engineer.X = 24; engineer.Y = 47;
            }
            Assert.Equal(Breakable.Intact, fence.State);
            Assert.True(fence.RebuiltBy(0));
            Assert.Equal(Simulation.EngineerSupplies - 1, engineer.Supplies);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.StructureRepaired);

            // Una vez por bando: rota de nuevo, ya no se puede rehacer.
            Blast(sim, engineer, 24, 43.5);
            Assert.Equal(-1, sim.RebuildSite(engineer));
        }

        [Fact]
        public void RuinsStartInTheirStateAndARepairedWallBlocksSightAgain()
        {
            string text = Field.Replace("breakable 39 24 1 12 wall\n", "breakable 39 24 1 12 wall partial\n").Replace("8 0.3 fence\n", "8 0.3 fence destroyed\n");
            ScenarioResult result = Scenario.Read(text);
            Assert.Equal("", result.Error);
            ScenarioResult again = Scenario.Read(Scenario.Write(result.Scenario));
            Assert.Equal("", again.Error);
            Assert.Equal(new[] { Breakable.Partial, Breakable.Destroyed }, again.Scenario.BreakableStates.ToArray());
            Simulation sim = again.Scenario.Start();
            Breakable wall = sim.World.Breakables[0];
            Assert.Equal(Breakable.Partial, wall.State);
            Assert.Equal(Breakable.Destroyed, sim.World.Breakables[1].State);
            Assert.True(sim.World.LineOfSight(30, 30, 50, 30));
            Assert.True(sim.World.Collides(39.5, 30));

            foreach (Soldier s in sim.Soldiers.Where(s => s.Side == 1)) { s.Alive = false; s.RespawnTick = int.MaxValue; }
            Soldier engineer = sim.Soldiers.First(s => s.Side == 0 && s.Kind == Arsenal.Engineer);
            Assert.True(sim.AssignController(engineer.Id, 3));
            for (int i = 0; i <= Breakable.RepairTicks + 2; i++)
            {
                engineer.X = 37.5; engineer.Y = 30;
                Assert.True(sim.Submit(3, engineer.Id, new Intent { Rebuild = true, LookX = 1.0 }));
                sim.Step();
            }
            Assert.Equal(Breakable.Intact, wall.State);
            Assert.False(sim.World.LineOfSight(30, 30, 50, 30));
        }

        [Fact]
        public void PartialFenceIsRejected()
        {
            Assert.NotEqual("", Scenario.Read(Field.Replace("8 0.3 fence\n", "8 0.3 fence partial\n")).Error);
        }

        [Fact]
        public void SaveKeepsTheState()
        {
            Scenario battle = Battle();
            Simulation sim = battle.Start();
            Soldier rifle = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Blast(sim, rifle, 37.5, 30);
            Blast(sim, rifle, 37.5, 30);
            Assert.Equal(Breakable.Partial, sim.World.Breakables[0].State);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(battle, sim));
            Assert.Equal("", loaded.Error);
            Simulation copy = loaded.Sim;
            Assert.Equal(Breakable.Partial, copy.World.Breakables[0].State);
            Assert.True(copy.World.LineOfSight(30, 30, 50, 30));
        }
    }
}
