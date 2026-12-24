using System;

namespace Frente.Core
{
    /// <summary>
    /// Salto y franqueo del jugador, como en Battlefield: una pulsación salta; delante de una valla,
    /// un parapeto o un muro bajo, la misma pulsación lo cruza si al otro lado hay sitio. Los muros
    /// altos, las casas y los camiones no se franquean. La IA no salta: su navegación no lo necesita.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>0,6 s en el aire.</summary>
        public const int JumpTicks = 12;
        /// <summary>Trepar una tapia: 1,3 s con las manos ocupadas.</summary>
        public const int ClimbTicks = 26;
        /// <summary>Hasta 1,4 m por delante se busca el obstáculo bajo; se aterriza como mucho 3 m más allá del primer contacto.</summary>
        public const double VaultReach = 1.4;
        public const double VaultLanding = 3.0;

        /// <summary>
        /// P2-07 · Agachado y salto. Antes, quien saltaba con Ctrl izq. mantenido dejaba de contar como agachado
        /// en el aire y avanzaba de pie, incluso corriendo (3,1 m en 0,6 s frente a 0,9 m por el suelo): saltar
        /// seguido era más rápido que andar agachado. Cada regla se puede elegir para compararlas en Unity.
        /// </summary>
        public enum CrouchJumpRule
        {
            /// <summary>Como antes de P2-07: en el aire se anda o se corre de pie.</summary>
            Original,
            /// <summary>Variante A1: en el aire se conserva la velocidad de la postura del despegue.</summary>
            KeepTakeoffSpeed,
            /// <summary>Variante A2: agachado no se salta ni se franquea, como tumbado. Hay que soltar Ctrl izq.</summary>
            NoCrouchedJump,
        }

        /// <summary>Regla de toda partida nueva. Para comparar en Unity, cambia este valor.</summary>
        public const CrouchJumpRule DefaultCrouchJump = CrouchJumpRule.KeepTakeoffSpeed;

        /// <summary>Regla de esta partida. No se guarda: es una opción de prueba.</summary>
        public CrouchJumpRule CrouchJump = DefaultCrouchJump;

        private static int AirTicks(Soldier s)
        {
            return s.Climbing ? ClimbTicks : JumpTicks;
        }

        public bool Airborne(Soldier s)
        {
            return Tick - s.JumpTick < AirTicks(s);
        }

        /// <summary>Altura del cuerpo sobre el suelo (m), con la mezcla entre pasos para que el arco sea suave.</summary>
        public double JumpHeight(Soldier s, double blend)
        {
            double t = (Tick - s.JumpTick + blend) / AirTicks(s);
            if (t <= 0.0 || t >= 1.0) return 0.0;
            // La tapia se sube a pulso, se cruza por arriba y se cae del otro lado.
            if (s.Climbing) return 2.0 * Math.Min(1.0, Math.Min(t / 0.55, (1.0 - t) / 0.2));
            return (s.Vaulting ? 1.1 : 0.5) * Math.Sin(Math.PI * t);
        }

        /// <summary>Devuelve si despegó. Tumbado, montado o ya en el aire no se salta.</summary>
        private bool TryJump(Soldier s, double dirX, double dirY, bool crouching)
        {
            if (!s.Alive || s.Riding >= 0 || s.Prone || Airborne(s)) return false;
            // Solo cuenta si sigue pidiendo agacharse: soltar Ctrl y pulsar Espacio a la vez sí salta.
            if (s.Intent.Crouch && CrouchJump == CrouchJumpRule.NoCrouchedJump) return false;
            double n = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (n < 1e-6) { dirX = s.LookX; dirY = s.LookY; n = Math.Sqrt(dirX * dirX + dirY * dirY); }
            if (n < 1e-6) return false;
            dirX /= n;
            dirY /= n;
            s.JumpTick = Tick;
            s.JumpCrouched = crouching;
            s.Vaulting = false;
            s.Climbing = false;
            double landX, landY;
            if (VaultTarget(s, dirX, dirY, out landX, out landY))
            {
                s.Vaulting = true;
                s.VaultFromX = s.X;
                s.VaultFromY = s.Y;
                s.VaultToX = landX;
                s.VaultToY = landY;
            }
            else if (!crouching && !s.Winded && ClimbTarget(s, dirX, dirY, out landX, out landY))
            {
                s.Vaulting = true;
                s.Climbing = true;
                s.VaultFromX = s.X;
                s.VaultFromY = s.Y;
                s.VaultToX = landX;
                s.VaultToY = landY;
                s.ReloadUntil = 0;
                s.NextShotTick = Math.Max(s.NextShotTick, Tick + ClimbTicks);
                s.Fatigue = Math.Min(1.0, s.Fatigue + 0.15);
            }
            return true;
        }

