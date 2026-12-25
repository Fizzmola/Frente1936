using System;
using System.Collections.Generic;

namespace Frente.Core
{
    /// <summary>Un trozo de suelo ardiendo: prende a quien lo pisa, sea del bando que sea.</summary>
    public sealed class FirePatch
    {
        public const double Radius = 1.3;
        public const int BurnTicks = 8 * Simulation.TicksPerSecond;
        /// <summary>Tope de fuegos a la vez: el más viejo se apaga antes.</summary>
        public const int Most = 48;

        public double X;
        public double Y;
        public int Until;
        public int Owner;

        public void Sync(StateCodec c)
        {
            X = c.Real(X);
            Y = c.Real(Y);
            Until = c.Whole(Until);
            Owner = c.Whole(Owner);
        }
    }

    /// <summary>
    /// Armas pesadas: ametralladora con trípode, mortero y lanzallamas. Las lleva un especialista por bando, que
    /// manda una escuadra con dos fusileros (orden 'pesadas'), sea jugador o bot. Las dos primeras solo
    /// disparan montadas: hay que pararse, montarlas y desmontarlas para moverse. Valores de juego, no reales.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Montar y desmontar, en ticks. Mientras tanto ni se anda ni se dispara.</summary>
        public const int DeployTicks = 50;
        public const int PackTicks = 30;
        /// <summary>La ametralladora montada gira esto a cada lado de donde se plantó, y no más rápido que esto.</summary>
        public const double GunArcDegrees = 35.0;
        public const double GunTurnDegreesPerTick = 3.0;
        /// <summary>Velocidad máxima con el arma pesada a cuestas; no se corre ni se salta.</summary>
        public const double HeavyWalk = 2.7;
        /// <summary>Con los depósitos del lanzallamas se corre menos.</summary>
        public const double FlameRun = 4.7;

        public const double MortarMinRange = 35.0;
        public const double MortarMaxRange = 220.0;

        public const double FlameReach = 18.0;
        /// <summary>Lo que arde alguien tras salir de la llama y el daño por cada BurnEvery ticks.</summary>
        public const int BurnTicks = 80;
        public const int BurnEvery = 5;
        public const double BurnDamage = 3.0;

        public readonly List<FirePatch> Fires = new List<FirePatch>();

        /// <summary>Lleva a cuestas un arma que hay que montar (aunque ahora empuñe la pistola).</summary>
        public static bool CarriesHeavy(Soldier s)
        {
            return s.Primary != null && s.Primary.NeedsDeploy;
        }

        /// <summary>Arma pesada montada y lista para disparar.</summary>
        public bool GunReady(Soldier s)
        {
            return s.Deployed && s.DeployUntil == 0;
        }

        /// <summary>Plantado: montando, montado o desmontando. No se mueve del sitio.</summary>
        public static bool Planted(Soldier s)
        {
            return s.Deployed || s.DeployUntil > 0;
        }

        /// <summary>"" si puede montar el arma aquí y ahora; si no, por qué no.</summary>
        public string DeployProblem(Soldier s)
        {
            if (!s.Alive || s.Riding >= 0) return "a pie";
            if (!CarriesHeavy(s)) return "tu arma no se monta";
            if (s.Slot != 0) return "guarda la pistola";
            if (s.Prone || Airborne(s) || s.Speed > 0.3) return "quédate quieto y sin tumbarte";
            if (s.Primary.Mortar && World.Covered(s.X, s.Y)) return "bajo techo no se puede disparar el mortero";
            return "";
        }

        private void ToggleDeploy(Soldier s)
        {
            if (s.DeployUntil > 0) return;
            if (!s.Deployed && DeployProblem(s) != "") return;
            s.DeployUntil = Tick + (s.Deployed ? PackTicks : DeployTicks);
            s.ReloadUntil = 0;
            s.Steady = 0.0;
            if (!s.Deployed)
            {
                s.ArcX = s.LookX;
                s.ArcY = s.LookY;
            }
            Events.Add(new GameEvent(Tick, GameEvent.GunDeploy, s.Id, s.Deployed ? 0 : 1, s.X, s.Y));
        }

