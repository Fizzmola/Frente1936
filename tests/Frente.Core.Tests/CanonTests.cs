using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>El cañón del castillo, que es de quien tenga su bandera, y el Asalto por sectores de Arén grande.</summary>
    public class CanonTests
    {
        private const string Field = "version 1\nname Prueba\nsize 400 120\nbase 20 380\nsector Alto 60 60 8\nsector Lejos 300 60 8\ncanon 60 60 90 Alto\nsquadsize 4\nmode conquest\nminutes 10\nforce 0 4 0\nforce 1 4 0\n";

        private static Simulation Start(string text = Field)
        {
            ScenarioResult r = Scenario.Read(text);
            Assert.Equal("", r.Error);
            return r.Scenario.Start();
        }

        private static Vehicle Gun(Simulation sim) { return sim.World.Vehicles.Single(v => v.Model.Fixed); }

        private static void Give(Simulation sim, int side)
        {
            sim.World.Sectors[0].Owner = side;
            sim.World.Sectors[0].Control = side == 0 ? -1.0 : 1.0;
        }

        /// <summary>Un jugador del bando 0 al cañón, con los demás quietos y lejos.</summary>
        private static Soldier Crew(Simulation sim)
        {
            Give(sim, 0);
            sim.Step();
            Soldier me = sim.Soldiers.First(s => s.Side == 0);
            sim.AssignController(me.Id, 1);
            Assert.Equal("", sim.TakeVehicle(1, me.Id, Gun(sim).Id));
            return me;
        }

        [Fact]
        public void TheGunBelongsToWhoeverHoldsItsFlag()
        {
            Simulation sim = Start();
            Vehicle gun = Gun(sim);
            Assert.Equal(-1, gun.Side);
            Assert.All(new[] { 0, 1 }, side => Assert.NotEqual("", sim.VehicleFor(side, gun.Id)));
            Soldier me = Crew(sim);
            Assert.Equal(0, gun.Side);
            Assert.Equal(gun.Id, me.Riding);
            Give(sim, 1);
            sim.Events.Clear();
            sim.Step();
            Assert.Equal(1, gun.Side);
            Assert.Equal(-1, me.Riding);
            Assert.True(me.Alive);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.GunTaken && e.A == gun.Id && e.B == 1);
            Assert.Null(sim.MountableBy(me));
        }

        [Fact]
        public void ItTurnsSlowlyStaysPutAndHitsWhereItAims()
        {
            Simulation sim = Start();
            Soldier me = Crew(sim);
            Vehicle gun = Gun(sim);
            double x = gun.X, y = gun.Y, before = gun.Turret, tx = 200.0, ty = 80.0, d = Math.Sqrt((tx - x) * (tx - x) + (ty - y) * (ty - y));
            Action aim = () =>
            {
                me.Intent.Drive = 1.0;
                me.Intent.Turn = 1.0;
                me.Intent.LookX = (tx - x) / d;
                me.Intent.LookY = (ty - y) / d;
                me.Intent.HasAimSlope = true;
                me.Intent.AimSlope = Simulation.Ballistic(d, -Simulation.GunMouth, gun.Model.ShellSpeed, 9.81);
            };
            aim();
            sim.Step();
            Assert.InRange(Math.Abs(gun.Turret - before), 0.0, gun.Model.TurretRate / Simulation.TicksPerSecond + 1e-9);
            for (int i = 0; i < 200; i++) { aim(); sim.Step(); }
            Assert.Equal(x, gun.X);
            Assert.Equal(y, gun.Y);
            sim.Events.Clear();
            for (int i = 0; i < 60; i++) { aim(); me.Intent.Fire = i == 0; sim.Step(); }
            Assert.Single(sim.Events, e => e.Type == GameEvent.CannonFired);
            GameEvent burst = sim.Events.Last(e => e.Type == GameEvent.Explosion);
            Assert.InRange(Math.Sqrt((burst.X - tx) * (burst.X - tx) + (burst.Y - ty) * (burst.Y - ty)), 0.0, 6.0);
        }

        [Fact]
        public void ALoaderMakesItFireSooner()
        {
            Simulation sim = Start();
            Crew(sim);
            Vehicle gun = Gun(sim);
            Assert.Equal(Simulation.GunAloneTicks, Simulation.ReloadOf(gun));
            gun.Seats[1] = 3;
            Assert.Equal(Simulation.GunCrewTicks, Simulation.ReloadOf(gun));
            gun.Seats[1] = -1;
        }

        [Fact]
        public void TheScenarioOrderIsCheckedWrittenAndSaved()
        {
            Assert.Contains("canon", Scenario.Read(Field.Replace("canon 60 60 90 Alto", "canon 60 60 Alto")).Error);
            Assert.Contains("no existe", Scenario.Read(Field.Replace("90 Alto", "90 Nadie")).Error);
            Assert.Contains("canon x y", Scenario.Read(Field.Replace("canon 60 60 90 Alto", "vehicle canon 60 60 90 0")).Error);
            Scenario again = Scenario.Read(Scenario.Write(Scenario.Read(Field).Scenario)).Scenario;
            Assert.Equal((60.0, 60.0, 90.0, "Alto", false), again.Guns.Single());
            Simulation sim = Start();
            Crew(sim);
            Vehicle gun = Gun(sim);
            gun.AimX = 33.0;
            gun.AimTick = 7;
            StateCodec save = new StateCodec();
            sim.Sync(save);
            Simulation other = Start();
            StateCodec load = new StateCodec(save.Text(), StateCodec.Version);
            other.Sync(load);
            Assert.Equal("", load.Error);
            Assert.Equal(0, Gun(other).Side);
            Assert.Equal(33.0, Gun(other).AimX);
            Assert.Equal(gun.Seats[0], Gun(other).Seats[0]);
        }

        private static Scenario Assault()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Scenarios");
            ScenarioResult r = Scenario.Read(File.ReadAllText(Path.Combine(dir, "aren_grande_ofensiva.scenario")), n => File.ReadAllText(Path.Combine(dir, n)));
            Assert.Equal("", r.Error);
            return r.Scenario;
        }

        [Fact]
        public void TheAssaultGoesSectorBySectorAndTheRepublicDefends()
        {
            Scenario s = Assault();
            Assert.True(s.Config.Offensive);
            Assert.Equal(1, s.Config.Attacker);
            Assert.Equal(new[] { "Báscula", "Entrada", "Colegio", "Iglesia", "Mayor", "Castillo", "Sobrecastell" }, s.Phases.Select(p => s.Sectors[p.Sectors.Single()].Name));
            Assert.Equal(PistaTests.Grande().MapName, s.MapName);
            Simulation sim = s.Start();
            sim.Step();
            Assert.All(sim.World.Sectors, q => Assert.Equal(0, q.Owner));
            Assert.Equal("Báscula", sim.World.Sectors.Single(q => q.Active).Name);
            // El cañón del castillo, de la defensa desde el principio.
            Vehicle gun = Gun(sim);
            Assert.Equal(0, gun.Side);
            Assert.Equal("Castillo", sim.World.Sectors[gun.Flag].Name);
            // Está en el borde y mira al pueblo: el tiro llega a buena parte de sus calles y plazas.
            Assert.InRange(Math.Sin(gun.Heading), 0.95, 1.0);
            int street = 0, reached = 0;
            for (double x = 3230; x <= 3500; x += 15)
                for (double y = 1500; y <= 1800; y += 15)
                {
                    if (sim.World.SolidAt(x, y, 0.5) || sim.World.Covered(x, y)) continue;
                    street++;
                    if (sim.ShellArrives(gun, x, y)) reached++;
                }
            Assert.True(reached > street * 0.45, reached + " de " + street);
            // Al caer cada sector se pasa al siguiente y los dos bandos salen junto a él, sin aparecer encima.
            for (int f = 0; f < s.Phases.Count; f++)
            {
                Assert.Equal(f, sim.Offensive.Current);
                Sector goal = sim.World.Sectors[s.Phases[f].Sectors[0]];
                Assert.True(goal.Active);
                for (int side = 0; side < 2; side++)
                {
                    double dx = s.Phases[f].SpawnX[side] - goal.X, dy = s.Phases[f].SpawnY[side] - goal.Y;
                    Assert.InRange(Math.Sqrt(dx * dx + dy * dy), 80.0, 330.0);
                }
                for (int t = 0; t < 30 * Simulation.TicksPerSecond && sim.Offensive.Current == f && !sim.Finished; t++)
                {
                    goal.Owner = 1;
                    goal.Control = 1.0;
                    sim.Step();
                }
                if (goal.Name == "Castillo") Assert.Equal(1, gun.Side);
            }
            Assert.True(sim.Finished);
            Assert.Equal(1, sim.Winner);
            Assert.Equal("objetivos tomados", sim.EndReason);
        }

        /// <summary>La IA lo sirve sola y dispara a lo que ven los suyos.</summary>
        [Fact]
        public void TheAiServesTheCastleGun()
        {
            Simulation sim = Assault().Start();
            int shots = 0;
            while (sim.Tick < 8 * 60 * Simulation.TicksPerSecond && !sim.Finished && shots < 3)
            {
                sim.Events.Clear();
                sim.Step();
                shots += sim.Events.Count(e => e.Type == GameEvent.CannonFired && sim.World.Vehicles[e.B].Model.Fixed);
            }
            Assert.Equal(3, shots);
        }
    }
}
