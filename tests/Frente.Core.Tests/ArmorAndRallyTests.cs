using System;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public class ArmorAndRallyTests
    {
        private static Scenario scenario;

        private static Simulation Start(string extra, int force = 1)
        {
            ScenarioResult read = Scenario.Read("version 1\nname Blindado\nsize 200 100\nside 0 A\nside 1 B\nsector C 120 50 6\n" + extra
                + "fieldkits\nmode conquest\nminutes 10\nforce 0 " + force + " 20\nforce 1 " + force + " 20\n");
            Assert.True(read.Scenario != null, read.Error);
            scenario = read.Scenario;
            scenario.Config.Seed = 7;
            return scenario.Start();
        }

        private static Simulation Duel(out Soldier me, out Soldier enemy)
        {
            Simulation sim = Start("armored 40 50 90 0\n");
            me = sim.Soldiers.First(s => s.Side == 0);
            enemy = sim.Soldiers.First(s => s.Side == 1);
            me.ControllerId = 1;
            enemy.ControllerId = 2;
            me.X = 40; me.Y = 53;
            enemy.X = 190; enemy.Y = 95;
            return sim;
        }

        [Fact]
        public void ThreeSeatsAndTheTurretFiresItsOwnBelt()
        {
            Soldier me, enemy;
            Simulation sim = Duel(out me, out enemy);
            Vehicle v = sim.World.Vehicles[0];
            Assert.Equal(3, v.FreeSeats());
            me.Intent.Use = true;
            sim.Step();
            Assert.Equal(Simulation.ArmorDriver, me.Seat);
            me.Intent.SwitchSeat = true;
            sim.Step();
            Assert.True(sim.Gunning(me));
            enemy.X = 80; enemy.Y = 50;
            int rounds = me.Rounds;
            for (int i = 0; i < 80 && enemy.Alive; i++)
            {
                me.Intent.LookX = 1; me.Intent.LookY = 0; me.Intent.Fire = true;
                sim.Step();
            }
            Assert.False(enemy.Alive);
            Assert.Equal(rounds, me.Rounds);
            Assert.True(v.Belt < Simulation.ArmorBelt);
        }

        [Fact]
        public void BulletsBounceAndAGrenadeHurts()
        {
            Soldier me, enemy;
            Simulation sim = Duel(out me, out enemy);
            Vehicle v = sim.World.Vehicles[0];
            me.Intent.Use = true;
            sim.Step();
            enemy.X = 80; enemy.Y = 50;
            for (int i = 0; i < 200; i++)
            {
                enemy.Intent.LookX = -1; enemy.Intent.LookY = 0; enemy.Intent.Fire = i % 40 == 0; enemy.Intent.Aim = true;
                sim.Step();
            }
            Assert.Equal(100.0, me.Health);
            Assert.InRange(v.Health, 95.0, 99.9);
            for (int k = 0; k < 4 && !v.Wrecked; k++)
            {
                sim.Grenades.Add(new Grenade { X = 40, Y = 48.5, ThrowTick = sim.Tick - 1000, Owner = enemy.Id, Side = 1 });
                sim.Step();
            }
            Assert.True(v.Wrecked);
            Assert.True(me.Riding < 0);
            for (int i = 0; i <= Simulation.ArmorReturn + 5; i++) { me.X = 5; me.Y = 5; sim.Step(); }
            Assert.False(v.Wrecked);
            Assert.Equal(Vehicle.FullHealth, v.Health);
        }

        [Fact]
        public void BotsCrewItAndMoveUp()
        {
            Simulation sim = Start("armored 20 50 90 0\n", 8);
            Vehicle v = sim.World.Vehicles[0];
            bool manned = false;
            for (int i = 0; i < 90 * 20 && !v.Wrecked; i++)
            {
                sim.Step();
                manned |= v.Seats[0] >= 0 && v.Seats[1] >= 0;
            }
            Assert.True(manned);
            Assert.True(v.Wrecked || v.X > 40, "x=" + v.X);
        }

        [Fact]
        public void ASavedArmoredBattleGoesOnTheSame()
        {
            Simulation sim = Start("armored 20 50 90 0\narmored 180 50 270 1\n", 8);
            for (int i = 0; i < 700; i++) sim.Step();
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            for (int i = 0; i < 600; i++) { sim.Step(); loaded.Sim.Step(); }
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
        }

        [Fact]
        public void ReinforcementsEnterByTheRallyUntilItIsTrampled()
        {
            Simulation sim = Start("", 8);
            foreach (Soldier s in sim.Soldiers) s.ControllerId = 9;
            foreach (Soldier s in sim.Soldiers) if (s.Side == 1) { s.X = 195; s.Y = 5 + s.Id; }
            Soldier me = sim.Soldiers.First(s => s.Side == 0), fallen = sim.Soldiers.Last(s => s.Side == 0), enemy = sim.Soldiers.First(s => s.Side == 1);
            Assert.NotEqual("", sim.RallyProblem(me));
            me.Kind = Arsenal.Engineer;
            me.X = 70; me.Y = 50;
            me.Intent.Rally = true;
            sim.Step();
            Assert.True(sim.Rallies[0].Up);
            fallen.PendingDamage = 500; fallen.PendingFrom = enemy.Id;
            for (int i = 0; i < 700 && !fallen.Alive || i < 5; i++) sim.Step();
            Assert.True(fallen.Alive);
            Assert.InRange(fallen.X, 60, 80);
            enemy.X = 70.5; enemy.Y = 50.5;
            for (int i = 0; i <= Simulation.RallyTrample; i++) sim.Step();
            Assert.False(sim.Rallies[0].Up);
        }
    }
}
