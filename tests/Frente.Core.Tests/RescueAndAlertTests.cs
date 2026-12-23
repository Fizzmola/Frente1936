using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Sanitarios bot, arrastre, detección gradual, sorpresa, aviso y pasos (RX-003, 010, 011, 012 y 020).</summary>
    public sealed class RescueAndAlertTests
    {
        private const string Field = "version 1\nname Campo\nsize 220 120\nsector A 110 60 12\nfieldkits\n"
            + "force 0 6 20\nforce 1 6 20\nmode conquest\n";

        private static Scenario Open()
        {
            ScenarioResult read = Scenario.Read(Field);
            Assert.Equal("", read.Error);
            return read.Scenario;
        }

        /// <summary>Aparta a todos menos a los que se nombran, sin que nadie sepa nada de nadie.</summary>
        private static void Clear(Simulation sim, params Soldier[] keep)
        {
            foreach (Soldier s in sim.Soldiers)
            {
                s.Knowledge.Clear();
                if (keep.Contains(s)) continue;
                s.X = s.Side == 0 ? 4.0 : 216.0;
                s.Y = 4.0 + s.Id * 1.5;
            }
        }

        private static void Down(Simulation sim, Soldier p)
        {
            p.Alive = false;
            p.Health = 0.0;
            p.DownedAt = sim.Tick;
            p.RespawnTick = sim.Tick + 8 * Simulation.TicksPerSecond;
        }

        private static Soldier Place(Simulation sim, int side, bool medic, double x, double y, int skip = 0)
        {
            Soldier s = sim.Soldiers.Where(o => o.Side == side && o.IsMedic == medic && o.Role != Role.Leader).Skip(skip).First();
            s.X = x;
            s.Y = y;
            return s;
        }

        [Fact]
        public void ABotMedicRevivesTheFallenMateWhenItIsQuiet()
        {
            Simulation sim = Open().Start();
            Soldier medic = Place(sim, 0, true, 40, 60);
            Soldier fallen = Place(sim, 0, false, 48, 60);
            Clear(sim, medic, fallen);
            Down(sim, fallen);
            for (int i = 0; i < 8 * Simulation.TicksPerSecond && !fallen.Alive; i++) sim.Step();
            Assert.True(fallen.Alive, medic.Mind.Reason);
            Assert.True(fallen.HasBeenRevived);
            Assert.Equal(Soldier.SyringesPerLife - 1, medic.Syringes);
            Assert.Equal(1, sim.Metrics.BotRevivals);
        }

        [Fact]
        public void TheSwitchKeepsBotMedicsOutOfIt()
        {
            Scenario scenario = Open();
            scenario.Config.BotRevival = false;
            Simulation sim = scenario.Start();
            Soldier medic = Place(sim, 0, true, 40, 60);
            Soldier fallen = Place(sim, 0, false, 41, 60);
            Clear(sim, medic, fallen);
            Down(sim, fallen);
            for (int i = 0; i < 7 * Simulation.TicksPerSecond; i++) sim.Step();
            Assert.False(fallen.Alive);
            Assert.Equal(0, sim.Metrics.BotRevivals);
        }

        [Fact]
        public void ABotMedicDoesNotGoWhileSuppressedNorTooLate()
        {
            Simulation sim = Open().Start();
            Soldier medic = Place(sim, 0, true, 40, 60);
            Soldier fallen = Place(sim, 0, false, 46, 60);
            Clear(sim, medic, fallen);
            Down(sim, fallen);
            medic.Suppression = 0.8;
            sim.Think(medic);
            Assert.DoesNotContain("caído", medic.Mind.Reason);
            medic.Suppression = 0.0;
            fallen.RespawnTick = sim.Tick + Simulation.ReviveDuration;
            sim.Think(medic);
            Assert.DoesNotContain("caído", medic.Mind.Reason);
        }

        [Fact]
        public void DraggingMovesTheFallenSlowlyGivesTimeAndSurvivesASave()
        {
            Scenario scenario = Open();
            Simulation sim = scenario.Start();
            Soldier me = Place(sim, 0, false, 40, 60);
            Soldier fallen = Place(sim, 0, false, 41, 60, 1);
            Clear(sim, me, fallen);
            Assert.True(sim.AssignController(me.Id, 1));
            Down(sim, fallen);
            int limit = fallen.DownedAt + Simulation.DragLimit;
            int rounds = me.Rounds;
            for (int i = 0; i < 5 * Simulation.TicksPerSecond; i++)
            {
                Assert.True(sim.Submit(1, me.Id, new Intent { Drag = true, MoveX = -1.0, Run = true, Fire = true }));
                sim.Step();
            }
            Assert.Equal(fallen.Id, me.Dragging);
            Assert.InRange(me.X, 40.0 - 5.0 * Simulation.DragSpeed - 0.1, 36.0);
            Assert.InRange(fallen.X - me.X, 0.5, 1.8);
            Assert.Equal(rounds, me.Rounds);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Assert.Equal(fallen.Id, loaded.Sim.Soldiers[me.Id].Dragging);
            for (int i = 0; i < 20 * Simulation.TicksPerSecond && !fallen.Alive; i++)
            {
                sim.Submit(1, me.Id, new Intent { Drag = true, MoveX = -1.0 });
                sim.Step();
                Assert.True(fallen.Alive || fallen.RespawnTick <= limit);
            }
            Assert.True(fallen.Alive, "no se puede arrastrar para siempre");
        }

        private static int TicksToSee(Simulation sim, Soldier watcher, Soldier target, bool crouched)
        {
            target.Crouched = crouched;
            watcher.Knowledge.Clear();
            Perception p = new Perception(sim.World, new Rng(5));
            int total = 0;
            for (int trial = 0; trial < 200; trial++)
            {
                watcher.Knowledge.Clear();
                for (int look = 1; look <= 200; look++)
                {
                    total++;
                    p.Observe(watcher, new[] { target }, 1000 + look * 5);
                    if (watcher.Knowledge.Visible[target.Id]) break;
                }
            }
            return total;
        }

        [Fact]
        public void RecognisingTakesLongerWhenCrouchedFarOrGreen()
        {
            Simulation sim = Open().Start();
            Soldier watcher = Place(sim, 0, false, 60, 60);
            Soldier target = Place(sim, 1, false, 100, 60);
            watcher.LookX = 1.0;
            watcher.LookY = 0.0;
            watcher.Experience = 0.5;
            int standing = TicksToSee(sim, watcher, target, false);
            int crouched = TicksToSee(sim, watcher, target, true);
            Assert.True(crouched > standing * 1.4, standing + " de pie, " + crouched + " agachado");
            watcher.Experience = 0.0;
            int green = TicksToSee(sim, watcher, target, false);
            Assert.True(green > standing * 1.1, standing + " veterano, " + green + " novato");
            target.X = 70;
            Assert.True(TicksToSee(sim, watcher, target, false) < standing);
        }

        [Fact]
        public void ACalmSoldierIsSurprisedAndThenWarnsOnlyThoseWhoHearHim()
        {
            Simulation sim = Open().Start();
            Soldier watcher = Place(sim, 0, false, 60, 60);
            Soldier near = Place(sim, 0, false, 40, 60, 1);
            Soldier far = Place(sim, 0, false, 60, 118, 2);
            Soldier enemy = Place(sim, 1, false, 66, 60);
            foreach (Soldier s in new[] { watcher, near, far }) s.Knowledge.Clear();
            watcher.LookX = 1.0;
            watcher.LookY = 0.0;
            near.LookX = far.LookX = -1.0;
            near.LookY = far.LookY = 0.0;
            Soldier[] all = { watcher, near, far, enemy };
            Perception p = new Perception(sim.World, new Rng(3));
            int tick = 100;
            while (!watcher.Knowledge.Visible[enemy.Id] && tick < 400) p.Observe(watcher, all, tick += 5);
            Assert.True(watcher.Knowledge.Visible[enemy.Id]);
            Assert.True(watcher.Knowledge.SeenSince[enemy.Id] >= tick + Perception.SuspectSurprise);
            Assert.Equal(0, near.Knowledge.Alert(tick));
            for (int end = tick + Perception.ShoutDelay; tick < end;) p.Observe(watcher, all, tick += 5);
            Assert.Equal(2, near.Knowledge.Alert(tick));
            Assert.True(near.Knowledge.Tick[enemy.Id] >= 0);
            Assert.False(near.Knowledge.Visible[enemy.Id]);
            Assert.Equal(0, far.Knowledge.Alert(tick));
            Assert.Equal(-1, far.Knowledge.Tick[enemy.Id]);
            Assert.Equal(0, watcher.Knowledge.Alert(tick + Knowledge.AlertTicks));
        }

        [Theory]
        [InlineData(5.0, false, 20.0, true)]
        [InlineData(2.5, false, 20.0, false)]
        [InlineData(2.5, false, 9.0, true)]
        [InlineData(1.4, true, 9.0, false)]
        [InlineData(0.0, false, 2.0, false)]
        public void RunningIsHeardAndCreepingIsNot(double speed, bool crouched, double distance, bool heard)
        {
            Simulation sim = Open().Start();
            Soldier listener = Place(sim, 0, false, 60, 60);
            Soldier walker = Place(sim, 1, false, 60 - distance, 60);
            listener.Knowledge.Clear();
            listener.LookX = 1.0;
            walker.Speed = speed;
            walker.Crouched = crouched;
            new Perception(sim.World, new Rng(1)).Footsteps(new[] { listener, walker }, 200);
            Assert.Equal(heard, listener.Knowledge.Tick[walker.Id] >= 0);
            if (heard) Assert.True(listener.Knowledge.Confidence[walker.Id] <= 0.3);
        }
    }
}
