using System;

namespace Frente.Core
{
    /// <summary>
    /// Maneras de persona, solo en los mapas v2: asomarse y esconderse, tirar a ráfagas, no quedarse clavado al descubierto,
    /// andar cuando no hay prisa, mirar alrededor y no seguir la ruta como por un raíl. No da información nueva a nadie.
    /// </summary>
    public sealed partial class BotBrain
    {
        /// <summary>Pasos de asomarse y de volver a esconderse; cada uno lleva su ritmo.</summary>
        public const int PeekTicks = 54, DuckTicks = 26;
        /// <summary>Sin prisa, los últimos metros se andan.</summary>
        public const double StrollReach = 16.0;

        /// <summary>De -1 a 1, siempre el mismo para el mismo soldado y asunto.</summary>
        internal static double Quirk(int id, int about)
        {
            uint h = unchecked((uint)(id * 73856093) ^ (uint)(about * 19349663) ^ 0x9e3779b9u);
            h ^= h >> 15;
            h = unchecked(h * 0x85ebca6bu);
            h ^= h >> 13;
            return h % 2001 / 1000.0 - 1.0;
        }

        /// <summary>Parapetado: se asoma, tira y se vuelve a agachar. Con las balas encima, se asoma menos.</summary>
        private static bool Ducks(Soldier me, int tick)
        {
            int peek = PeekTicks + (int)(14 * Quirk(me.Id, 1)) - (int)(26 * me.Suppression), duck = DuckTicks + (int)(8 * Quirk(me.Id, 2)) + (int)(24 * me.Suppression);
            return (tick + me.Id * 37) % (peek + duck) >= peek;
        }

        /// <summary>Las automáticas, a ráfagas; a bocajarro no se suelta el gatillo.</summary>
        private static bool Burst(Soldier me, double distance, int tick)
        {
            if (!me.Weapon.Automatic() || distance < 7.0) return true;
            int on = 9 + (int)(3 * Quirk(me.Id, tick / 40)), off = 9 + (int)Math.Min(14.0, distance * 0.22);
            return (tick + me.Id * 11) % (on + off) < on;
        }

        /// <summary>Disparando a la vista de todos no se queda clavado: cada pocos segundos da unos pasos a un lado.</summary>
        private static void Shuffle(Soldier me, World world, double x, double y, double homeX, double homeY, int tick)
        {
            int beat = 62 + (int)(16 * Quirk(me.Id, 3)), now = (tick + me.Id * 29) % beat;
            if (now < 16) SideOut(me, world, x, y, homeX, homeY);
        }

        /// <summary>
        /// Retoque del paso siguiente: la ruta se anda con algo de holgura en vez de por un raíl y, corriendo bajo fuego, en
        /// zigzag; sin prisa, al paso y mirando alrededor.
        /// </summary>
        private static void Amble(Soldier me, World world, double d, double toGoal, int tick)
        {
            Intent go = me.Intent;
            bool hot = me.Suppression > 0.15;
            if (!hot && toGoal < StrollReach && !world.IsStreet(world.CellAt(me.X, me.Y)) && me.Mind.Target < 0) go.Run = false;
            if (d > 4.0 && !world.IsNarrow(world.CellAt(me.X, me.Y)))
            {
                double wave = Math.Sin(tick * (hot && go.Run ? 0.17 : 0.05) * (1.0 + 0.25 * Quirk(me.Id, 4)) + me.Id * 1.7);
                double side = wave * (hot && go.Run ? 0.42 : 0.13), ahead = hot && go.Run ? 2.4 : 3.2;
                double x = go.MoveX - go.MoveY * side, y = go.MoveY + go.MoveX * side, n = Math.Sqrt(x * x + y * y);
                if (world.WalkableLine(me.X, me.Y, me.X + x / n * ahead, me.Y + y / n * ahead))
                {
                    go.MoveX = x / n;
                    go.MoveY = y / n;
                    go.LookX = go.MoveX;
                    go.LookY = go.MoveY;
                }
            }
            if (go.Run) return;
            // Cabeza y arma barren a un lado y a otro, con paradas.
            int glance = (tick / 26 + me.Id) % 6;
            double turn = glance == 1 ? 0.42 : glance == 4 ? -0.42 : glance == 2 ? 0.16 : 0.0;
            if (turn == 0.0) return;
            double c = Math.Cos(turn), s = Math.Sin(turn), lx = go.LookX;
            go.LookX = lx * c - go.LookY * s;
            go.LookY = lx * s + go.LookY * c;
        }
    }
}
