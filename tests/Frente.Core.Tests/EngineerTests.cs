using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-034: el Ingeniero levanta sacos terreros en anclajes fijos del escenario.</summary>
    public sealed class EngineerTests
    {
        private static string Text()
        {
            return File.ReadAllText("Scenarios/village_32.scenario");
        }

        private static Scenario Village(long seed)
        {
            ScenarioResult r = Scenario.Read(Text());
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        /// <summary>Ingeniero del bando 0 en manos de un jugador, quieto a 1,5 m al este del primer anclaje (113 76 1 5).</summary>
        private static Soldier Engineer(Simulation sim, int controller)
        {
            Soldier me = null;
            foreach (Soldier s in sim.Soldiers)
            {
                if (me == null && s.Side == 0 && s.Kind == Arsenal.Engineer) me = s;
            }
            Assert.NotNull(me);
            Assert.True(sim.AssignController(me.Id, controller));
            me.X = 115.5;
            me.Y = 78.5;
            // Sin bando 1 en el campo: que nadie le dispare mientras trabaja (solo se prueba la regla).
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side != 1) continue;
                s.Alive = false;
                s.RespawnTick = int.MaxValue;
            }
            return me;
        }

        private static void Hold(Simulation sim, Soldier me, int controller, int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                Assert.True(sim.Submit(controller, me.Id, new Intent { Rebuild = true, LookX = -1.0 }), "tic " + sim.Tick + " vivo " + me.Alive + " vida " + me.Health + " mando " + me.ControllerId);
                sim.Step();
            }
        }

        [Fact]
        public void EverySquadHasAnEngineerAndTheVillageHasMirroredAnchors()
        {
            Simulation sim = Village(3).Start();
            int[] engineers = new int[2];
            foreach (Soldier s in sim.Soldiers) if (s.Kind == Arsenal.Engineer) engineers[s.Side]++;
            Assert.True(engineers[0] >= 1 && engineers[0] == engineers[1], "ingenieros: " + engineers[0] + " y " + engineers[1]);
            Assert.Equal(6, sim.World.Sandbags.Length);
            foreach (Sandbags b in sim.World.Sandbags)
            {
                Assert.False(b.Built);
                Assert.Equal(-1, b.BuiltBy);
            }
            // Sin levantar no estorban: se pasa y se ve a través.
            Assert.False(sim.World.Collides(113.5, 78.5));
            Assert.True(sim.World.IsFree(sim.World.CellAt(113.5, 78.5)));
        }

        [Fact]
        public void EngineerBuildsAfterEightSecondsOnceAndTheGridChangesLocally()
        {
            Simulation sim = Village(5).Start();
            Soldier me = Engineer(sim, 1);
            Sandbags b = sim.World.Sandbags[0];
            Assert.Equal(Simulation.SandbagTarget, sim.RebuildSite(me));
            Hold(sim, me, 1, Sandbags.BuildTicks - 1);
            Assert.False(b.Built);
            Assert.Equal(Sandbags.BuildTicks - 1, me.RebuildProgress);
            Hold(sim, me, 1, 2);
            Assert.True(b.Built);
            Assert.Equal(0, b.BuiltBy);
            Assert.Equal(1, sim.Metrics.SandbagsBuilt);
            Assert.Single(sim.Events, e => e.Type == GameEvent.SandbagsBuilt && e.A == me.Id && e.B == 0);
            // Ahora es un obstáculo bajo: estorba el paso y bloquea su celda, sin rehacer todo el mapa.
            Assert.True(sim.World.Collides(113.5, 78.5));
            Assert.False(sim.World.IsFree(sim.World.CellAt(113.5, 78.5)));
            int[] r = sim.World.LastRecomputed;
            int area = (r[2] - r[0] + 1) * (r[3] - r[1] + 1);
            Assert.True(area * 10 < sim.World.Columns * sim.World.Rows, "rehace demasiadas celdas: " + area);
            // Una sola vez: ya no hay obra posible ahí.
            Assert.Equal(-1, sim.RebuildSite(me));
            Hold(sim, me, 1, Sandbags.BuildTicks + 2);
            Assert.Equal(1, sim.Metrics.SandbagsBuilt);
        }

        [Fact]
        public void OnlyEngineersBuildAndNeverWithSomeoneInTheWay()
        {
            Simulation sim = Village(5).Start();
            Soldier rifle = null;
            foreach (Soldier s in sim.Soldiers) if (rifle == null && s.Side == 0 && s.Kind == 0) rifle = s;
            Assert.True(sim.AssignController(rifle.Id, 1));
            rifle.X = 115.5;
            rifle.Y = 78.5;
            Assert.Equal(-1, sim.RebuildSite(rifle));
            Hold(sim, rifle, 1, Sandbags.BuildTicks + 2);
            Assert.False(sim.World.Sandbags[0].Built);

            Simulation other = Village(5).Start();
            Soldier me = Engineer(other, 1);
            Soldier inside = null;
            foreach (Soldier s in other.Soldiers) if (inside == null && s.Side == 0 && s != me) inside = s;
            Assert.True(other.AssignController(inside.Id, 2));
            inside.X = 113.5;
            inside.Y = 78.5;
            Assert.True(other.SandbagsOccupied(other.World.Sandbags[0]));
            Assert.Equal(-1, other.RebuildSite(me));
            for (int t = 0; t < Sandbags.BuildTicks + 2; t++)
            {
                Assert.True(other.Submit(2, inside.Id, new Intent()));
                Hold(other, me, 1, 1);
            }
            Assert.False(other.World.Sandbags[0].Built);
            // Lejos tampoco.
            me.X = 120.0;
            Assert.Equal(-1, other.RebuildSite(me));
        }

        [Fact]
        public void BuildingSurvivesSavingMidwayAndTheBuiltWallIsSaved()
        {
            Scenario village = Village(5);
            Simulation sim = village.Start();
            Soldier me = Engineer(sim, 1);
            Hold(sim, me, 1, Sandbags.BuildTicks / 2);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(village, sim));
            Assert.Equal("", loaded.Error);
            Soldier copy = loaded.Sim.Soldiers[me.Id];
            Assert.Equal(me.RebuildProgress, copy.RebuildProgress);
            Assert.Equal(Simulation.SandbagTarget, copy.RebuildTarget);
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            Hold(sim, me, 1, Sandbags.BuildTicks);
            Hold(loaded.Sim, copy, 1, Sandbags.BuildTicks);
            Assert.True(loaded.Sim.World.Sandbags[0].Built);
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
            LoadResult again = SaveGame.Load(SaveGame.Save(village, loaded.Sim));
            Assert.Equal("", again.Error);
            Assert.True(again.Sim.World.Sandbags[0].Built);
            Assert.Equal(0, again.Sim.World.Sandbags[0].BuiltBy);
            Assert.False(again.Sim.World.IsFree(again.Sim.World.CellAt(113.5, 78.5)));
        }

        [Fact]
        public void ScenarioWritesAndRejectsSandbags()
        {
            Scenario village = Village(5);
            ScenarioResult back = Scenario.Read(Scenario.Write(village));
            Assert.Equal("", back.Error);
            Assert.Equal(village.Sandbags.Count, back.Scenario.Sandbags.Count);
            Assert.NotEqual("", Scenario.Read(Text() + "\nsandbags 113 76 20 1\n").Error);
            Assert.NotEqual("", Scenario.Read(Text() + "\nsandbags -5 76 1 5\n").Error);
        }

        [Fact]
        public void BotEngineersBuildInTheVillage()
        {
            Simulation sim = Village(61).Start();
            for (int t = 0; t < 240 * Simulation.TicksPerSecond && !sim.Finished && sim.Metrics.SandbagsBuilt == 0; t++) sim.Step();
            Assert.True(sim.Metrics.SandbagsBuilt > 0, "ningún ingeniero ha levantado sacos en 4 min");
            GameEvent built = sim.Events.Find(e => e.Type == GameEvent.SandbagsBuilt);
            Assert.NotNull(built);
            Assert.Equal(Arsenal.Engineer, sim.Soldiers[built.A].Kind);
        }
    }
}
