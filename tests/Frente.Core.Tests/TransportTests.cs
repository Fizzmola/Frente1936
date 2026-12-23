using System;
using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-026: una escuadra bot va en camión hasta el borde del pueblo y sigue a pie.</summary>
    public sealed class TransportTests
    {
        private static Scenario Village(long seed, Func<string, string> edit = null)
        {
            string text = File.ReadAllText("Scenarios/village_32.scenario");
            if (edit != null) text = edit(text);
            ScenarioResult r = Scenario.Read(text);
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario;
        }

        /// <summary>Cada asiento ocupado lo ocupa quien dice ir en él, y nadie va montado en un asiento vacío.</summary>
        private static void SeatsAgree(Simulation sim)
        {
            foreach (Vehicle v in sim.World.Vehicles)
            {
                for (int seat = 0; seat < Vehicle.SeatCount; seat++)
                {
                    int id = v.Seats[seat];
                    if (id < 0) continue;
                    Soldier s = sim.Soldiers[id];
                    Assert.True(s.Alive && s.Riding == v.Id && s.Seat == seat, "tic " + sim.Tick + ": asiento " + seat + " de " + v.Id + " no cuadra con " + id);
                }
            }
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Riding < 0) continue;
                Assert.Equal(s.Id, sim.World.Vehicles[s.Riding].Seats[s.Seat]);
            }
        }

        /// <summary>Avanza hasta que una escuadra empieza a subir; devuelve su índice o -1.</summary>
        private static int UntilBoarding(Simulation sim, int limit)
        {
            while (sim.Tick < limit)
            {
                sim.Step();
                foreach (Squad q in sim.Squads)
                {
                    if (q.TruckPhase == Simulation.Boarding) return q.Index;
                }
            }
            return -1;
        }

        [Fact]
        public void SquadRidesToTheVillageEdgeGetsOffAndKeepsItsOrder()
        {
            Simulation sim = Village(3).Start();
            int index = UntilBoarding(sim, 1200);
            Assert.True(index >= 0, "nadie subió al camión");
            Squad q = sim.Squads[index];
            Vehicle truck = sim.World.Vehicles[q.TruckId];
            int sector = q.SectorIndex;
            Assert.Equal(q.Side, truck.Side);
            bool drove = false;
            bool unloaded = false;
            int events = sim.Events.Count;
            GameEvent ended = null;
            while (ended == null && sim.Tick < 6000)
            {
                sim.Step();
                SeatsAgree(sim);
                drove |= q.TruckPhase == Simulation.Driving;
                unloaded |= q.TruckPhase == Simulation.Unloading;
                if (q.TruckPhase == Simulation.Driving)
                {
                    Assert.Equal(q.DriverId, truck.Driver);
                    // Mientras viajan, la orden de la escuadra no cambia por el viaje.
                    Assert.Equal(sector, q.SectorIndex);
                }
                for (; events < sim.Events.Count; events++)
                {
                    GameEvent e = sim.Events[events];
                    if (e.Type == GameEvent.TransportEnded && e.A == index) ended = e;
                }
            }
            Assert.NotNull(ended);
            Assert.True(drove && unloaded, "no pasó por conducir y bajar");
            Assert.Equal(0, ended.B);
            Assert.True(sim.Metrics.TransportsCompleted >= 1);
            // La escuadra baja con el camión parado. Solo queda el conductor para volver a la base.
            Assert.True(Math.Abs(truck.Speed) < 0.5, "el camión sigue en marcha: " + truck.Speed);
            Assert.True(Math.Sqrt((truck.X - q.DropX) * (truck.X - q.DropX) + (truck.Y - q.DropY) * (truck.Y - q.DropY)) < 6.0);
            Assert.Equal(q.DriverId, truck.Driver);
            Assert.Equal(Vehicle.SeatCount - 1, truck.FreeSeats());
            foreach (Soldier s in q.Members)
            {
                if (s.Id == q.DriverId) continue;
                Assert.True(s.Riding < 0);
                if (!s.Alive) continue;
                Assert.False(sim.Collides(s.X, s.Y), s.Id + " bajó dentro de algo");
            }
            Assert.Equal(Simulation.Returning, q.TruckPhase);
            // A pie: conservan la orden, vuelven a decidir ellos y se alejan del camión.
            Assert.Equal(sector, q.SectorIndex);
            double[] x0 = new double[q.Members.Length];
            double[] y0 = new double[q.Members.Length];
            for (int i = 0; i < q.Members.Length; i++)
            {
                x0[i] = q.Members[i].X;
                y0[i] = q.Members[i].Y;
            }
            for (int t = 0; t < 300; t++) sim.Step();
            int alive = 0;
            int walked = 0;
            for (int i = 0; i < q.Members.Length; i++)
            {
                Soldier s = q.Members[i];
                if (!s.Alive || s.Id == q.DriverId) continue;
                alive++;
                Assert.False(sim.InTransport(s));
                Assert.True(s.Riding < 0, s.Id + " volvió a subir");
                Assert.DoesNotContain("camión", s.Mind.Reason);
                if (Math.Sqrt((s.X - x0[i]) * (s.X - x0[i]) + (s.Y - y0[i]) * (s.Y - y0[i])) > 3.0) walked++;
            }
            Assert.True(alive > 0 && walked * 2 >= alive, "se quedaron junto al camión: " + walked + " de " + alive);
        }

        [Fact]
        public void EmptyTruckReturnsAndResumesFromASave()
        {
            Scenario scenario = Village(3);
            Simulation sim = scenario.Start();
            int index = UntilBoarding(sim, 1200);
            Assert.True(index >= 0);
            Squad q = sim.Squads[index];
            Vehicle truck = sim.World.Vehicles[q.TruckId];
            while (q.TruckPhase != Simulation.Returning && sim.Tick < 6000) sim.Step();
            Assert.Equal(Simulation.Returning, q.TruckPhase);
            for (int t = 0; t < 30; t++) sim.Step();
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Assert.Equal(Simulation.Returning, loaded.Sim.Squads[index].TruckPhase);
            while (q.TruckPhase != Simulation.NoTransport && sim.Tick < 8500)
            {
                sim.Step();
                loaded.Sim.Step();
                Assert.Equal(sim.Checksum(), loaded.Sim.Checksum());
                int occupied = Vehicle.SeatCount - truck.FreeSeats();
                Assert.InRange(occupied, 0, 1);
                Assert.True(truck.Side == 0 ? truck.X < sim.World.Width / 2.0 : truck.X > sim.World.Width / 2.0);
            }
            Assert.Equal(Simulation.NoTransport, q.TruckPhase);
            Assert.True(truck.Parked && truck.FreeSeats() == Vehicle.SeatCount);
            Assert.InRange(Math.Abs(truck.X - truck.HomeX) + Math.Abs(truck.Y - truck.HomeY), 0.0, 8.0);
        }

        private static double ToGoal(Simulation sim, Squad q)
        {
            double x = q.RallyReached ? sim.World.Sectors[q.SectorIndex].X : q.RallyX;
            double y = q.RallyReached ? sim.World.Sectors[q.SectorIndex].Y : q.RallyY;
            return Math.Sqrt((q.CenterX - x) * (q.CenterX - x) + (q.CenterY - y) * (q.CenterY - y));
        }

        [Fact]
        public void BlockedRoadEndsTheTripAndTheSquadGetsOffWhereItCan()
        {
            Simulation sim = Village(3, text => text + "\nwall 14 67 3 26\n").Start();
            Obstacle west = Array.Find(sim.World.Obstacles, o => o.X0 == 14 && o.Y0 == 67);
            Obstacle east = Array.Find(sim.World.Obstacles, o => o.X1 == sim.World.Width - 14 && o.Y1 == sim.World.Height - 67);
            Assert.NotNull(west);
            Assert.NotNull(east);
            sim.World.SetOpen(west, true);
            sim.World.SetOpen(east, true);
            int index = UntilBoarding(sim, 1200);
            Assert.True(index >= 0);
            Squad q = sim.Squads[index];
            Vehicle truck = sim.World.Vehicles[q.TruckId];
            while (q.TruckPhase == Simulation.Boarding) sim.Step();
            Assert.Equal(Simulation.Driving, q.TruckPhase);
            // Cerrar la salida una vez que ya se ha calculado la ruta.
            sim.World.SetOpen(q.Side == 0 ? west : east, false);
            int events = sim.Events.Count;
            GameEvent ended = null;
            while (ended == null && sim.Tick < 6000)
            {
                sim.Step();
                SeatsAgree(sim);
                for (; events < sim.Events.Count; events++)
                {
                    GameEvent e = sim.Events[events];
                    // El número de escuadra se repite en cada bando: el viaje que acaba tiene que ser el de esta.
                    if (e.Type == GameEvent.TransportEnded && e.A == index && q.TruckPhase == Simulation.NoTransport) ended = e;
                }
            }
            Assert.NotNull(ended);
            Assert.Equal(1, ended.B);
            Assert.Equal(1, sim.Metrics.TransportsAborted);
            Assert.True(sim.Metrics.TruckReversals > 0, "ni lo intentó marcha atrás");
            Assert.True(Math.Abs(truck.Speed) < 0.5);
            foreach (Soldier s in q.Members)
            {
                Assert.True(s.Riding < 0, s.Id + " sigue montado");
                if (s.Alive) Assert.False(sim.Collides(s.X, s.Y), s.Id + " bajó dentro de algo");
            }
            for (int seat = 0; seat < Vehicle.SeatCount; seat++) Assert.Equal(-1, truck.Seats[seat]);
            // Y siguen a pie hacia su orden.
            double before = ToGoal(sim, q);
            for (int t = 0; t < 300; t++) sim.Step();
            Assert.True(ToGoal(sim, q) < before || q.RallyReached, "no siguieron a pie");
        }

        [Fact]
        public void SavingMidTransportResumesIdentically()
        {
            Scenario scenario = Village(3);
            Simulation sim = scenario.Start();
            int index = UntilBoarding(sim, 1200);
            Assert.True(index >= 0);
            while (sim.Squads[index].TruckPhase == Simulation.Boarding) sim.Step();
            for (int t = 0; t < 60; t++) sim.Step();
            Assert.Equal(Simulation.Driving, sim.Squads[index].TruckPhase);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Simulation copy = loaded.Sim;
            Assert.Equal(sim.Checksum(), copy.Checksum());
            Assert.Equal(Simulation.Driving, copy.Squads[index].TruckPhase);
            for (int t = 0; t < 600; t++)
            {
                sim.Step();
                copy.Step();
            }
            Assert.Equal(sim.Checksum(), copy.Checksum());
            Assert.Equal(sim.Metrics.TransportsCompleted, copy.Metrics.TransportsCompleted);
        }

        [Fact]
        public void ParkedTruckBlocksItsCellsAndFreesThemWhenItLeaves()
        {
            Simulation sim = Village(3).Start();
            Vehicle truck = sim.World.Vehicles[0];
            int under = sim.World.CellAt(truck.X, truck.Y);
            Assert.True(truck.Parked);
            Assert.False(sim.World.IsFree(under));
            Assert.False(sim.World.WalkableLine(truck.X - 4.0, truck.Y, truck.X + 4.0, truck.Y));
            int index = UntilBoarding(sim, 1200);
            Assert.True(index >= 0);
            while (sim.Squads[index].TruckPhase == Simulation.Boarding && truck.Driver < 0) sim.Step();
            sim.Step();
            Assert.False(truck.Parked);
            Assert.True(sim.World.IsFree(under));
        }

        [Fact]
        public void WithoutDropoffsTheTrucksStayPut()
        {
            Simulation sim = Village(3, t => System.Text.RegularExpressions.Regex.Replace(t, "(?m)^dropoff .*$", "")).Start();
            Assert.Empty(sim.World.Dropoffs);
            for (int t = 0; t < 2400; t++) sim.Step();
            Assert.Equal(0, sim.Metrics.TransportsPlanned);
            Assert.Equal(0, sim.Metrics.Mounts);
        }

        [Fact]
        public void TransportsHappenAcrossSeedsAndFreeEverySeat()
        {
            int completed = 0;
            for (long seed = 1; seed <= 3; seed++)
            {
                Simulation sim = Village(seed).Start();
                for (int t = 0; t < 3600; t++)
                {
                    sim.Step();
                    if (t % 20 == 0) SeatsAgree(sim);
                }
                completed += sim.Metrics.TransportsCompleted;
            }
            Assert.True(completed >= 2, "pocos transportes completos: " + completed);
        }

        [Fact]
        public void ScenarioRejectsADropoffWithoutRoomForATruck()
        {
            string text = File.ReadAllText("Scenarios/village_32.scenario").Replace("dropoff 63 47 0", "dropoff 66 42 0");
            ScenarioResult r = Scenario.Read(text);
            Assert.Contains("desembarco", r.Error);
        }
    }
}
