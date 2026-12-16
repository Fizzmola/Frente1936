using System.Text;
using Frente.Core;

namespace Frente.Headless
{
    /// <summary>Guarda la partida para el visor de diagnóstico. Solo lee el estado.</summary>
    public sealed class ReplayWriter
    {
        private const int FrameTicks = 10;
        private readonly Simulation sim;
        private readonly StringBuilder frames = new StringBuilder();
        private string[] known = new string[64];
        private int knownCount;

        public ReplayWriter(Simulation sim)
        {
            this.sim = sim;
        }

        private int ReasonIndex(string reason)
        {
            for (int i = 0; i < knownCount; i++)
            {
                if (known[i].Equals(reason)) return i;
            }
            known[knownCount] = reason;
            knownCount++;
            return knownCount - 1;
        }

        public void Capture()
        {
            if (sim.Tick % FrameTicks != 0) return;
            if (frames.Length > 0) frames.Append(",\n");
            frames.Append("[[");
            bool first = true;
            foreach (Soldier s in sim.Soldiers)
            {
                if (!first) frames.Append(",");
                first = false;
                if (!s.Alive)
                {
                    frames.Append("0");
                    continue;
                }
                int flags = (s.Crouched ? 1 : 0) + (s.Role == Role.Leader ? 2 : 0) + (sim.Tick - s.LastShotTick < FrameTicks ? 4 : 0);
                frames.Append("[").Append((int)(s.X * 10)).Append(",").Append((int)(s.Y * 10));
                frames.Append(",").Append((int)(s.LookX * 100)).Append(",").Append((int)(s.LookY * 100));
                frames.Append(",").Append((int)s.Mind.Action).Append(",").Append(ReasonIndex(s.Mind.Reason));
                frames.Append(",").Append(flags).Append(",").Append((int)(s.Health));
                // Contactos: identificador, posición recordada y si lo ve ahora.
                frames.Append(",[");
                bool firstContact = true;
                for (int e = 0; e < s.Knowledge.Tick.Length; e++)
                {
                    if (s.Knowledge.Tick[e] < 0 || sim.Tick - s.Knowledge.Tick[e] > (sim.Soldiers.Length > 40 ? 60 : 200)) continue;
                    if (!firstContact) frames.Append(",");
                    firstContact = false;
                    frames.Append(e).Append(",").Append((int)(s.Knowledge.X[e])).Append(",").Append((int)(s.Knowledge.Y[e]));
                    frames.Append(",").Append(s.Knowledge.Visible[e] ? 1 : 0);
                }
                frames.Append("]]");
            }
            frames.Append("],[");
            for (int i = 0; i < sim.World.Sectors.Length; i++)
            {
                if (i > 0) frames.Append(",");
                frames.Append((int)(sim.World.Sectors[i].Control * 100)).Append(",").Append(sim.World.Sectors[i].Owner);
            }
            frames.Append("],[").Append(sim.Reinforcements[0]).Append(",").Append(sim.Reinforcements[1]).Append("],[");
            for (int i = 0; i < sim.Squads.Length; i++)
            {
                if (i > 0) frames.Append(",");
                frames.Append(sim.Squads[i].SectorIndex);
            }
            frames.Append("]]");
        }

        public string Finish(string name, long seed)
        {
            StringBuilder o = new StringBuilder();
            o.Append("{\"version\":1,\"name\":\"").Append(name).Append("\",\"seed\":").Append(seed);
            o.Append(",\"width\":").Append((int)sim.World.Width).Append(",\"height\":").Append((int)sim.World.Height);
            o.Append(",\"winner\":").Append(sim.Winner).Append(",\"reason\":\"").Append(sim.EndReason).Append("\",\"obstacles\":[");
            bool first = true;
            foreach (Obstacle b in sim.World.Obstacles)
            {
                if (!first) o.Append(",");
                first = false;
                o.Append("[").Append((int)b.X0).Append(",").Append((int)b.Y0).Append(",").Append((int)b.X1).Append(",").Append((int)b.Y1);
                o.Append(",").Append(b.Tall ? 1 : 0).Append("]");
            }
            o.Append("],\"sectors\":[");
            first = true;
            foreach (Sector s in sim.World.Sectors)
            {
                if (!first) o.Append(",");
                first = false;
                o.Append("[\"").Append(s.Name).Append("\",").Append((int)s.X).Append(",").Append((int)s.Y).Append(",").Append((int)s.Radius).Append("]");
            }
            o.Append("],\"soldiers\":[");
            first = true;
            foreach (Soldier s in sim.Soldiers)
            {
                if (!first) o.Append(",");
                first = false;
                o.Append("[").Append(s.Side).Append(",").Append(s.SquadIndex).Append(",").Append(s.Kills).Append(",").Append(s.Deaths).Append("]");
            }
            o.Append("],\"reasons\":[");
            for (int i = 0; i < knownCount; i++)
            {
                if (i > 0) o.Append(",");
                o.Append("\"").Append(known[i]).Append("\"");
            }
            o.Append("],\"events\":[");
            first = true;
            foreach (GameEvent e in sim.Events)
            {
                if (e.Type == GameEvent.Shot) continue;
                if (!first) o.Append(",");
                first = false;
                o.Append("[").Append(e.Tick).Append(",").Append(e.Type).Append(",").Append(e.A).Append(",").Append(e.B);
                o.Append(",").Append((int)e.X).Append(",").Append((int)e.Y).Append("]");
            }
            return o.Append("],\"frames\":[\n").Append(frames).Append("]}\n").ToString();
        }
    }
}