        private void UpdateDeploy(Soldier s)
        {
            if (s.DeployUntil == 0 || Tick < s.DeployUntil) return;
            s.DeployUntil = 0;
            s.Deployed = !s.Deployed;
        }

        private static void Undeploy(Soldier s)
        {
            s.Deployed = false;
            s.DeployUntil = 0;
        }

        /// <summary>
        /// Una ametralladora montada no se gira como un fusil: va hacia donde se pide a su velocidad y sin salirse de
        /// su arco. Para cubrir otro lado hay que desmontarla.
        /// </summary>
        private static void TurnGun(Soldier s, double x, double y)
        {
            double arc = Math.Atan2(s.ArcY, s.ArcX);
            double limit = GunArcDegrees * Math.PI / 180.0;
            double step = GunTurnDegreesPerTick * Math.PI / 180.0;
            double now = Wrap(Math.Atan2(s.LookY, s.LookX) - arc);
            double wanted = Math.Max(-limit, Math.Min(limit, Wrap(Math.Atan2(y, x) - arc)));
            double angle = arc + Math.Max(-limit, Math.Min(limit, now + Math.Max(-step, Math.Min(step, wanted - now))));
            s.LookX = Math.Cos(angle);
            s.LookY = Math.Sin(angle);
        }

        private static double Wrap(double a)
        {
            while (a > Math.PI) a -= 2.0 * Math.PI;
            while (a < -Math.PI) a += 2.0 * Math.PI;
            return a;
        }

        /// <summary>
        /// Solo el especialista sabe usar un arma pesada: si otra clase la llevara, al volver a la IA recupera la suya.
        /// </summary>
        private void DropSupportWeapon(Soldier s)
        {
            // El especialista conserva su arma, y montada si lo estaba: el bot sigue donde lo dejó el jugador.
            if (s.Kind == Arsenal.Heavy) return;
            Undeploy(s);
            if (s.Primary == null || !s.Primary.Special) return;
            s.Variant = AiVariant(arsenal, s.Side, s.Kind, s.Id);
            s.Primary = arsenal.Long(s.Side, s.Kind, s.Variant);
            s.Slot = 0;
            s.Rounds = s.Primary.Rounds;
            s.OtherRounds = s.HasSidearm ? s.Secondary.Rounds : 0;
            s.ReloadUntil = 0;
            int supplies = s.Supplies;
            FillReserve(s);
            s.Supplies = supplies;
        }

        /// <summary>Cuánto tarda en llegar otro especialista cuando cae el del bando.</summary>
        public const int HeavyRespawnTicks = 180 * TicksPerSecond;
        /// <summary>Lado mayor a partir del cual un mapa es abierto: con menos, el mortero apenas tiene sitio.</summary>
        public const double OpenMap = 300.0;

        /// <summary>Con una escuadra más, dos plazas pueden caer en el mismo hueco libre: la segunda se aparta un paso.</summary>
        private void StepAside(Soldier s)
        {
            double x = s.X, y = s.Y;
            for (int k = 0; k <= 48; k++)
            {
                int ring = (k + 7) / 8;
                double a = 2.0 * Math.PI * k / 8.0;
                double px = x + Math.Cos(a) * ring, py = y + Math.Sin(a) * ring;
                if (k > 0 && (Collides(px, py) || !World.OpenGround(px, py) || World.InsideHouse(px, py))) continue;
                bool taken = false;
                foreach (Soldier other in Soldiers)
                {
                    if (other == null || other.Id == s.Id || !other.Alive) continue;
                    double dx = other.X - px, dy = other.Y - py;
                    if (dx * dx + dy * dy < 0.36) { taken = true; break; }
                }
                if (taken) continue;
                s.X = px;
                s.Y = py;
                return;
            }
        }

