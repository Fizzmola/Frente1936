using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Ametralladora con trípode, mortero y lanzallamas: las armas pesadas del especialista.</summary>
    public class SupportWeaponsTests
    {
        private const int Me = 7;

        private static (Scenario scenario, Simulation sim, Soldier me, Soldier foe) Range(int kind, string weapon)
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/training.scenario"));
            Assert.Equal("", read.Error);
            Simulation sim = read.Scenario.Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == kind);
            Assert.True(sim.AssignController(me.Id, Me));
            int variant = Enumerable.Range(0, sim.Arsenal.LongCount(0, kind)).First(v => sim.Arsenal.Long(0, kind, v).Name == weapon);
            Assert.Equal("", sim.ChooseWeapon(Me, me.Id, variant));
            me.X = 60.0;
            me.Y = 30.0;
            // Los demás, lejos: solo queda delante el blanco que ponga cada prueba.
            Soldier foe = sim.Soldiers.First(s => s.Side == 1);
            foreach (Soldier s in sim.Soldiers) if (s != me && s != foe) { s.X = 4.0; s.Y = 4.0; }
            foe.X = 70.0;
            foe.Y = 30.0;
            foe.Health = 100.0;
            return (read.Scenario, sim, me, foe);
        }

        private static void Do(Simulation sim, Soldier me, int ticks, Intent intent)
        {
            for (int i = 0; i < ticks; i++)
            {
                sim.Submit(Me, me.Id, intent);
                intent.Deploy = false;
                sim.Step();
            }
        }

        private static Intent East() { return new Intent { LookX = 1.0 }; }

        private static void Mount(Simulation sim, Soldier me)
        {
            Do(sim, me, Simulation.DeployTicks + 2, new Intent { LookX = 1.0, Deploy = true });
            Assert.True(sim.GunReady(me));
        }

        private static int Shots(Simulation sim, Soldier me) { return sim.Events.Count(e => e.Type == GameEvent.Shot && e.A == me.Id); }

        [Fact]
        public void TheTripodGunOnlyFiresOnceMounted()
        {
            var (_, sim, me, _) = Range(Arsenal.Heavy, "Ametralladora con trípode");
            Do(sim, me, 40, new Intent { LookX = 1.0, Fire = true });
            Assert.Equal(0, Shots(sim, me));
            Do(sim, me, Simulation.DeployTicks - 5, new Intent { LookX = 1.0, Deploy = true, Fire = true });
            Assert.Equal(0, Shots(sim, me));
            Do(sim, me, 47, new Intent { LookX = 1.0, Fire = true });
            // A 550 disparos por minuto, dos segundos son unos dieciocho.
            Assert.InRange(Shots(sim, me), 15, 21);
        }

        [Fact]
        public void TheMountedGunTurnsSlowlyInsideItsArcAndDoesNotWalk()
        {
            var (_, sim, me, _) = Range(Arsenal.Heavy, "Ametralladora con trípode");
            Mount(sim, me);
            Do(sim, me, 1, new Intent { LookX = 0.0, LookY = 1.0, MoveX = 1.0, Run = true, Jump = true });
            Assert.InRange(Math.Atan2(me.LookY, me.LookX) * 180.0 / Math.PI, 0.1, Simulation.GunTurnDegreesPerTick + 0.01);
            Do(sim, me, 60, new Intent { LookX = 0.0, LookY = 1.0, MoveX = 1.0, Run = true });
            Assert.Equal(Simulation.GunArcDegrees, Math.Atan2(me.LookY, me.LookX) * 180.0 / Math.PI, 3);
            Assert.Equal(60.0, me.X);
            Assert.True(me.Crouched);
            Assert.False(sim.CanSwitch(me));
            // Desmontada vuelve a andar, despacio y sin correr.
            Do(sim, me, Simulation.PackTicks + 2, new Intent { LookX = 1.0, Deploy = true });
            Assert.False(Simulation.Planted(me));
            double x = me.X;
            Do(sim, me, 20, new Intent { LookX = 1.0, MoveX = 1.0, Run = true });
            Assert.InRange(me.X - x, 1.5, Simulation.HeavyWalk + 0.01);
        }

        [Fact]
        public void TheMortarHitsWhereTheMapSaysWithinItsSpread()
        {
            var (_, sim, me, foe) = Range(Arsenal.Heavy, "Mortero");
            foe.X = 120.0;
            foe.Y = 30.0;
            Intent fire = new Intent { LookX = 1.0, Fire = true, HasTarget = true, TargetX = 120.0, TargetY = 30.0 };
            Do(sim, me, 5, fire);
            Assert.Empty(sim.Grenades);
            Mount(sim, me);
            Do(sim, me, 1, fire);
            Grenade g = Assert.Single(sim.Grenades);
            Assert.True(g.Shell);
            Assert.Equal(Simulation.MortarFlight(60.0), g.LandTick - g.ThrowTick);
            double off = Math.Sqrt((g.X - 120.0) * (g.X - 120.0) + (g.Y - 30.0) * (g.Y - 30.0));
            Assert.InRange(off, 0.0, Simulation.MortarSpread(60.0) + 0.001);
            Do(sim, me, g.LandTick - g.ThrowTick + 2, East());
            Assert.Empty(sim.Grenades);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.Explosion && e.B == 1);
            Assert.False(foe.Alive);
            Assert.Equal(1, me.Kills);
        }

        [Fact]
        public void TheMortarRefusesTargetsTooCloseOrTooFar()
        {
            var (_, sim, me, _) = Range(Arsenal.Heavy, "Mortero");
            Assert.Equal("monta antes el mortero", sim.MortarProblem(me, 120.0, 30.0));
            Mount(sim, me);
            Assert.Equal("", sim.MortarProblem(me, 120.0, 30.0));
            Assert.Equal("demasiado cerca", sim.MortarProblem(me, 70.0, 30.0));
            Do(sim, me, 5, new Intent { LookX = 1.0, Fire = true, HasTarget = true, TargetX = 70.0, TargetY = 30.0 });
            Assert.Empty(sim.Grenades);
        }

        [Fact]
        public void FlamesBurnUpCloseAndDoNotReachFar()
        {
            var (_, sim, me, foe) = Range(Arsenal.Heavy, "Lanzallamas");
            Do(sim, me, 4, new Intent { LookX = 1.0, Fire = true });
            Assert.True(foe.BurnUntil > sim.Tick);
            double left = foe.Health;
            Assert.True(foe.Alive && left < 100.0);
            // Suelta el gatillo: la ropa sigue ardiendo.
            Do(sim, me, 20, East());
            Assert.True(foe.Health < left);
            Do(sim, me, 40, new Intent { LookX = 1.0, Fire = true });
            Assert.False(foe.Alive);
            Assert.NotEmpty(sim.Fires);
            Assert.Equal(0, Shots(sim, me));

            var (_, far, shooter, target) = Range(Arsenal.Heavy, "Lanzallamas");
            target.X = shooter.X + Simulation.FlameReach + 4.0;
            Do(far, shooter, 100, new Intent { LookX = 1.0, Fire = true });
            Assert.Equal(100.0, target.Health);
        }

        [Fact]
        public void GroundFireBurnsAnyoneAndGoesOut()
        {
            var (_, sim, me, foe) = Range(Arsenal.Heavy, "Lanzallamas");
            foe.X = 100.0;
            Do(sim, me, 10, new Intent { LookX = 1.0, Fire = true });
            FirePatch fire = sim.Fires[0];
            me.X = fire.X;
            me.Y = fire.Y;
            double before = me.Health;
            Do(sim, me, 12, East());
            Assert.True(me.Health < before);
            me.X = 60.0;
            Do(sim, me, FirePatch.BurnTicks + 10, East());
            Assert.Empty(sim.Fires);
        }

        [Fact]
        public void OnlyTheSpecialistKeepsAHeavyWeaponInTheHandsOfABot()
        {
            var (_, sim, me, _) = Range(Arsenal.Heavy, "Mortero");
            Mount(sim, me);
            Assert.True(sim.AssignController(me.Id, Soldier.AiController));
            Assert.True(me.Primary.Mortar);
            Assert.True(sim.GunReady(me));
            foreach (Soldier s in sim.Soldiers) Assert.Equal(s.Kind == Arsenal.Heavy, s.Primary.Special);
        }

        [Fact]
        public void EverythingSurvivesSavingInTheMiddle()
        {
            var (scenario, sim, me, _) = Range(Arsenal.Heavy, "Mortero");
            Mount(sim, me);
            Do(sim, me, 1, new Intent { LookX = 1.0, Fire = true, HasTarget = true, TargetX = 120.0, TargetY = 30.0 });
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Soldier again = loaded.Sim.Soldiers[me.Id];
            Assert.True(loaded.Sim.GunReady(again));
            Assert.True(again.Primary.Mortar);
            Assert.True(Assert.Single(loaded.Sim.Grenades).Shell);
            for (int i = 0; i < 300; i++) { sim.Step(); loaded.Sim.Step(); }
            Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());

            var (camp, fire, burner, _) = Range(Arsenal.Heavy, "Lanzallamas");
            Do(fire, burner, 12, new Intent { LookX = 1.0, Fire = true });
            Assert.NotEmpty(fire.Fires);
            Simulation copy = SaveGame.Load(SaveGame.Save(camp, fire)).Sim;
            Assert.Equal(fire.Fires.Count, copy.Fires.Count);
            for (int i = 0; i < 200; i++) { fire.Step(); copy.Step(); }
            Assert.Equal(fire.Checksum(), copy.Checksum());
        }

        /// <summary>Petición del usuario: que no vayan siempre juntos ni huyan tanto. Antes, 55 % y 7,2 % en este pueblo.</summary>
        [Fact]
        public void BotsSpreadOutAndSeldomPanic()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            read.Scenario.Config.Seed = 101;
            Simulation sim = read.Scenario.Start();
            int samples = 0, together = 0, scared = 0;
            while (!sim.Finished && sim.Tick < 6000)
            {
                sim.Step();
                if (sim.Tick < 600 || sim.Tick % 20 != 0) continue;
                foreach (Soldier s in sim.Soldiers)
                {
                    if (!s.Alive) continue;
                    samples++;
                    if (s.Mind.Shaken) scared++;
                    if (sim.Soldiers.Any(f => f != s && f.Alive && f.Side == s.Side && (f.X - s.X) * (f.X - s.X) + (f.Y - s.Y) * (f.Y - s.Y) < 9.0)) together++;
                }
            }
            Assert.True(together * 100 < samples * 45, "a menos de 3 m de otro: " + together + " de " + samples);
            Assert.True(scared * 100 < samples * 5, "asustados: " + scared + " de " + samples);
        }
    }
}
