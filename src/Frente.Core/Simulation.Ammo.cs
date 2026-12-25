using System;

namespace Frente.Core
{
    /// <summary>
    /// Bloque A de la revisión 5: munición limitada y suministro del Apoyo.
    /// Cada arma larga lleva cargadores de reserva según la clase. Al recargar se gastan; sin reserva no se recarga
    /// el arma larga. La pistola no gasta reserva: es el último recurso. El Apoyo deja una caja de munición que
    /// reparte cargadores (y granadas al Asalto) a los compañeros que se acercan. Las mismas reglas para el jugador
    /// y para la IA. Inspirado en la caja de munición del Apoyo de Battlefield, sin su sistema de puntos.
    /// </summary>
    public sealed partial class Simulation
    {
        public const int AmmoBoxCharges = 12;
        public const int AmmoBoxTicks = 45 * TicksPerSecond;
        public const int AmmoBoxCooldown = 60 * TicksPerSecond;
        public const double AmmoBoxRadius = 3.0;

        /// <summary>Cargadores de reserva por clase. El Fusilero lleva más: es el que sostiene el frente.</summary>
        public static int SpareMagazines(int kind)
        {
            switch (kind)
            {
                case 0: return 7;
                case Barricade.BuilderKind: return 4;
                case Arsenal.Assault: return 3;
                case Arsenal.Sniper: return 5;
                default: return 4;
            }
        }

        /// <summary>Cargadores de reserva con esa arma: los suyos si los fija, si no los de la clase.</summary>
        public static int SparesFor(Weapon weapon, int kind)
        {
            return weapon.Spares >= 0 ? weapon.Spares : SpareMagazines(kind);
        }

        /// <summary>
        /// Cartuchos que da una caja o un caído: un cargador, y al menos cuatro para las armas de uno o dos tiros.
        /// El mortero recibe los proyectiles de uno en uno.
        /// </summary>
        public static int RefillOf(Weapon weapon)
        {
            return weapon.Mortar ? 1 : Math.Max(4, weapon.Rounds);
        }

        private void FillReserve(Soldier s)
        {
            s.MaxReserve = s.Primary.Rounds * SparesFor(s.Primary, s.Kind);
            s.Reserve = s.MaxReserve;
            s.AmmoUntil = 0;
            s.AmmoCharges = 0;
            s.AmmoReadyTick = 0;
            s.Looted = false;
            s.Supplies = s.Kind == Arsenal.Engineer ? EngineerSupplies : 0;
            s.MaxRockets = s.HasSidearm && s.Secondary.Rocket ? s.Secondary.Spares : 0;
            s.Rockets = s.MaxRockets;
            s.Mines = s.Kind == Arsenal.Engineer ? MinesPerLife : 0;
        }

        /// <summary>Se puede recargar el arma en la mano: la pistola siempre; el arma larga, si queda reserva.</summary>
        public bool CanReload(Soldier s)
        {
            return s.Slot == 1 ? !s.Secondary.Rocket || s.Rockets > 0 : s.Reserve > 0;
        }

        private void FinishReload(Soldier s)
        {
            int need = s.MagazineSize() - s.Rounds;
            if (s.Slot == 1)
            {
                if (s.Secondary.Rocket) s.Rockets = Math.Max(0, s.Rockets - need);
                s.Rounds = s.MagazineSize();
                return;
            }
            int take = Math.Min(need, s.Reserve);
            s.Reserve -= take;
            s.Rounds += take;
        }

        public bool CanPlaceAmmo(Soldier s)
        {
            return s.Alive && s.Kind == Barricade.BuilderKind && s.Riding < 0 && Tick >= s.AmmoReadyTick;
        }

        public bool AmmoBoxActive(Soldier owner)
        {
            return owner.AmmoCharges > 0 && Tick < owner.AmmoUntil;
        }