        /// <summary>
        /// Arma con la que entra un bot especialista. Quien ataca una fase lleva sobre todo lanzallamas y mortero; quien
        /// defiende, ametralladora. En conquista alterna, con más mortero cuanto más abierto es el mapa. Sin azar.
        /// </summary>
        private void ChooseHeavy(Soldier s)
        {
            const int gun = 0, mortar = 1, flame = 2;
            bool open = Math.Max(World.Width, World.Height) > OpenMap;
            int[] turns = Offensive == null ? (open ? new int[] { gun, mortar, gun, flame } : new int[] { gun, flame, gun, mortar })
                : Offensive.Attacker == s.Side ? new int[] { flame, mortar, gun } : new int[] { gun, gun, mortar };
            s.Variant = turns[(s.Deaths + (int)(startSeed % turns.Length) + turns.Length) % turns.Length];
            s.Primary = arsenal.Long(s.Side, s.Kind, s.Variant);
        }

        // ---- mortero -------------------------------------------------------

        /// <summary>Radio en metros dentro del que puede caer un proyectil pedido a esa distancia.</summary>
        public static double MortarSpread(double distance)
        {
            return 1.5 + 0.022 * distance;
        }

        /// <summary>Ticks que tarda en caer: sube muy alto, así que ni de cerca es inmediato.</summary>
        public static int MortarFlight(double distance)
        {
            return (int)Math.Round((3.0 + distance / 70.0) * TicksPerSecond);
        }

        /// <summary>"" si el mortero de este soldado alcanza ese punto; si no, por qué no.</summary>
        public string MortarProblem(Soldier s, double x, double y)
        {
            if (!GunReady(s)) return "monta antes el mortero";
            if (x < 0.0 || y < 0.0 || x > World.Width || y > World.Height) return "fuera del mapa";
            double d = Math.Sqrt(DistanceSquared(s.X, s.Y, x, y));
            if (d < MortarMinRange) return "demasiado cerca";
            if (d > MortarMaxRange) return "fuera de alcance";
            return "";
        }

        private void FireMortar(Soldier s)
        {
            double tx = s.Intent.TargetX;
            double ty = s.Intent.TargetY;
            if (!s.Intent.HasTarget || MortarProblem(s, tx, ty) != "") return;
            double d = Math.Sqrt(DistanceSquared(s.X, s.Y, tx, ty));
            s.LookX = (tx - s.X) / d;
            s.LookY = (ty - s.Y) / d;
            double angle = rng.NextDouble() * 2.0 * Math.PI;
            double off = Math.Sqrt(rng.NextDouble()) * MortarSpread(d);
            Grenade g = new Grenade();
            g.Shell = true;
            g.Owner = s.Id;
            g.Side = s.Side;
            g.FromX = s.X;
            g.FromY = s.Y;
            g.X = Math.Max(0.5, Math.Min(World.Width - 0.5, tx + Math.Cos(angle) * off));
            g.Y = Math.Max(0.5, Math.Min(World.Height - 0.5, ty + Math.Sin(angle) * off));
            g.ThrowTick = Tick;
            g.LandTick = Tick + MortarFlight(d);
            Grenades.Add(g);
            s.Rounds--;
            s.LastShotTick = Tick;
            s.NextShotTick = Tick + s.Weapon.IntervalTicks;
            Metrics.MortarShots++;
            perception.Hear(s, Soldiers, Tick);
            Events.Add(new GameEvent(Tick, GameEvent.MortarFired, s.Id, g.LandTick, g.X, g.Y));
        }

        // ---- lanzallamas ---------------------------------------------------