        /// <summary>Punto libre al otro lado del primer obstáculo bajo delante; falso si es alto o no hay sitio.</summary>
        public bool VaultTarget(Soldier s, double dirX, double dirY, out double landX, out double landY)
        {
            landX = s.X;
            landY = s.Y;
            for (double d = 0.2; d <= VaultReach; d += 0.1)
            {
                double px = s.X + dirX * d, py = s.Y + dirY * d;
                Obstacle o = World.Blocking(px, py);
                if (o == null)
                {
                    // Un camión delante no se salta.
                    if (Collides(px, py)) return false;
                    continue;
                }
                if (o.Tall || o.Water) return false;
                for (double e = d + 0.2; e <= d + VaultLanding; e += 0.1)
                {
                    double qx = s.X + dirX * e, qy = s.Y + dirY * e;
                    if (Collides(qx, qy)) continue;
                    // Nada alto entre el despegue y el aterrizaje (una tapia detrás de la valla, una esquina).
                    if (!World.LineOfSight(s.X, s.Y, qx, qy)) return false;
                    landX = qx;
                    landY = qy;
                    return true;
                }
                return false;
            }
            return false;
        }

        /// <summary>Punto libre al otro lado de la tapia que tiene delante; falso si es una casa, es más alta o no hay sitio.</summary>
        public bool ClimbTarget(Soldier s, double dirX, double dirY, out double landX, out double landY)
        {
            landX = s.X;
            landY = s.Y;
            bool wall = false;
            for (double d = 0.1; d <= 2.4; d += 0.1)
            {
                double px = s.X + dirX * d, py = s.Y + dirY * d;
                Obstacle o = World.Blocking(px, py);
                if (o != null)
                {
                    if (!o.Scalable || !wall && d > 1.0) return false;
                    wall = true;
                    continue;
                }
                if (Collides(px, py)) return false;
                if (!wall) continue;
                // Ni desde un bancal alto ni a un patio hondo: la tapia mide lo que mide.
                if (Math.Abs(World.Ground(px, py) - World.Ground(s.X, s.Y)) > 1.2) return false;
                landX = px;
                landY = py;
                return true;
            }
            return false;
        }

        /// <summary>Si cuenta como agachado para la velocidad (no para la altura): en el aire, según la regla elegida.</summary>
        private bool CrouchedForSpeed(Soldier s)
        {
            if (s.Crouched) return true;
            return CrouchJump == CrouchJumpRule.KeepTakeoffSpeed && s.JumpCrouched && Airborne(s);
        }

        /// <summary>Durante un franqueo el cuerpo sigue el arco y no anda. Devuelve si lo ha movido.</summary>
        private bool CarryVault(Soldier s)
        {
            if (!s.Vaulting) return false;
            if (!Airborne(s))
            {
                s.Vaulting = false;
                return false;
            }
            double t = Math.Min(1.0, (Tick - s.JumpTick + 1.0) / AirTicks(s));
            // Trepando, primero se sube y luego se pasa.
            double go = s.Climbing ? Math.Max(0.0, Math.Min(1.0, (t - 0.45) / 0.45)) : t;
            s.X = s.VaultFromX + (s.VaultToX - s.VaultFromX) * go;
            s.Y = s.VaultFromY + (s.VaultToY - s.VaultFromY) * go;
            if (t >= 1.0) s.Vaulting = false;
            return true;
        }
    }
}
