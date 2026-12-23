using System;

namespace Frente.Core
{
    public sealed partial class Simulation
    {
        /// <summary>Distancia desde el borde del objetivo a la que empieza a buscarse sitio para la guarnición.</summary>
        public const double GarrisonGap = 4.0;
        /// <summary>Hasta dónde se aleja la guarnición buscando un sitio que no se vea desde el ataque.</summary>
        public const double GarrisonSearch = 40.0;

        /// <summary>
        /// P1 · Era. En la Ofensiva, las primeras escuadras del defensor empiezan ya junto al objetivo de la
        /// primera fase, en su lado y fuera de la vista de las apariciones del ataque: llegan antes que él y
        /// hay que quitárselo. Cada soldado se aleja del objetivo hasta el primer sitio libre, fuera de casas y
        /// sin línea de visión con ningún atacante a tiro. Solo al empezar la partida: las reapariciones
        /// siguen en la línea de la fase. No usa números aleatorios.
        /// </summary>
        private void Garrison(int squads)
        {
            int defender = 1 - Offensive.Attacker;
            Sector target = World.Sectors[Offensive.Phases[0].Sectors[0]];
            double toward = World.BaseX[defender] >= target.X ? 1.0 : -1.0;
            int count = Math.Min(squads, commanders[defender].Squads.Length);
            foreach (Soldier s in Soldiers)
            {
                if (s.Side != defender || s.SquadIndex >= count) continue;
                double row = s.SquadIndex - (count - 1) / 2.0;
                double y = target.Y + row * 8.0 + (s.Member - 2.5) * 1.5;
                double start = target.X + toward * (target.Radius + GarrisonGap + (s.Member % 2) * 1.5);
                for (double step = 0.0; step <= GarrisonSearch; step += 1.0)
                {
                    double x = start + toward * step;
                    if (x < 1.0 || x > World.Width - 1.0) break;
                    if (World.Collides(x, y) || !World.OpenGround(x, y) || SeenFromAttack(defender, x, y)) continue;
                    s.X = x;
                    s.Y = y;
                    s.LookX = -toward;
                    s.LookY = 0.0;
                    break;
                }
            }
            foreach (Squad q in Squads) q.Update(World, 0);
        }

        /// <summary>Algún atacante vivo, a tiro (185 m), ve ese punto.</summary>
        private bool SeenFromAttack(int defender, double x, double y)
        {
            foreach (Soldier a in Soldiers)
            {
                if (a.Side == defender || !a.Alive) continue;
                double dx = a.X - x, dy = a.Y - y;
                if (dx * dx + dy * dy <= 185.0 * 185.0 && World.LineOfSight(a.X, a.Y, x, y)) return true;
            }
            return false;
        }
    }
}
