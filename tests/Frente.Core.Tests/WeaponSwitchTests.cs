using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-032: pistola secundaria de Apoyo y Sanitario.</summary>
    public sealed class WeaponSwitchTests
    {
        private static Scenario Village(long seed)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        private static Soldier OfKind(Simulation sim, int side, int kind)
        {
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side == side && s.Kind == kind && s.Riding < 0) return s;
            }
            return null;
        }

        private static void Press(Simulation sim, Soldier me, Intent wanted)
        {
            Assert.True(sim.Submit(1, me.Id, wanted));
            sim.Step();
        }

        [Fact]
        public void OnlySupportAndMedicCarryAPistol()
        {
            MatchConfig c = MatchConfig.Battle32(4);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            foreach (Soldier s in sim.Soldiers)
            {
                bool expected = s.Kind == 1 || s.Kind == Arsenal.Medic;
                Assert.Equal(expected, s.HasSidearm);
                Assert.Equal(0, s.Slot);
                if (expected) Assert.Equal(8, s.OtherRounds);
            }
            Soldier rifle = OfKind(sim, 0, 0);
            Assert.True(sim.AssignController(rifle.Id, 1));
            int rounds = rifle.Rounds;
            Press(sim, rifle, new Intent { SwitchWeapon = true, LookX = 1.0 });
            Assert.Equal(0, rifle.Slot);
            Assert.Equal(rounds, rifle.Rounds);
        }

        [Fact]
        public void SwitchKeepsSeparateRoundsCancelsReloadAndTakesTime()
        {
            MatchConfig c = MatchConfig.Battle32(4);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            Soldier me = OfKind(sim, 0, 1);
            Assert.True(sim.AssignController(me.Id, 1));
            // Vacía casi todo el fusil ametrallador y empieza a recargar.
            me.Rounds = 3;
            Press(sim, me, new Intent { Reload = true, LookX = 1.0 });
            Assert.True(me.ReloadUntil > sim.Tick);

            Press(sim, me, new Intent { SwitchWeapon = true, LookX = 1.0 });
            int switched = sim.Tick - 1;
            Assert.Equal(1, me.Slot);
            Assert.Equal("Pistola", me.Weapon.Name);
            Assert.Equal(8, me.Rounds);
            Assert.Equal(3, me.OtherRounds);
            Assert.Equal(0, me.ReloadUntil);
            Assert.Equal(switched, me.SwitchTick);

            // No dispara hasta acabar de sacarla.
            while (sim.Tick < switched + Simulation.DrawTicks)
            {
                Press(sim, me, new Intent { Fire = true, LookX = 1.0 });
                Assert.Equal(8, me.Rounds);
            }
            Press(sim, me, new Intent { Fire = true, LookX = 1.0 });
            Assert.Equal(7, me.Rounds);

            // Vuelve al arma larga: conserva sus 3 cartuchos, sin la recarga a medias.
            Press(sim, me, new Intent { SwitchWeapon = true, LookX = 1.0 });
            Assert.Equal(0, me.Slot);
            Assert.Equal(3, me.Rounds);
            Assert.Equal(7, me.OtherRounds);
        }

        [Fact]
        public void RepublicanSupportKeepsFiringAtFixedCadenceUntilReleased()
        {
            MatchConfig c = MatchConfig.Battle32(4);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            Soldier me = OfKind(sim, 0, 1);
            Assert.True(sim.AssignController(me.Id, 1));
            int loaded = me.Rounds;
            Intent held = new Intent { Fire = true, LookX = 1.0 };
            for (int tick = 0; tick < 13; tick++)
            {
                Press(sim, me, held);
                Assert.Equal(loaded - 1 - tick / 4, me.Rounds);
            }

            Intent released = new Intent { LookX = 1.0 };
            for (int tick = 0; tick < 8; tick++) Press(sim, me, released);
            Assert.Equal(loaded - 4, me.Rounds);
        }

        [Fact]
        public void EmptyPistolReloadsToEight()
        {
            MatchConfig c = MatchConfig.Battle32(4);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            Soldier me = OfKind(sim, 1, Arsenal.Medic);
            Assert.True(sim.AssignController(me.Id, 1));
            Press(sim, me, new Intent { SwitchWeapon = true, LookX = -1.0 });
            me.Rounds = 0;
            for (int t = 0; t < Simulation.DrawTicks + 4 && me.ReloadUntil == 0; t++) Press(sim, me, new Intent { LookX = -1.0 });
            int left = me.ReloadUntil - sim.Tick;
            Assert.True(left >= Weapon.Pistol().ReloadTicks - 2 && left <= Weapon.Pistol().ReloadTicks, "quedan " + left);
            while (me.ReloadUntil > 0) Press(sim, me, new Intent { LookX = -1.0 });
            Assert.Equal(8, me.Rounds);
        }

        [Fact]
        public void PistolInHandSurvivesSavingAndRespawnResetsIt()
        {
            Scenario scenario = Village(5);
            Simulation sim = scenario.Start();
            Soldier me = OfKind(sim, 0, 1);
            Assert.True(sim.AssignController(me.Id, 1));
            Press(sim, me, new Intent { SwitchWeapon = true, LookX = 1.0 });
            Assert.Equal(1, me.Slot);
            me.Rounds = 5;

            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Soldier copy = loaded.Sim.Soldiers[me.Id];
            Assert.Equal(1, copy.Slot);
            Assert.Equal(5, copy.Rounds);
            Assert.Equal(me.OtherRounds, copy.OtherRounds);
            Assert.Equal(me.SwitchTick, copy.SwitchTick);
            Assert.Equal("Pistola", copy.Weapon.Name);
            for (int t = 0; t < 400; t++)
            {
                sim.Step();
                loaded.Sim.Step();
            }
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());

            // Al caer y volver, vuelve con el arma larga y las dos cargadas.
            me.Health = 0.0;
            me.Alive = false;
            me.RespawnTick = sim.Tick;
            for (int t = 0; t < 2000 && !me.Alive; t++) sim.Step();
            Assert.True(me.Alive);
            Assert.Equal(0, me.Slot);
            Assert.Equal(me.Primary.Rounds, me.Rounds);
            Assert.Equal(8, me.OtherRounds);
        }

        [Fact]
        public void ScenarioCanRemoveOrRedefineThePistol()
        {
            string text = File.ReadAllText("Scenarios/village_32.scenario")
                + "\nsidearm both medic none\nsidearm 1 support 6 1.5 0.4 0.025 30 50 20 Revólver\n";
            ScenarioResult r = Scenario.Read(text);
            Assert.Equal("", r.Error);
            Arsenal a = r.Scenario.Config.Arsenal;
            Assert.Null(a.GetSidearm(0, Arsenal.Medic));
            Assert.Null(a.GetSidearm(1, Arsenal.Medic));
            Assert.Equal("Pistola", a.GetSidearm(0, 1).Name);
            Weapon revolver = a.GetSidearm(1, 1);
            Assert.Equal("Revólver", revolver.Name);
            Assert.Equal(6, revolver.Rounds);
            Assert.True(revolver.Sidearm);
            Assert.False(revolver.Automatic());

            ScenarioResult again = Scenario.Read(Scenario.Write(r.Scenario));
            Assert.Equal("", again.Error);
            Assert.Null(again.Scenario.Config.Arsenal.GetSidearm(0, Arsenal.Medic));
            Assert.Equal("Revólver", again.Scenario.Config.Arsenal.GetSidearm(1, 1).Name);
            Assert.Equal(8, again.Scenario.Config.Arsenal.GetSidearm(0, 1).Rounds);
        }

        [Fact]
        public void BotsDrawThePistolAtCloseRangeInThePueblo()
        {
            int switches = 0;
            int pistolShots = 0;
            for (long seed = 61; seed <= 62; seed++)
            {
                Simulation sim = Village(seed).Start();
                for (int t = 0; t < 4 * 60 * Simulation.TicksPerSecond && !sim.Finished; t++)
                {
                    sim.Step();
                    // Nadie lleva la pistola sin tenerla, ni cambia montado.
                    if (t % 100 == 0)
                    {
                        foreach (Soldier s in sim.Soldiers)
                        {
                            Assert.True(s.Slot == 0 || s.HasSidearm);
                            Assert.True(s.Rounds >= 0 && s.Rounds <= s.MagazineSize());
                        }
                    }
                }
                switches += sim.Metrics.WeaponSwitches;
                pistolShots += sim.Metrics.SidearmShots;
            }
            Assert.True(switches > 0, "cambios " + switches);
            Assert.True(pistolShots > 0, "disparos de pistola " + pistolShots);
        }
    }
}