        private void PlaceAmmo(Soldier s)
        {
            if (!CanPlaceAmmo(s)) return;
            s.AmmoX = s.X;
            s.AmmoY = s.Y;
            s.AmmoCharges = AmmoBoxCharges;
            s.AmmoUntil = Tick + AmmoBoxTicks;
            s.AmmoReadyTick = Tick + AmmoBoxCooldown;
            Metrics.AmmoBoxes++;
            Events.Add(new GameEvent(Tick, GameEvent.AmmoBoxPlaced, s.Id, -1, s.X, s.Y));
        }

        /// <summary>Lo que le falta a un soldado y una caja puede darle: cargadores, vendas o granadas.</summary>
        public static bool WantsSupplies(Soldier s)
        {
            return s.Reserve < s.MaxReserve || (s.Kind == Arsenal.Assault && s.Grenades < Grenade.PerLife)
                || (s.Kind == 0 && s.Grenades < 1)
                || (s.Kind == Arsenal.Engineer && (s.Supplies < EngineerSupplies || s.Rockets < s.MaxRockets || s.Mines < MinesPerLife)) || s.Bandages < s.MaxBandages;
        }

        /// <summary>Una vez por segundo: cada caja da un cargador a cada compañero que está a su lado y lo necesita.</summary>
        private void SupplyAmmo()
        {
            foreach (Soldier owner in Soldiers)
            {
                if (!AmmoBoxActive(owner)) continue;
                foreach (Soldier s in Soldiers)
                {
                    if (owner.AmmoCharges <= 0) break;
                    if (!s.Alive || s.Side != owner.Side || s.Riding >= 0 || !WantsSupplies(s)
                        || DistanceSquared(s.X, s.Y, owner.AmmoX, owner.AmmoY) > AmmoBoxRadius * AmmoBoxRadius
                        || !World.LineOfSight(s.X, s.Y, owner.AmmoX, owner.AmmoY)) continue;
                    if (s.Reserve < s.MaxReserve) s.Reserve = Math.Min(s.MaxReserve, s.Reserve + RefillOf(s.Primary));
                    else if (s.Kind == Arsenal.Engineer && s.Supplies < EngineerSupplies) s.Supplies++;
                    else if (s.Rockets < s.MaxRockets) s.Rockets++;
                    else if (s.Kind == Arsenal.Engineer && s.Mines < MinesPerLife) s.Mines++;
                    else if (s.Bandages < s.MaxBandages) s.Bandages++;
                    else s.Grenades++;
                    owner.AmmoCharges--;
                    Metrics.Resupplies++;
                    Events.Add(new GameEvent(Tick, GameEvent.Resupplied, s.Id, owner.Id, s.X, s.Y));
                }
            }
        }

        public const double LootReach = 1.5;

        /// <summary>
        /// Una vez por segundo: quien pasa junto a un caído (de cualquier bando) recoge un cargador de su reserva,
        /// una vez por cuerpo. Favorece a quien avanza sobre el terreno ganado, como recoger munición en Hell Let Loose.
        /// </summary>
        private void LootBodies()
        {
            foreach (Soldier s in Soldiers)
            {
                if (!s.Alive || s.Riding >= 0 || s.Reserve >= s.MaxReserve) continue;
                foreach (Soldier body in Soldiers)
                {
                    if (body.Alive || body.Looted || body.Deaths == 0
                        || DistanceSquared(s.X, s.Y, body.X, body.Y) > LootReach * LootReach) continue;
                    body.Looted = true;
                    s.Reserve = Math.Min(s.MaxReserve, s.Reserve + RefillOf(s.Primary));
                    Metrics.Loots++;
                    Events.Add(new GameEvent(Tick, GameEvent.Resupplied, s.Id, -1, s.X, s.Y));
                    break;
                }
            }
        }

        /// <summary>La caja activa de su bando más cercana a ese punto, a esta distancia como mucho; null si no hay.</summary>
        public Soldier NearestAmmoBox(int side, double x, double y, double range)
        {
            Soldier best = null;
            double bestD = range * range;
            foreach (Soldier o in Soldiers)
            {
                if (o.Side != side || !AmmoBoxActive(o)) continue;
                double d = DistanceSquared(x, y, o.AmmoX, o.AmmoY);
                if (d > bestD) continue;
                bestD = d;
                best = o;
            }
            return best;
        }
    }
}
