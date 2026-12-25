namespace Frente.Core
{
    public sealed partial class Simulation
    {
        public bool FieldKits { get; }
        public const int ReviveDuration = 3 * TicksPerSecond;

        public bool CanPlaceAid(Soldier s)
        {
            return FieldKits && s.IsMedic && s.Alive && s.Riding < 0 && s.AidUntil == 0;
        }

        private bool CanRevive(Soldier medic, Soldier patient)
        {
            return FieldKits && (medic.IsMedic && medic.Syringes > 0 || Modern && medic.SquadIndex == patient.SquadIndex) && medic.Alive && medic.Riding < 0
                && medic.ControllerId != Soldier.AiController && patient.Side == medic.Side
                && !patient.Alive && !patient.HasBeenRevived && patient.DownedAt >= 0 && Tick < patient.RespawnTick
                && DistanceSquared(medic.X, medic.Y, patient.X, patient.Y) <= 1.8 * 1.8
                && !Collides(patient.X, patient.Y) && World.LineOfSight(medic.X, medic.Y, patient.X, patient.Y);
        }

        public Soldier RevivalPatient(Soldier medic)
        {
            if (!FieldKits || !Modern && (!medic.IsMedic || medic.Syringes <= 0) || medic.ControllerId == Soldier.AiController) return null;
            foreach (Soldier candidate in Soldiers)
                if (CanRevive(medic, candidate)) return candidate;
            return null;
        }

        private void FinishRevival(Soldier medic, Soldier patient)
        {
            medic.BandageProgress = 0;
            medic.BandageTarget = -1;
            if (!CanRevive(medic, patient)) return;
            bool kit = medic.IsMedic && medic.Syringes > 0;
            if (kit) medic.Syringes--;
            medic.UsedRevival = true;
            patient.HasBeenRevived = true;
            patient.DownedAt = -1;
            patient.Alive = true;
            patient.Health = kit ? 45.0 : 25.0;
            patient.ReloadUntil = 0;
            patient.Suppression = 0.3;
            patient.Intent.Stop();
            Events.Add(new GameEvent(Tick, GameEvent.Revived, patient.Id, medic.Id, patient.X, patient.Y));
        }

        private void SupplyFirstAid()
        {
            foreach (Soldier owner in Soldiers)
            {
                if (owner.AidCharges <= 0 || Tick >= owner.AidUntil) continue;
                Soldier patient = null;
                foreach (Soldier s in Soldiers)
                {
                    if (!s.Alive || s.Side != owner.Side || s.Riding >= 0 || s.Health >= 75.0
                        || (patient != null && s.Health >= patient.Health)
                        || DistanceSquared(s.X, s.Y, owner.AidX, owner.AidY) > 9.0
                        || !World.LineOfSight(s.X, s.Y, owner.AidX, owner.AidY)) continue;
                    patient = s;
                }
                if (patient == null) continue;
                patient.Health = System.Math.Min(75.0, patient.Health + 20.0);
                owner.AidCharges--;
                Events.Add(new GameEvent(Tick, GameEvent.Bandaged, patient.Id, owner.Id, patient.X, patient.Y));
            }
        }

        private static double DistanceSquared(double x, double y, double otherX, double otherY)
        {
            double dx = x - otherX, dy = y - otherY;
            return dx * dx + dy * dy;
        }
    }
}
