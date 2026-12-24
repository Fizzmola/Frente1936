using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>La pista de aterrizaje del mapa grande de Arén: llana, despejada y con lo aparcado puesto de verdad.</summary>
    public class PistaTests
    {
        private static Scenario Grande()
        {
            string dir = Path.Combine(AppContext.BaseDirectory, "Scenarios");
            ScenarioResult r = Scenario.Read(File.ReadAllText(Path.Combine(dir, "aren_grande.scenario")), n => File.ReadAllText(Path.Combine(dir, n)));
            Assert.Equal("", r.Error);
            return r.Scenario;
        }

        [Fact]
        public void TheAirstripIsFlatClearAndItsPlanesAndTankAreSolid()
        {
            World w = Grande().Start().World;
            double a = 70 * Math.PI / 180, ux = Math.Cos(a), uy = Math.Sin(a);
            for (int i = 0; i <= 340; i += 4)
                for (int j = -13; j <= 13; j += 2)
                {
                    double x = 4420 + ux * i - uy * j, y = 1100 + uy * i + ux * j;
                    Assert.False(w.Collides(x, y), "estorba algo en " + i + ", " + j);
                    Assert.InRange(w.Ground(x + ux * 4, y + uy * 4) - w.Ground(x, y), -0.25, 0.15);
                    Assert.InRange(w.Ground(x - uy, y + ux) - w.Ground(x, y), -0.12, 0.12);
                }
            Assert.Equal(2, w.Muebles.Count(m => m.Kind == "avion"));
            Mueble tank = w.Muebles.Single(m => m.Kind == "tanque");
            Assert.True(w.Collides(tank.X, tank.Y));
            foreach (Mueble plane in w.Muebles.Where(m => m.Kind == "avion"))
            {
                double t = plane.Turn * Math.PI / 180;
                Assert.True(w.Collides(plane.X, plane.Y));
                // Bajo la cola, a un lado del fuselaje, se pasa: ahí no hay ala.
                Assert.False(w.Collides(plane.X + Math.Cos(t) * 2.5 + Math.Sin(t) * 1.8, plane.Y + Math.Sin(t) * 2.5 - Math.Cos(t) * 1.8));
            }
            // En el hangar se entra por delante y no por el fondo.
            Mueble shed = w.Muebles.Single(m => m.Kind == "hangar");
            double s = shed.Turn * Math.PI / 180;
            Assert.False(w.Collides(shed.X - Math.Sin(s) * 5.2 + Math.Cos(s) * 5.3, shed.Y + Math.Cos(s) * 5.2 + Math.Sin(s) * 5.3));
            Assert.True(w.Collides(shed.X + Math.Sin(s) * 5.35, shed.Y - Math.Cos(s) * 5.35));
        }
    }
}
