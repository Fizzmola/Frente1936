using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-022: camión de transporte en el núcleo.</summary>
    public sealed class VehicleTests
    {
        private static Scenario Village(long seed)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        /// <summary>Campo pequeño: camión del bando 0 en (30, 50) mirando a +x y un muro delante en x 60.</summary>
        private const string Yard = "version 1\nname Patio\nsize 120 60\nsector A 90 12 8\nsector B 30 12 8\nmode conquest\n"
            + "force 0 2 0\nforce 1 2 0\nwall 60 40 4 20\ntruck 30 50 90 0\n";

        private static Simulation Start(string text)
        {
            ScenarioResult r = Scenario.Read(text);
            Assert.Equal("", r.Error);
            return r.Scenario.Start();
        }

        /// <summary>Pone a un soldado en manos de un jugador, junto a ese punto.</summary>
        private static Soldier Take(Simulation sim, int id, int controller, double x, double y)
        {
            Soldier s = sim.Soldiers[id];
            Assert.True(sim.AssignController(id, controller));
            s.X = x;
            s.Y = y;
            return s;
        }

        private static void Hold(Simulation sim, Soldier s, int controller, Intent intent, int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                Assert.True(sim.Submit(controller, s.Id, Copy(intent)), "tic " + sim.Tick);
                sim.Step();
            }
        }

        private static Intent Copy(Intent i)
        {
            return new Intent { Drive = i.Drive, Turn = i.Turn, Use = i.Use, LookX = i.LookX, LookY = i.LookY, Fire = i.Fire };
        }

        private static void Use(Simulation sim, Soldier s, int controller)
        {
            Hold(sim, s, controller, new Intent { Use = true }, 1);
        }

        [Fact]
        public void TrucksAreReadMirroredValidatedAndWritten()
        {
            Scenario village = Village(1);
            World w = village.CreateWorld();
            Assert.Equal(2, w.Vehicles.Length);
            Vehicle a = w.Vehicles[0];
            Vehicle b = w.Vehicles[1];
            Assert.Equal(0, a.Side);
            Assert.Equal(1, b.Side);
            // Rumbo 0 del escenario mira a +y; el reflejo, a -y, en el otro lado del mapa.
            Assert.Equal(Math.PI / 2.0, a.Heading, 9);
            Assert.Equal(-Math.PI / 2.0, b.Heading, 9);
            Assert.Equal(240.0 - a.X, b.X, 9);
            Assert.Equal(160.0 - a.Y, b.Y, 9);
            Assert.Contains("truck 4 80 0 0", Scenario.Write(village));
            Assert.Equal(Scenario.Write(village), Scenario.Write(Scenario.Read(Scenario.Write(village)).Scenario));

            Assert.NotEqual("", Scenario.Read(Yard.Replace("truck 30 50 90 0", "truck 30 50 90 2")).Error);
            Assert.NotEqual("", Scenario.Read(Yard.Replace("truck 30 50 90 0", "truck 61 50 90 0")).Error);
            Assert.NotEqual("", Scenario.Read(Yard.Replace("truck 30 50 90 0", "truck 30 59 90 0")).Error);
            Assert.NotEqual("", Scenario.Read(Yard + "truck 31 50 90 0\n").Error);
        }

        [Fact]
        public void PlayerMountsDrivesIntoAWallWithoutCrossingItAndGetsOff()
        {
            // Con refuerzos: si no, su compañero puede ganar la escaramuza antes de que él llegue al muro.
            Simulation sim = Start(Yard.Replace("force 1 2 0", "force 1 2 40"));
            Vehicle v = sim.World.Vehicles[0];
            Soldier me = Take(sim, 0, 1, 30.0, 47.5);
            Assert.Same(v, sim.MountableBy(me));
            Use(sim, me, 1);
            Assert.Equal(0, me.Riding);
            Assert.Equal(0, me.Seat);
            Assert.Equal(me.Id, v.Driver);
            Assert.Contains(sim.Events, e => e.Type == GameEvent.Mounted && e.A == me.Id);
            double maxSpeed = 0.0;
            for (int t = 0; t < 30 * Simulation.TicksPerSecond; t++)
            {
                Hold(sim, me, 1, new Intent { Drive = 1.0 }, 1);
                maxSpeed = Math.Max(maxSpeed, v.Speed);
                Assert.False(Vehicle.Blocked(sim.World, v.X, v.Y, v.Heading), "atraviesa en " + v.X);
                double sx;
                double sy;
                v.SeatPosition(0, out sx, out sy);
                Assert.Equal(sx, me.X, 9);
                Assert.Equal(sy, me.Y, 9);
            }
            Assert.True(maxSpeed > 8.0, "no acelera: " + maxSpeed);
            // El muro empieza en x 60: el morro se queda antes.
            Assert.True(v.X + Vehicle.Length / 2.0 <= 60.0, "morro en " + (v.X + Vehicle.Length / 2.0));
            Assert.True(v.X > 50.0, "se paró antes de tiempo en " + v.X);
            Assert.Equal(0.0, v.Speed);
            Use(sim, me, 1);
            Assert.Equal(-1, me.Riding);
            Assert.Equal(-1, v.Driver);
            Assert.False(sim.Collides(me.X, me.Y));
            Assert.True(v.DistanceTo(me.X, me.Y) < 2.0);
            Assert.Equal(1, sim.Metrics.Mounts);
            Assert.Equal(1, sim.Metrics.Dismounts);
        }

        [Fact]
        public void OnlyItsSideStoppedAndWithinReachCanMount()
        {
            Simulation sim = Start(Yard);
            Soldier foe = Take(sim, 2, 2, 30.0, 47.5);
            Assert.Null(sim.MountableBy(foe));
            Soldier far = Take(sim, 1, 3, 30.0, 40.0);
            Assert.Null(sim.MountableBy(far));
            Soldier me = Take(sim, 0, 1, 30.0, 47.5);
            Use(sim, me, 1);
            Hold(sim, me, 1, new Intent { Drive = 1.0 }, 40);
            // En marcha nadie sube ni baja.
            far.X = v(sim).X;
            far.Y = 47.5;
            Assert.Null(sim.MountableBy(far));
            Use(sim, me, 1);
            Assert.Equal(0, me.Riding);
        }

        private static Vehicle v(Simulation sim)
        {
            return sim.World.Vehicles[0];
        }

        [Fact]
        public void PassengersRideAlongCannotShootAndGetOffWhenStopped()
        {
            Simulation sim = Start(Yard);
            Vehicle truck = v(sim);
            Soldier driver = Take(sim, 0, 1, 30.0, 47.5);
            Soldier rider = Take(sim, 1, 2, 28.0, 47.5);
            Use(sim, driver, 1);
            Use(sim, rider, 2);
            Assert.Equal(1, rider.Seat);
            int shots = sim.Metrics.Shots;
            for (int t = 0; t < 60; t++)
            {
                Assert.True(sim.Submit(1, driver.Id, new Intent { Drive = 1.0 }));
                Assert.True(sim.Submit(2, rider.Id, new Intent { Fire = true, LookX = 1.0 }));
                sim.Step();
                double sx;
                double sy;
                truck.SeatPosition(1, out sx, out sy);
                Assert.Equal(sx, rider.X, 9);
                Assert.Equal(sy, rider.Y, 9);
            }
            Assert.Equal(shots, sim.Metrics.Shots);
            Assert.True(truck.X > 33.0);
            // En marcha no baja; parado, sí, por su costado.
            Use(sim, rider, 2);
            Assert.Equal(0, rider.Riding);
            for (int t = 0; t < 60 && truck.Speed > 0.0; t++)
            {
                Assert.True(sim.Submit(2, rider.Id, new Intent()));
                Hold(sim, driver, 1, new Intent { Drive = -1.0 }, 1);
            }
            Assert.True(Math.Abs(truck.Speed) < 1.5);
            Use(sim, rider, 2);
            Assert.Equal(-1, rider.Riding);
            Assert.Equal(-1, truck.Seats[1]);
            Assert.False(sim.Collides(rider.X, rider.Y));
        }

        [Fact]
        public void TruckStopsBeforeSomeoneOnFootAndNobodyWalksThroughIt()
        {
            Simulation sim = Start(Yard);
            Vehicle truck = v(sim);
            Soldier me = Take(sim, 0, 1, 30.0, 47.5);
            Soldier walker = Take(sim, 1, 2, 42.0, 50.0);
            Use(sim, me, 1);
            for (int t = 0; t < 100; t++)
            {
                Assert.True(sim.Submit(2, walker.Id, new Intent()), "t " + t + " vivo " + walker.Alive + " mando " + walker.ControllerId + " vida " + walker.Health);
                Hold(sim, me, 1, new Intent { Drive = 1.0 }, 1);
                Assert.False(truck.Overlaps(walker.X, walker.Y, World.BodyRadius), "le atropella en " + truck.X);
            }
            Assert.True(truck.X + Vehicle.Length / 2.0 < 42.0, "morro " + (truck.X + Vehicle.Length / 2.0) + " a pie " + walker.X + "," + walker.Y);
            // Y a pie no se puede atravesar el camión: se queda pegado a su costado.
            for (int t = 0; t < 40; t++)
            {
                Assert.True(sim.Submit(1, me.Id, new Intent()));
                Assert.True(sim.Submit(2, walker.Id, new Intent { MoveX = -1.0 }));
                sim.Step();
                Assert.False(truck.Overlaps(walker.X, walker.Y, World.BodyRadius - 1e-9));
            }
            Assert.True(walker.X > truck.X, "a pie " + walker.X + " camión " + truck.X);
        }

        [Fact]
        public void DrivingThroughTheVillageNeverCrossesWalls()
        {
            Simulation sim = village(3);
            Vehicle truck = sim.World.Vehicles[0];
            Soldier me = Take(sim, 0, 1, 6.5, 80.0);
            Use(sim, me, 1);
            Assert.Equal(0, me.Riding);
            // Un conductor sencillo: gira hacia cada punto de paso por la calle abierta del oeste y frena al final.
            double[][] route = { new double[] { 12, 76 }, new double[] { 40, 72 }, new double[] { 68, 67 } };
            int next = 0;
            for (int t = 0; t < 60 * Simulation.TicksPerSecond && !sim.Finished && next < route.Length; t++)
            {
                double dx = route[next][0] - truck.X;
                double dy = route[next][1] - truck.Y;
                if (dx * dx + dy * dy < 9.0)
                {
                    next++;
                    continue;
                }
                double diff = Math.Atan2(dy, dx) - truck.Heading;
                while (diff > Math.PI) diff -= 2.0 * Math.PI;
                while (diff < -Math.PI) diff += 2.0 * Math.PI;
                Hold(sim, me, 1, new Intent { Drive = 0.6, Turn = Math.Max(-1.0, Math.Min(1.0, diff * 2.0)) }, 1);
                Assert.False(Vehicle.Blocked(sim.World, truck.X, truck.Y, truck.Heading));
                foreach (Soldier s in sim.Soldiers)
                {
                    if (s.Alive && s.Riding < 0) Assert.False(truck.Overlaps(s.X, s.Y, World.BodyRadius - 1e-9), "solapa a " + s.Id);
                }
            }
            Assert.Equal(route.Length, next);
            Assert.True(sim.Metrics.VehicleMeters > 40.0, "apenas se movió: " + sim.Metrics.VehicleMeters);
        }

        private static Simulation village(long seed)
        {
            return Village(seed).Start();
        }

        [Fact]
        public void SavingWhileDrivingResumesIdentically()
        {
            Scenario scenario = Village(7);
            Simulation sim = scenario.Start();
            Soldier me = Take(sim, 0, 1, 6.5, 80.0);
            Use(sim, me, 1);
            Hold(sim, me, 1, new Intent { Drive = 1.0, Turn = -1.0 }, 50);
            Assert.True(sim.World.Vehicles[0].Speed > 1.0);
            string saved = SaveGame.Save(scenario, sim);
            LoadResult loaded = SaveGame.Load(saved);
            Assert.Equal("", loaded.Error);
            Simulation copy = loaded.Sim;
            Assert.Equal(sim.Checksum(), copy.Checksum());
            Assert.Equal(saved, SaveGame.Save(scenario, copy));
            Assert.Equal(0, copy.Soldiers[me.Id].Riding);
            Assert.Equal(me.Id, copy.World.Vehicles[0].Driver);
            Assert.Equal(sim.World.Vehicles[0].Speed, copy.World.Vehicles[0].Speed);
            Hold(sim, me, 1, new Intent { Drive = 0.6, Turn = 0.2 }, 200);
            Hold(copy, copy.Soldiers[me.Id], 1, new Intent { Drive = 0.6, Turn = 0.2 }, 200);
            Assert.Equal(sim.Checksum(), copy.Checksum());
            Assert.Equal(sim.World.Vehicles[0].X, copy.World.Vehicles[0].X);
        }

        [Fact]
        public void BotLeftInTheSeatGetsOffWhenTheTruckStops()
        {
            Simulation sim = village(5);
            Soldier me = Take(sim, 0, 1, 6.5, 80.0);
            Use(sim, me, 1);
            Hold(sim, me, 1, new Intent { Drive = 1.0, Turn = -1.0 }, 30);
            // El jugador pasa a otro soldado: el que conducía queda en manos de la IA, sin conductor que acelere.
            Assert.True(sim.AssignController(5, 1));
            Assert.Equal(Soldier.AiController, me.ControllerId);
            for (int t = 0; t < 200 && me.Riding >= 0; t++) sim.Step();
            Assert.Equal(-1, me.Riding);
            Assert.Equal(-1, sim.World.Vehicles[0].Driver);
            Assert.False(sim.Collides(me.X, me.Y));
        }

        [Fact]
        public void DeathFreesTheSeat()
        {
            Simulation sim = Start(Yard);
            Soldier me = Take(sim, 0, 1, 30.0, 47.5);
            Use(sim, me, 1);
            me.PendingDamage = 500.0;
            me.PendingFrom = 2;
            Hold(sim, me, 1, new Intent(), 1);
            Assert.False(me.Alive);
            Assert.Equal(-1, me.Riding);
            Assert.Equal(-1, v(sim).Driver);
        }
    }
}
