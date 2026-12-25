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

        public bool Airborne(Soldier s)
        {
            return Tick - s.JumpTick < JumpTicks;
        }

        /// <summary>Altura del cuerpo sobre el suelo (m), con la mezcla entre pasos para que el arco sea suave.</summary>
        public double JumpHeight(Soldier s, double blend)
        {
            if (s.ChuteZ > 0.0) return Math.Max(0.0, s.ChuteZ - blend * 5.5 / TicksPerSecond);
            double t = (Tick - s.JumpTick + blend) / JumpTicks;
            if (t <= 0.0 || t >= 1.0) return 0.0;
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
            double landX, landY;
            if (VaultTarget(s, dirX, dirY, out landX, out landY))
            {
                s.Vaulting = true;
                s.VaultFromX = s.X;
                s.VaultFromY = s.Y;
                s.VaultToX = landX;
                s.VaultToY = landY;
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
            double t = Math.Min(1.0, (Tick - s.JumpTick + 1.0) / JumpTicks);
            s.X = s.VaultFromX + (s.VaultToX - s.VaultFromX) * t;
            s.Y = s.VaultFromY + (s.VaultToY - s.VaultFromY) * t;
            if (t >= 1.0) s.Vaulting = false;
            return true;
        }
    }
}
