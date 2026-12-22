// P3-09 · Auditoría de las puertas de la Vega. No forma parte de la suite (la regla quedó en VegaRouteTests).
// Para repetirla: copiar a tests/Frente.Core.Tests/ y ejecutar con --filter ZzAuditoriaCasas.
using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;
using Xunit.Abstractions;

namespace Frente.Core.Tests
{
    public sealed class ZzAuditoriaCasas
    {
        private readonly ITestOutputHelper output;
        public ZzAuditoriaCasas(ITestOutputHelper o) { output = o; }

        [Theory]
        [InlineData("pueblo_de_la_vega.scenario")]
        [InlineData("pueblo_de_la_vega_ofensiva.scenario")]
        public void Audit(string file)
        {
            string path = Path.GetFullPath("Scenarios/" + file);
            ScenarioResult read = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(Path.GetDirectoryName(path), r)));
            World world = read.Scenario.CreateWorld();
            Pathfinder finder = new Pathfinder(world);
            int plaza = world.NearestFree(111, 76, 1);
            int problems = 0;
            foreach (House h in world.Houses)
            {
                if (h.Doors.Length == 0) continue;
                double cx = (h.X0 + h.X1) / 2, cy = (h.Y0 + h.Y1) / 2;
                foreach (Door d in h.Doors)
                {
                    double wx, wy, nx, ny;
                    if (d.Edge == 0) { wx = h.X0; wy = h.Y0 + d.Offset; nx = -1; ny = 0; }
                    else if (d.Edge == 1) { wx = h.X1; wy = h.Y0 + d.Offset; nx = 1; ny = 0; }
                    else if (d.Edge == 2) { wx = h.X0 + d.Offset; wy = h.Y0; nx = 0; ny = -1; }
                    else { wx = h.X0 + d.Offset; wy = h.Y1; nx = 0; ny = 1; }
                    double ox = wx + nx * 1.5, oy = wy + ny * 1.5;
                    double ix = wx - nx * 1.5, iy = wy - ny * 1.5;
                    string label = "casa (" + h.X0 + "," + h.Y0 + ") puerta " + House.EdgeNames[d.Edge] + "@" + d.Offset;
                    bool line = world.WalkableLine(ox, oy, ix, iy);
                    bool outCol = world.Collides(ox, oy);
                    bool inCol = world.Collides(ix, iy);
                    int oc = world.CellAt(ox, oy), ic = world.CellAt(ix, iy);
                    bool cellsFree = world.IsFree(oc) && world.IsFree(ic);
                    int outsideCell = world.NearestFree(ox, oy, 1, true);
                    int insideCell = world.NearestFree(ix, iy, 1);
                    bool inIsInside = h.Inside(world.CellX(insideCell), world.CellY(insideCell));
                    bool toPlaza = finder.Find(outsideCell, plaza, 1).Length > 0;
                    bool toInside = finder.Find(outsideCell, insideCell, 1).Length > 0;
                    double step = Math.Abs(world.Ground(ox, oy) - world.Ground(ix, iy));
                    string msg = label + $" linea={line} outCol={outCol} inCol={inCol} celdas={cellsFree} interior={inIsInside} plaza={toPlaza} entra={toInside} escalon={step:F2}";
                    output.WriteLine(msg);
                    if (!line || outCol || inCol || !inIsInside || !toPlaza || !toInside || step > 0.5) { problems++; output.WriteLine("  PROBLEMA"); }
                }
            }
            output.WriteLine("problemas=" + problems);
            string prof = "";
            for (double x = 64; x <= 78; x += 0.5) prof += $" {x}:{world.Ground(x, 89):F2}";
            output.WriteLine("perfil y=89" + prof);
            prof = "";
            for (double y = 26; y <= 38; y += 0.5) prof += $" {y}:{world.Ground(78, y):F2}";
            output.WriteLine("perfil x=78" + prof);
            foreach (var (n, ox2, oy2, ix2, iy2) in new[] { ("x0@5", 56.5, 89.0, 59.5, 89.0), ("y1@3", 61.0, 95.5, 61.0, 92.5), ("y1@6", 64.0, 95.5, 64.0, 92.5), ("y1@9", 67.0, 95.5, 67.0, 92.5), ("y0@9", 67.0, 82.5, 67.0, 85.5), ("x1@3", 71.5, 87.0, 68.5, 87.0), ("x1@7", 71.5, 91.0, 68.5, 91.0) })
                output.WriteLine($"cand {n} out={world.Ground(ox2, oy2):F2} in={world.Ground(ix2, iy2):F2} libre={world.WalkableLine(ox2, oy2, ix2, iy2)}");
            output.WriteLine("alley 81: " + world.WalkableLine(81, 89, 84, 89) + " " + finder.Find(world.CellAt(81,89), plaza, 1).Length);
        }
    }
}
