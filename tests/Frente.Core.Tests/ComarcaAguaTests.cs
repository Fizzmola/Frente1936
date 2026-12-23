using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>El arroyo de la comarca es un solo cauce de borde a borde y la acequia tiene toma, molino y desagüe.</summary>
    public sealed class ComarcaAguaTests
    {
        private static readonly Scenario Comarca = Load();

        private static Scenario Load()
        {
            ScenarioResult read = Scenario.Read(File.ReadAllText(Path.GetFullPath("Scenarios/comarca_galeria.scenario")));
            Assert.True(read.Scenario != null, read.Error);
            return read.Scenario!;
        }

        private static Obstacle[] Water => Comarca.Pieces.Where(p => p.Water).ToArray();

        private static bool Touches(double ax0, double ay0, double ax1, double ay1, double bx0, double by0, double bx1, double by1)
        {
            return ax0 < bx1 + 0.05 && bx0 < ax1 + 0.05 && ay0 < by1 + 0.05 && by0 < ay1 + 0.05;
        }

        [Fact]
        public void TheStreamIsOneCourseFromEdgeToEdge()
        {
            List<Obstacle> pending = Water.OrderBy(o => o.X0).ToList(), course = new List<Obstacle> { pending[0] };
            pending.RemoveAt(0);
            for (int i = 0; i < course.Count; i++)
                foreach (Obstacle o in pending.ToArray())
                    if (Scenario.WaterJoins(course[i], o)) { course.Add(o); pending.Remove(o); }
            Assert.Empty(pending);
            Assert.Equal(0.0, course.Min(o => o.X0));
            Assert.Equal(Comarca.Width, course.Max(o => o.X1));
        }

        [Fact]
        public void TheChannelRunsUnbrokenFromTheDamToTheMillAndBackToTheStream()
        {
            Dressing[] parts = Comarca.Dresses.Where(d => d.Kind.Contains("#Huerta_Acequia") || d.Kind == "paso_agua" || d.Kind == "partidor").ToArray();
            Dressing dam = Comarca.Dresses.Single(d => d.Kind == "azud");
            Dressing mill = Comarca.Dresses.Single(d => d.Kind.EndsWith("__molino_agua"));
            HashSet<Dressing> seen = new HashSet<Dressing>();
            Queue<Dressing> queue = new Queue<Dressing>();
            queue.Enqueue(parts.OrderByDescending(d => d.X1).First());
            while (queue.Count > 0)
            {
                Dressing d = queue.Dequeue();
                if (!seen.Add(d)) continue;
                foreach (Dressing o in parts) if (!seen.Contains(o) && Touches(d.X0, d.Y0, d.X1, d.Y1, o.X0, o.Y0, o.X1, o.Y1)) queue.Enqueue(o);
            }
            Assert.Equal(parts.Length, seen.Count);
            // Solo hay dos sitios donde toca el arroyo de través: la toma, justo por encima del azud, y el desagüe.
            Dressing intake = parts.OrderBy(d => d.Y0).First(d => d.X0 > 400.0);
            Assert.InRange(intake.X0, dam.X0, dam.X1 + 4.0);
            Assert.Contains(Water, w => Touches(intake.X0, intake.Y0, intake.X1, intake.Y1, w.X0, w.Y0, w.X1, w.Y1 - 0.5));
            Dressing outlet = parts.OrderBy(d => d.Y0).First(d => d.X1 < 40.0);
            Assert.Contains(Water, w => Touches(outlet.X0, outlet.Y0, outlet.X1, outlet.Y1, w.X0, w.Y0, w.X1, w.Y1 - 0.5));
            Assert.Contains(parts, d => Touches(d.X0, d.Y0, d.X1, d.Y1, mill.X0, mill.Y0, mill.X1 + 0.6, mill.Y1));
        }

        [Fact]
        public void TheChannelGoesUnderStreetsAndBridgesAndLeavesParcelsAndBuildingsFree()
        {
            World world = Comarca.CreateWorld();
            Dressing[] open = Comarca.Dresses.Where(d => d.Kind.Contains("#Huerta_Acequia")).ToArray();
            foreach (Dressing d in open)
            {
                Assert.DoesNotContain(world.Obstacles, o => !o.Water && o.X0 < d.X1 && d.X0 < o.X1 && o.Y0 < d.Y1 && d.Y0 < o.Y1);
                Assert.DoesNotContain(Comarca.Dresses, f => (f.Kind == "field" || f.Kind == "vines" || f.Kind == "olives" || f.Kind == "orchard" || f.Kind == "trees" || f.Kind == "beds")
                    && f.X0 < d.X1 && d.X0 < f.X1 && f.Y0 < d.Y1 && d.Y0 < f.Y1);
                Assert.InRange(world.Ground((d.X0 + d.X1) / 2.0, (d.Y0 + d.Y1) / 2.0), -0.01, 0.02);
            }
            Assert.Contains(Comarca.Dresses, d => d.Kind == "paso_agua");
        }

        [Fact]
        public void ACourseWithoutAnyBridgeIsStillRejected()
        {
            string text = File.ReadAllText(Path.GetFullPath("Scenarios/comarca_galeria.scenario"));
            string cut = string.Join("\n", text.Split('\n').Where(l => !l.StartsWith("dress bridge") && !l.StartsWith("dress footbridge")));
            Assert.Null(Scenario.Read(cut).Scenario);
        }
    }
}
