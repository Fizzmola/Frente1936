using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public class CloseCombatTests
    {
        private const string Head = "version 1\nname Prueba\nsize 120 80\nside 0 A\nside 1 B\nsector Uno 100 40 6\nbase 8 72\nminutes 20\nforce 0 6 60\nforce 1 6 60\n";

        private static Simulation Make(string extra)
        {
            ScenarioResult s = Scenario.Read(Head + extra);
            Assert.Equal("", s.Error);
            Simulation sim = s.Scenario.Start();
            // Solo cuentan los que coloca cada prueba.
            foreach (Soldier x in sim.Soldiers) x.Alive = false;
            foreach (Soldier x in sim.Soldiers) x.RespawnTick = int.MaxValue;
            return sim;
        }

        private static Soldier Put(Simulation sim, int id, double x, double y, double lookX, double lookY)
        {
            Soldier s = sim.Soldiers[id];
            s.Alive = true;
            s.Health = 100;
            s.X = x;
            s.Y = y;
            s.LookX = lookX;
            s.LookY = lookY;
            sim.AssignController(id, 7 + id);
            return s;
        }

        private static void Keep(Simulation sim, Soldier s, Intent i, int ticks)
        {
            i.LookX = s.LookX;
            i.LookY = s.LookY;
            for (int k = 0; k < ticks; k++)
            {
                sim.Submit(7 + s.Id, s.Id, i);
                sim.Step();
            }
        }

        private static int Foe(Simulation sim)
        {
            foreach (Soldier s in sim.Soldiers) if (s.Side == 1) return s.Id;
            throw new InvalidOperationException();
        }

        [Fact]
        public void LeaningSeesAroundTheCornerAndExposesTheHead()
        {
            Simulation sim = Make("wall 40 40.3 1 10\n");
            Soldier me = Put(sim, 0, 38.5, 40.6, 1, 0);
            Soldier foe = Put(sim, Foe(sim), 60, 40.0, -1, 0);
            double x, y;
            Assert.False(Simulation.Exposes(sim.World, me.EyeX, me.EyeY, foe, out x, out y));
            Keep(sim, me, new Intent { Lean = -1 }, 10);
            Assert.Equal(-1.0, me.Lean, 6);
            Assert.True(me.EyeY < me.Y);
            Assert.True(Simulation.Exposes(sim.World, me.EyeX, me.EyeY, foe, out x, out y));
            Assert.True(Simulation.Exposes(sim.World, foe.X, foe.Y, me, out x, out y));
            Keep(sim, me, new Intent(), 10);
            Assert.Equal(0.0, me.Lean, 6);
        }

        [Fact]
        public void TheHeadNeverEntersAWall()
        {
            Simulation sim = Make("wall 30 40.9 10 2\n");
            Soldier me = Put(sim, 0, 35, 40.3, 1, 0);
            Keep(sim, me, new Intent { Lean = 1 }, 10);
            Assert.InRange(me.EyeY, 40.3, 40.75);
        }

        [Fact]
        public void HoldingTheBreathSteadiesAndRunsOut()
        {
            Simulation sim = Make("");
            Soldier me = Put(sim, 0, 40, 40, 1, 0);
            Intent i = new Intent { Aim = true, HoldBreath = true };
            Keep(sim, me, i, 20);
            Assert.True(me.HoldingBreath);
            Keep(sim, me, i, 100);
            Assert.True(me.OutOfBreath);
            Assert.False(me.HoldingBreath);
            Keep(sim, me, new Intent(), 80);
            Assert.False(me.OutOfBreath);
        }

        [Fact]
        public void AStrikeHurtsOnlyInFrontAndNeedsAPause()
        {
            Simulation sim = Make("");
            Soldier me = Put(sim, 0, 40, 40, 1, 0);
            Soldier foe = Put(sim, Foe(sim), 41.2, 40, -1, 0);
            Keep(sim, me, new Intent { Melee = true }, 1);
            Keep(sim, me, new Intent(), 2);
            Assert.Equal(100 - Simulation.MeleeDamage, foe.Health, 3);
            Keep(sim, me, new Intent { Melee = true }, 1);
            Assert.Equal(1, sim.Metrics.Strikes);
            Keep(sim, me, new Intent(), Simulation.MeleeTicks);
            me.LookX = -1;
            Assert.Null(sim.StrikeTarget(me));
        }

        [Fact]
        public void AStrikeFromBehindKills()
        {
            Simulation sim = Make("");
            Soldier me = Put(sim, 0, 40, 40, 1, 0);
            Soldier foe = Put(sim, Foe(sim), 41.2, 40, 1, 0);
            Keep(sim, me, new Intent { Melee = true }, 3);
            Assert.False(foe.Alive);
        }

        [Fact]
        public void RifleRoundsCrossWoodButNotWalls()
        {
            Simulation wood = Make("barricade 50 36 0.6 8\n");
            Assert.False(wood.World.LineOfSight(40, 40, 60, 40));
            Assert.True(wood.World.OnlyWoodBetween(40, 40, 60, 40));
            Assert.False(wood.World.LineOfSight(40, 40, 60, 40));
            Simulation stone = Make("barricade 50 36 0.6 8\nwall 54 36 0.6 8\n");
            Assert.False(stone.World.OnlyWoodBetween(40, 40, 60, 40));
            Assert.False(Weapon.Pistol().Pierces);
        }

        [Fact]
        public void WireSlowsAndTheEngineerCutsIt()
        {
            Simulation sim = Make("wire 45 36 1.4 8\n");
            Assert.False(sim.World.Collides(45.7, 40));
            Assert.True(sim.World.LineOfSight(40, 40, 60, 40));
            Assert.False(sim.World.WalkableLine(40, 40, 60, 40));
            Soldier me = Put(sim, 0, 45.7, 40, 1, 0);
            double from = me.X;
            Keep(sim, me, new Intent { MoveX = 1, Run = true }, 10);
            Assert.InRange(me.X - from, 0.1, 0.5);
            me.X = 44.4;
            me.Kind = Arsenal.Engineer;
            Assert.Equal(0, sim.WireSite(me));
            Keep(sim, me, new Intent { Rebuild = true }, Wire.CutTicks + 5);
            Assert.True(sim.World.Wires[0].Cut);
            Assert.True(sim.World.WalkableLine(40, 40, 60, 40));
        }

        [Fact]
        public void BotsGoAroundWireWhenItPays()
        {
            Simulation sim = Make("wire 45 30 1.4 12\n");
            Pathfinder p = new Pathfinder(sim.World);
            foreach (int cell in p.Find(sim.World.CellAt(35, 40), sim.World.CellAt(60, 40), 1)) Assert.False(sim.World.IsWired(cell));
        }

        [Fact]
        public void WireIsWrittenReadAndMirrored()
        {
            ScenarioResult s = Scenario.Read(Head + "symmetry 180\nwire 20 30 2 8\n");
            Assert.Equal("", s.Error);
            Assert.Equal(2, s.Scenario.CreateWorld().Wires.Length);
            Assert.Contains("wire 20 30 2 8", Scenario.Write(s.Scenario));
            Assert.NotEqual("", Scenario.Read(Head + "wire 20 30 9 9\n").Error);
        }

        [Fact]
        public void ACutWireAndTheNewStateSurviveASave()
        {
            Simulation a = Make("wire 45 36 1.4 8\n");
            Soldier me = a.Soldiers[0];
            a.World.CutWire(a.World.Wires[0], true);
            me.Lean = 0.6;
            me.Breath = 0.3;
            me.Heat = 0.8;
            me.ShockUntil = 90;
            LoadResult loaded = SaveGame.Load(SaveGame.Save(Scenario.Read(Head + "wire 45 36 1.4 8\n").Scenario, a));
            Assert.Equal("", loaded.Error);
            Simulation b = loaded.Sim;
            Assert.True(b.World.Wires[0].Cut);
            Assert.Equal(0.6, b.Soldiers[0].Lean);
            Assert.Equal(0.8, b.Soldiers[0].Heat);
            Assert.Equal(a.Checksum(), b.Checksum());
        }

        [Fact]
        public void AMachineGunOverheatsAndCools()
        {
            Simulation sim = Make("");
            Soldier me = Put(sim, 0, 40, 40, 1, 0);
            me.Heat = 1.0;
            me.Overheated = true;
            int rounds = me.Rounds;
            Keep(sim, me, new Intent { Fire = true }, 30);
            Assert.Equal(rounds, me.Rounds);
            Keep(sim, me, new Intent(), 200);
            Assert.False(me.Overheated);
        }

        [Fact]
        public void TheGeneralAssaultStartsWithAWhistle()
        {
            Simulation sim = Scenario.Read(File.ReadAllText("Scenarios/front_32.scenario")).Scenario.Start();
            for (int t = 0; t < 8 * 60 * 20 && sim.Metrics.Charges == 0 && sim.Winner < 0; t++) sim.Step();
            Assert.True(sim.Metrics.Charges > 0);
        }
    }
}