        private void FireFlame(Soldier s)
        {
            Weapon weapon = s.Weapon;
            s.NextShotTick = Tick + weapon.IntervalTicks;
            s.LastShotTick = Tick;
            s.Rounds--;
            double sway = rng.NextCentered() * 0.05;
            double ux = s.LookX - s.LookY * sway;
            double uy = s.LookY + s.LookX * sway;
            double n = Math.Sqrt(ux * ux + uy * uy);
            ux /= n;
            uy /= n;
            // Mirando al suelo la llama se queda más cerca.
            double reach = GroundReach(s, World.Reach(s.X, s.Y, ux, uy, FlameReach), ux, uy);
            foreach (Soldier t in Soldiers)
            {
                if (t == s || !t.Alive || t.Riding >= 0) continue;
                double dx = t.X - s.X;
                double dy = t.Y - s.Y;
                double along = dx * ux + dy * uy;
                if (along < 0.0 || along > reach + 1.0) continue;
                if (Math.Abs(dx * uy - dy * ux) > 0.6 + along * 0.09 || !World.LineOfSight(s.X, s.Y, t.X, t.Y)) continue;
                double damage = (weapon.DamageMin + rng.NextDouble() * (weapon.DamageMax - weapon.DamageMin)) * weapon.DamageScale(along);
                if (t.Crouched && World.CoverAgainst(t.X, t.Y, s.X, s.Y) > 0) damage *= 0.4;
                Burn(t, s.Id);
                t.PendingDamage += damage;
                t.PendingFrom = s.Id;
                t.Suppression = 1.0;
                Metrics.FlameHits++;
                if (Tick % 10 == 0) Events.Add(new GameEvent(Tick, GameEvent.Hit, t.Id, s.Id, t.X, t.Y));
            }
            double ex = s.X + ux * reach;
            double ey = s.Y + uy * reach;
            if (Tick % 4 < weapon.IntervalTicks) HeatHouse(ex, ey, s.Id);
            if (Tick % 4 < weapon.IntervalTicks) Ignite(s.X + ux * Math.Max(1.0, reach - 0.8), s.Y + uy * Math.Max(1.0, reach - 0.8), s.Id);
            if (Tick % 20 < weapon.IntervalTicks) perception.Hear(s, Soldiers, Tick);
            Events.Add(new GameEvent(Tick, GameEvent.FlameShot, s.Id, -1, ex, ey));
        }

        private void Ignite(double x, double y, int owner)
        {
            foreach (FirePatch f in Fires)
            {
                if (DistanceSquared(f.X, f.Y, x, y) > 1.4 * 1.4) continue;
                f.Until = Tick + FirePatch.BurnTicks;
                f.Owner = owner;
                return;
            }
            if (Fires.Count >= FirePatch.Most) Fires.RemoveAt(0);
            Fires.Add(new FirePatch { X = x, Y = y, Until = Tick + FirePatch.BurnTicks, Owner = owner });
        }

        private void Burn(Soldier t, int from)
        {
            if (t.BurnUntil <= Tick) t.Morale = Math.Max(0.0, t.Morale - 0.25);
            t.BurnUntil = Tick + BurnTicks;
            t.BurnFrom = from;
        }

        /// <summary>Fuego del suelo y ropa ardiendo. Tumbarse y rodar apaga la ropa tres veces antes.</summary>
        private void UpdateFire()
        {
            for (int i = Fires.Count - 1; i >= 0; i--)
            {
                FirePatch f = Fires[i];
                if (Tick >= f.Until)
                {
                    Fires.RemoveAt(i);
                    continue;
                }
                foreach (Soldier t in Soldiers)
                {
                    if (t.Alive && t.Riding < 0 && DistanceSquared(f.X, f.Y, t.X, t.Y) < FirePatch.Radius * FirePatch.Radius) Burn(t, f.Owner);
                }
            }
            foreach (Soldier t in Soldiers)
            {
                if (!t.Alive || t.BurnUntil <= Tick) continue;
                if (t.Prone) t.BurnUntil -= 2;
                if ((Tick + t.Id) % BurnEvery != 0) continue;
                t.PendingDamage += BurnDamage;
                t.PendingFrom = t.BurnFrom;
                t.Suppression = Math.Max(t.Suppression, 0.7);
            }
        }

        private void SyncFires(StateCodec c)
        {
            int count = c.Whole(Fires.Count);
            if (!c.Writing())
            {
                Fires.Clear();
                for (int i = 0; i < count && i < FirePatch.Most; i++) Fires.Add(new FirePatch());
            }
            foreach (FirePatch f in Fires) f.Sync(c);
        }
    }
}
