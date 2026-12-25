using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Las dos pistas del mapa grande de Arén: llanas, despejadas, junto a la salida de su bando y con sus vehículos.</summary>
    public class PistaTests
    {
        internal static Scenario Grande()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Scenarios");
            ScenarioResult r = Scenario.Read(File.ReadAllText(Path.Combine(dir, "aren_grande.scenario")), n => File.ReadAllText(Path.Combine(dir, n)));
            Assert.Equal("", r.Error);
            return r.Scenario;
        }

        [Fact]
        public void EachSideHasAFlatClearAirstripByItsSpawn()
        {
            Scenario scenario = Grande();
            Simulation sim = scenario.Start();
            World w = sim.World;
            double[][] strips = { new double[] { 2741, 1502, 30, 270 }, new double[] { 4451, 2310, 300, 300 } };
            for (int side = 0; side < 2; side++)
            {
                double a = strips[side][2] * Math.PI / 180, ux = Math.Cos(a), uy = Math.Sin(a);
                for (int i = 0; i <= strips[side][3]; i += 4)
                    for (int j = -12; j <= 12; j += 2)
                    {
                        double x = strips[side][0] + ux * i - uy * j, y = strips[side][1] + uy * i + ux * j;
                        Assert.False(w.Collides(x, y), "estorba algo en la pista " + side + ", " + i + ", " + j);
                        Assert.InRange(w.Ground(x + ux * 4, y + uy * 4) - w.Ground(x, y), -0.45, 0.45);
                    }
                Vehicle[] own = w.Vehicles.Where(v => v.Side == side && v.Model.Armed).ToArray();
                Assert.Equal(2, own.Count(v => v.Model == VehicleModel.Plane));
                Assert.Equal(1, own.Count(v => v.Model == VehicleModel.Tank));
                double[] home = w.SafeZones.First(z => (int)z[3] == side);
                Soldier s = sim.Soldiers.First(q => q.Side == side);
                Assert.True(Math.Sqrt((s.X - home[0]) * (s.X - home[0]) + (s.Y - home[1]) * (s.Y - home[1])) < 45, "la salida queda dentro de su zona");
                foreach (Vehicle v in own)
                {
                    Assert.NotNull(w.SafeZoneAt(v.X, v.Y, side));
                    Assert.True(Math.Sqrt((v.X - home[0]) * (v.X - home[0]) + (v.Y - home[1]) * (v.Y - home[1])) < 260);
                }
                foreach (Sector q in w.Sectors) Assert.Null(w.SafeZoneAt(q.X, q.Y, side));
            }
            Assert.Equal(4, w.SafeZones.Length);
        }

        /// <summary>Despega de su pista con las mismas órdenes que da un jugador y vuela por encima del mapa.</summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void AVehicleFromTheMenuTakesOffFromItsOwnStrip(int side)
        {
            Simulation sim = Grande().Start();
            Vehicle v = sim.World.Vehicles.First(q => q.Side == side && q.Model.Flies);
            Soldier me = sim.Soldiers.First(q => q.Side == side);
            Assert.True(sim.AssignController(me.Id, 1));
            Assert.Equal("", sim.TakeVehicle(1, me.Id, v.Id));
            Assert.Equal(0, me.Seat);
            // En la cabecera de la pista, mirando a lo largo.
            double[] strip = side == 0 ? new double[] { 2741, 1502, 30 } : new double[] { 4451, 2310, 300 };
            double a = strip[2] * Math.PI / 180;
            v.X = strip[0] + Math.Cos(a) * 8;
            v.Y = strip[1] + Math.Sin(a) * 8;
            v.Heading = a;
            int air = -1;
            for (int t = 0; t < 700 && air < 0; t++)
            {
                me.Intent.Drive = 1;
                me.Intent.LookX = Math.Cos(a);
                me.Intent.LookY = Math.Sin(a);
                me.Intent.HasAimSlope = true;
                me.Intent.AimSlope = 0.25;
                sim.Step();
                Assert.False(v.Wrecked);
                if (v.Lift > 15) air = t;
            }
            Assert.True(air > 0, "no despega: " + v.Speed + " m/s, " + v.Lift + " m");
        }
    }
}
