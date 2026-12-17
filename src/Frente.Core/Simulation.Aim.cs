using System;

namespace Frente.Core
{
    public sealed partial class Simulation
    {
        /// <summary>
        /// Convergencia de la mira en tercera persona. La cámara va detrás y a la derecha del
        /// soldado, así que la recta del centro de pantalla no es la del cañón: a 20 m pasaba a
        /// medio metro del objetivo y el núcleo daba el tiro por fallado aunque la mira estuviera
        /// encima. Se busca qué hay bajo la mira (el primer enemigo visible o el primer muro) y el
        /// cañón apunta a ese punto, como haría un rayo desde la cámara contra los colisionadores.
        /// No da información nueva: solo se mira lo que ya se dibuja bajo la cruz.
        /// </summary>
        public const double AimBodyRadius = 0.45;
        public const double AimRange = 150.0;

        public bool ConvergeAim(Soldier shooter, double cameraX, double cameraY, double lookX, double lookY,
            out double aimX, out double aimY)
        {
            aimX = lookX;
            aimY = lookY;
            double n = Math.Sqrt(lookX * lookX + lookY * lookY);
            if (n < 1e-6) return false;
            lookX /= n;
            lookY /= n;
            // Lo que queda entre la cámara y el soldado no cuenta: está detrás de su hombro.
            double behind = (shooter.X - cameraX) * lookX + (shooter.Y - cameraY) * lookY;
            double reach = World.Reach(cameraX, cameraY, lookX, lookY, AimRange);
            foreach (Soldier t in Soldiers)
            {
                if (t.Side == shooter.Side || !t.Alive) continue;
                double dx = t.X - cameraX;
                double dy = t.Y - cameraY;
                double along = dx * lookX + dy * lookY;
                if (along <= behind + 0.5 || along >= reach) continue;
                if (Math.Abs(dx * lookY - dy * lookX) > AimBodyRadius) continue;
                if (!World.LineOfSight(shooter.X, shooter.Y, t.X, t.Y)) continue;
                reach = along;
            }
            double ax = cameraX + lookX * reach - shooter.X;
            double ay = cameraY + lookY * reach - shooter.Y;
            double d = Math.Sqrt(ax * ax + ay * ay);
            // Muy cerca (pegado a una pared) no se corrige: el giro sería brusco y sin sentido.
            if (d < 1.5) return false;
            aimX = ax / d;
            aimY = ay / d;
            return true;
        }
    }
}
