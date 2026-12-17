using System;

namespace Frente.Core
{
    /// <summary>
    /// Revisión 5, bloque C: destrucción por estados. Las explosiones degradan muros y vallas destructibles; la carga
    /// del Ingeniero (su granada) hace el triple a las estructuras. Cada cambio de estado cambia de verdad el mapa:
    /// colisión, vista, casillas de paso y rutas de la IA (MapChanged), y queda en el guardado. El Ingeniero puede
    /// rehacer una pieza medio derruida o destruida una vez por bando y con material (dos por vida; la caja del
    /// Apoyo le repone uno).
    /// </summary>
    public sealed partial class Simulation
    {
        public const int BreakTarget = 2000;
        public const double DemolitionFactor = 3.0;
        public const int EngineerSupplies = 2;

        private void DamageBreakables(Grenade g)
        {
            Soldier owner = g.Owner >= 0 && g.Owner < Soldiers.Length ? Soldiers[g.Owner] : null;
            double factor = owner != null && owner.Kind == Arsenal.Engineer ? DemolitionFactor : 1.0;
            for (int i = 0; i < World.Breakables.Length; i++)
            {
                Breakable b = World.Breakables[i];
                if (b.Body.Open) continue;
                double damage = Grenade.DamageAt(b.DistanceTo(g.X, g.Y)) * factor;
                if (damage <= 0.0) continue;
                int before = b.State;
                b.Health = Math.Max(0.0, b.Health - damage);
                ApplyBreakState(b);
                if (b.State == before) continue;
                Metrics.StructureChanges++;
                Events.Add(new GameEvent(Tick, GameEvent.StructureChanged, g.Owner, i, (b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0));
                MapChanged();
            }
        }

        /// <summary>Lleva colisión y vista al estado que marca la salud.</summary>
        private void ApplyBreakState(Breakable b)
        {
            if (b.Health <= 0.0)
            {
                World.SetLowered(b.Body, false);
                World.SetOpen(b.Body, true);
                return;
            }
            World.SetOpen(b.Body, false);
            World.SetLowered(b.Body, b.Wall && b.Health <= b.MaxHealth / 3.0);
        }

        /// <summary>Alguien vivo o un camión dentro de la caja: no se puede rehacer encima.</summary>
        public bool BreakableOccupied(Breakable b)
        {
            foreach (Soldier t in Soldiers)
            {
                if (t.Alive && t.Riding < 0 && b.Body.Open && b.DistanceTo(t.X, t.Y) < World.BodyRadius) return true;
            }
            foreach (Vehicle v in World.Vehicles)
            {
                if (b.DistanceTo(v.X, v.Y) < Vehicle.Length / 2.0) return true;
            }
            return false;
        }

        /// <summary>Pieza que este Ingeniero puede rehacer ahora, o -1.</summary>
        public int RepairSite(Soldier s)
        {
            if (!s.Alive || s.Kind != Arsenal.Engineer || s.Riding >= 0 || s.Supplies <= 0) return -1;
            for (int i = 0; i < World.Breakables.Length; i++)
            {
                Breakable b = World.Breakables[i];
                if (b.State < Breakable.Partial || b.RebuiltBy(s.Side) || b.DistanceTo(s.X, s.Y) > Breakable.RepairReach) continue;
                if (BreakableOccupied(b)) continue;
                return i;
            }
            return -1;
        }

        private void FinishRepair(Soldier s)
        {
            if (s.RebuildProgress < Breakable.RepairTicks) return;
            int index = s.RebuildTarget - BreakTarget;
            Breakable b = World.Breakables[index];
            s.RebuildProgress = 0;
            s.RebuildTarget = -1;
            s.Intent.Rebuild = false;
            if (!s.Alive || s.Supplies <= 0 || b.State < Breakable.Partial || b.RebuiltBy(s.Side) || BreakableOccupied(b)) return;
            b.Health = b.MaxHealth;
            b.Rebuilt |= 1 << s.Side;
            s.Supplies--;
            ApplyBreakState(b);
            Metrics.StructureRepairs++;
            Events.Add(new GameEvent(Tick, GameEvent.StructureRepaired, s.Id, index, (b.Body.X0 + b.Body.X1) / 2.0, (b.Body.Y0 + b.Body.Y1) / 2.0));
            MapChanged();
        }

        private void SyncBreakables(StateCodec c)
        {
            int count = c.Whole(World.Breakables.Length);
            for (int i = 0; i < count; i++)
            {
                Breakable b = i < World.Breakables.Length ? World.Breakables[i] : new Breakable(new Obstacle(0, 0, 0, 0, true), true);
                b.Health = c.Real(b.Health);
                b.Rebuilt = c.Whole(b.Rebuilt);
                if (!c.Writing() && i < World.Breakables.Length) ApplyBreakState(b);
            }
        }
    }
}
