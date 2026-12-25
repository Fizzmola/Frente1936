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
            return ConvergeAim(shooter, cameraX, cameraY, lookX, lookY, out aimX, out aimY, out _);
        }

        /// <summary>Igual, y además la distancia en planta desde la cámara hasta el punto bajo la cruz.</summary>
        public bool ConvergeAim(Soldier shooter, double cameraX, double cameraY, double lookX, double lookY,
            out double aimX, out double aimY, out double cameraReach)
        {
            aimX = lookX;
            aimY = lookY;
            cameraReach = 0.0;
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
            foreach (Vehicle v in World.Vehicles)
            {
                if (v.Side == shooter.Side || v.Wrecked || v.Flying) continue;
                double hit = v.Enter(cameraX, cameraY, lookX, lookY, reach, 0.0);
                if (hit > behind + 0.5) reach = hit;
            }
            cameraReach = reach;
            double ax = cameraX + lookX * reach - shooter.X;
            double ay = cameraY + lookY * reach - shooter.Y;
            double d = Math.Sqrt(ax * ax + ay * ay);
            // Muy cerca (pegado a una pared) no se corrige: el giro sería brusco y sin sentido.
            if (d < 1.5) return false;
            aimX = ax / d;
            aimY = ay / d;
            return true;
        }

        // ---- P1-04: altura de la mira -------------------------------------------------------

        /// <summary>Holgura vertical del cuerpo: el borde de la silueta cuenta como impacto.</summary>
        public const double BodyHeightMargin = 0.1;

        /// <summary>Altura de los ojos sobre el suelo; la misma que usa la cámara en primera persona.</summary>
        public static double EyeHeight(bool crouched, bool prone)
        {
            return prone ? 0.42 : crouched ? 1.08 : 1.62;
        }

        /// <summary>Altura de los pies, contando el salto: en el aire, la mira y el impacto suben con el cuerpo.</summary>
        public double Feet(Soldier s)
        {
            return World.Ground(s.X, s.Y) + JumpHeight(s, 0.0);
        }

        /// <summary>Altura de los ojos de un soldado en su sitio y postura actuales, salto incluido.</summary>
        public double Eyes(Soldier s)
        {
            return Feet(s) + EyeHeight(s.Crouched, s.Prone);
        }

        /// <summary>Alto del cuerpo que puede recibir el disparo.</summary>
        public static double BodyHeight(bool crouched, bool prone)
        {
            return prone ? 0.5 : crouched ? 1.2 : 1.8;
        }

        /// <summary>
        /// Si el jugador mandó la pendiente de su mira, la bala pasa a una altura concreta al llegar
        /// al blanco: por encima de la cabeza o bajo sus pies no le da. Sin pendiente, todo vale como antes.
        /// </summary>
        private bool PassesAtBodyHeight(Soldier shooter, Soldier target, double along)
        {
            if (shooter.ControllerId == Soldier.AiController || !shooter.Intent.HasAimSlope) return true;
            double height = Eyes(shooter) + shooter.Intent.AimSlope * along;
            double feet = Feet(target);
            return height >= feet - BodyHeightMargin
                && height <= feet + BodyHeight(target.Crouched, target.Prone) + BodyHeightMargin;
        }

        /// <summary>Daño de un tiro a la cabeza del jugador frente al de cuerpo.</summary>
        public const double HeadMultiplier = 1.8;

        /// <summary>Franja de la cabeza: lo más alto de la silueta, de pie, agachado o tumbado.</summary>
        public static double HeadBand(bool crouched, bool prone)
        {
            return prone ? 0.2 : crouched ? 0.25 : 0.28;
        }

        /// <summary>
        /// ¿El impacto fue en la cabeza? El jugador, por la altura de su mira al llegar al blanco. La IA no apunta a
        /// una altura: una de cada diez balas (una de cada cuatro con visor) da en la cabeza, sin gastar números
        /// aleatorios para no cambiar el resto de la partida.
        /// </summary>
        private bool HeadHit(Soldier shooter, Soldier target, double along, bool scoped)
        {
            if (shooter.ControllerId != Soldier.AiController && shooter.Intent.HasAimSlope)
            {
                double height = Eyes(shooter) + shooter.Intent.AimSlope * along;
                double top = Feet(target) + BodyHeight(target.Crouched, target.Prone);
                return height >= top - HeadBand(target.Crouched, target.Prone) && height <= top + BodyHeightMargin;
            }
            uint h = unchecked((uint)(Tick * 73856093) ^ (uint)(shooter.Id * 19349663) ^ (uint)(target.Id * 83492791));
            h ^= h >> 13;
            h = unchecked(h * 0x5bd1e995);
            h ^= h >> 15;
            return h % 100 < (scoped ? 25u : 10u);
        }

        /// <summary>
        /// Hasta dónde llega en planta la bala del jugador: donde su recta corta el relieve. Antes se suponía el
        /// suelo plano a la altura del tirador y, cuesta abajo, el impacto se quedaba corto; cuesta arriba, al revés.
        /// </summary>
        private double GroundReach(Soldier shooter, double reach, double ux, double uy)
        {
            if (shooter.ControllerId == Soldier.AiController || !shooter.Intent.HasAimSlope) return reach;
            double start = Eyes(shooter);
            const double step = 0.5;
            for (double d = step; d < reach; d += step)
            {
                double x = shooter.X + ux * d, y = shooter.Y + uy * d;
                if (x < 0.0 || y < 0.0 || x > World.Width || y > World.Height) return d;
                if (start + shooter.Intent.AimSlope * d <= World.Ground(x, y)) return d;
            }
            return reach;
        }
    }
}
