using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Coches, motos y bicicletas: medidas, manejo, por dónde circulan y que la IA de los dos bandos los usa.</summary>
    public sealed class FleetTests
    {
        private const string Field = "version 1\nname Prueba\nclase jugable\nmap Prueba\nabout prueba\nsize 400 200\nside 0 A\nside 1 B\nbase 14 386 20 180\n"
            + "sector Uno 120 100 12\nsector Dos 280 100 12\nmode conquest\nminutes 10\nforce 0 8 0\nforce 1 8 0\n";

        private static Scenario Read(string text)
        {
            ScenarioResult r = Scenario.Read(text, n => File.ReadAllText("Scenarios/" + n));
            Assert.Equal("", r.Error);
            return r.Scenario;
        }

        internal static Scenario Aren(string map)
        {
            return Read(File.ReadAllText("Scenarios/" + map + ".scenario"));
        }

        [Fact]
        public void EveryClassReadsWritesAndKeepsItsSeats()
        {
            string fleet = "vehicle camion 40 40 90 0\nvehicle coche 40 60 90 0\nvehicle moto 40 80 90 0\nvehicle bici 40 100 90 1\n";
            Scenario s = Read(Field + fleet);
            Vehicle[] v = Read(Scenario.Write(s)).Start().World.Vehicles;
            Assert.Equal(new[] { 8, 4, 2, 1 }, v.Select(q => q.Seats.Length));
            Assert.Equal(VehicleModel.All, v.Select(q => q.Model));
            Assert.Equal(new[] { 0, 0, 0, 1 }, v.Select(q => q.Side));
            Assert.All(v, q => Assert.Equal(0.0, q.Heading, 9));
            Assert.Contains("se esperaba: vehicle", Scenario.Read(Field + "vehicle patinete 40 40 90 0\n").Error);
            Assert.Contains("encima de otro", Scenario.Read(Field + "vehicle moto 40 40 90 0\nvehicle bici 40.2 40 90 0\n").Error);
        }

        [Fact]
        public void PlayerRidesEachOneAtItsOwnSpeedAndGetsOff()
        {
            double[] top = new double[4];
            for (int k = 0; k < 4; k++)
            {
                Simulation sim = Read(Field + "vehicle " + VehicleModel.All[k].Key + " 60 150 90 0\n").Start();
                Soldier me = sim.Soldiers[0];
                Assert.True(sim.AssignController(me.Id, 1));
                Vehicle v = sim.World.Vehicles[0];
                me.X = 60;
                me.Y = 150 + v.Model.Width / 2 + 0.6;
                me.Intent.Use = true;
                sim.Step();
                Assert.Equal(v.Id, me.Riding);
                me.Intent.Use = false;
                for (int t = 0; t < 240; t++)
                {
                    me.Intent.Drive = 1;
                    sim.Step();
                    top[k] = Math.Max(top[k], v.Speed);
                }
                Assert.InRange(top[k], v.Model.MaxSpeed * 0.95, v.Model.MaxSpeed * 1.16);
                me.Intent.Drive = -1;
                for (int t = 0; t < 200 && v.Speed > 0.2; t++) sim.Step();
                me.Intent.Drive = 0;
                me.Intent.Use = true;
                sim.Step();
                Assert.True(me.Riding < 0, v.Model.Key + ": no pudo bajar");
            }
            Assert.True(top[3] < top[0] && top[0] < top[1] && top[1] < top[2] + 1.5, string.Join(" ", top));
        }

        [Fact]
        public void ParkedBicycleDoesNotBlockThePathButACarDoes()
        {
            World bike = Read(Field + "vehicle bici 60 100 90 0\n").Start().World, car = Read(Field + "vehicle coche 60 100 90 0\n").Start().World;
            Assert.True(bike.Vehicles[0].Overlaps(60, 100, World.BodyRadius) && bike.Vehicles[0].Model.Small);
            Assert.True(car.Vehicles[0].Overlaps(60, 100, World.BodyRadius) && !car.Vehicles[0].Model.Small);
        }

        [Fact]
        public void SquadBoardsTheCarItsLeaderDrives()
        {
            Simulation sim = Read(Field + "vehicle coche 60 150 90 0\n").Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Id == sim.SquadOf(s).LeaderId);
            Assert.True(sim.AssignController(me.Id, 1));
            Vehicle v = sim.World.Vehicles[0];
            int n = 0;
            foreach (Soldier s in sim.SquadOf(me).Members)
            {
                s.X = 56 + n++;
                s.Y = 154;
            }
            me.X = 60;
            me.Y = 151.5;
            me.Intent.Use = true;
            sim.Step();
            me.Intent.Use = false;
            for (int t = 0; t < 400 && v.FreeSeats() > 0; t++) sim.Step();
            Assert.Equal(0, v.Driver);
            Assert.Equal(0, v.FreeSeats());
        }

        [Theory]
        [InlineData("aren_real")]
        [InlineData("aren_real_ofensiva")]
        [InlineData("aren_1936")]
        [InlineData("aren_1936_ofensiva")]
        [InlineData("aren_grande")]
        [InlineData("aren_grande_v2")]
        [InlineData("aren_pequeno_v2")]
        [InlineData("aren_pequeno_v2_ofensiva")]
        public void BothSidesHaveEveryClassWithARoadToEverySector(string map)
        {
            Simulation sim = Aren(map).Start();
            World w = sim.World;
            for (int side = 0; side < 2; side++)
                foreach (VehicleModel m in VehicleModel.All) Assert.Contains(w.Vehicles, v => v.Side == side && v.Model == m);
            foreach (Vehicle v in w.Vehicles.Where(q => !q.Model.Fixed))
                foreach (Sector s in w.Sectors)
                {
                    RoadField roads = sim.RoadsFor(v.Model);
                    RoadRoute cost = roads.To(s.X, s.Y);
                    int cell = roads.Near(w.CellAt(v.X, v.Y), cost);
                    Assert.True(cell >= 0, v.Model.Key + " " + v.Id + " no llega a " + s.Name);
                    int hops = 0;
                    while (cost[cell] > 0 && hops++ < 6000)
                    {
                        int next = roads.Next(cost, cell);
                        Assert.True(cost[next] < cost[cell], v.Model.Key + " se queda sin camino a " + s.Name);
                        cell = next;
                    }
                    // Por los callejones de arriba solo caben motos y bicicletas: los demás se quedan a las puertas del casco.
                    Assert.InRange(Away(roads.X(cell), roads.Y(cell), s), 0.0, v.Model.Small ? 60.0 : 200.0);
                }
        }

        private static double Away(double x, double y, Sector s)
        {
            return Math.Sqrt((x - s.X) * (x - s.X) + (y - s.Y) * (y - s.Y));
        }

        [Fact]
        public void ATripSurvivesSavingAndLoading()
        {
            Scenario s = Aren("aren_real");
            s.Config.Seed = 5;
            Simulation sim = s.Start();
            while (sim.Tick < 4000 && !sim.World.Vehicles.Any(v => v.Trip == Simulation.TripDriving && v.Speed > 3.0)) sim.Step();
            LoadResult read = SaveGame.Load(SaveGame.Save(s, sim));
            Assert.Equal("", read.Error);
            Assert.Contains(read.Sim.World.Vehicles, v => v.Trip == Simulation.TripDriving);
            for (int t = 0; t < 600; t++)
            {
                sim.Step();
                read.Sim.Step();
            }
            for (int i = 0; i < sim.World.Vehicles.Length; i++)
            {
                Assert.Equal(sim.World.Vehicles[i].X, read.Sim.World.Vehicles[i].X, 9);
                Assert.Equal(sim.World.Vehicles[i].Trip, read.Sim.World.Vehicles[i].Trip);
            }
        }
    }

    /// <summary>Partidas de verdad, aparte para que corran a la vez que las demás.</summary>
    public sealed class FleetBattleTests
    {
        [Theory]
        [InlineData("aren_real", 1)]
        [InlineData("aren_1936", 2)]
        [InlineData("aren_grande", 3)]
        [InlineData("aren_grande_v2", 3)]
        [InlineData("aren_pequeno_v2", 1)]
        [InlineData("aren_real_ofensiva", 2)]
        public void BotsOfBothSidesDriveThemAndDoNotGetStuck(string map, int seed)
        {
            Scenario s = FleetTests.Aren(map);
            s.Config.Seed = seed;
            Simulation sim = s.Start();
            bool[,] used = new bool[2, 4];
            int driving = 0, still = 0;
            for (int t = 0; t < 500 * Simulation.TicksPerSecond && !sim.Finished; t++)
            {
                sim.Step();
                foreach (Vehicle v in sim.World.Vehicles)
                {
                    for (int i = 0; i < v.Seats.Length; i++)
                        if (v.Seats[i] >= 0) Assert.True(sim.Soldiers[v.Seats[i]].Riding == v.Id && sim.Soldiers[v.Seats[i]].Alive);
                    if (v.Trip != Simulation.TripDriving || v.Model.Armed) continue;
                    used[v.Side, Array.IndexOf(VehicleModel.All, v.Model)] = true;
                    driving++;
                    if (Math.Abs(v.Speed) < 0.5) still++;
                }
            }
            for (int side = 0; side < 2; side++)
            {
                int kinds = Enumerable.Range(0, 4).Count(k => used[side, k]);
                Assert.True(kinds >= 3, "el bando " + side + " solo usó " + kinds + " clases");
            }
            Assert.True(still < driving * 0.2, "parados " + still + " de " + driving);
        }
    }
}
