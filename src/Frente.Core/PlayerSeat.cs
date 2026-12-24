namespace Frente.Core
{
    /// <summary>
    /// La plaza de un jugador: a qué soldado controla y cómo pasa a otro vivo de su bando.
    /// No depende del motor, así que el cambio de soldado se prueba sin gráficos.
    /// </summary>
    public sealed class PlayerSeat
    {
        public readonly int ControllerId;
        public readonly int Side;
        /// <summary>-1 cuando observa o espera a que alguien esté disponible.</summary>
        public int SoldierId = -1;
        /// <summary>Último soldado controlado, para volver con su escuadra.</summary>
        private int lastId = -1;
        private bool wantsSoldier;
        /// <summary>Escuadra y clase preferidas; -1 si da igual.</summary>
        public int WantedSquad = -1;
        public int WantedKind = -1;
        /// <summary>La clase pedida pesa más que la escuadra y la función. El despliegue lo activa al
        /// elegir clase: el Ingeniero y el Francotirador son plazas únicas y se perdían frente a
        /// cualquier puesto de la escuadra anterior.</summary>
        public bool ClassFirst;
        /// <summary>Jefe, fila o indistinto si no se ha indicado.</summary>
        public bool? WantedLeader;
        /// <summary>Pasos de espera tras caer, para entender qué ha pasado y poder elegir.</summary>
        public int RespawnDelay;
        /// <summary>Paso en que tomará otro soldado; 0 si no está esperando.</summary>
        public int WaitingUntil;
        /// <summary>P1 · reaparición: por debajo de esta salud, el despliegue automático no entra en el soldado si hay otro.</summary>
        public const double CriticalHealth = 30.0;

        public PlayerSeat(int controllerId, int side)
        {
            ControllerId = controllerId;
            Side = side;
        }

        public bool Enter(Simulation sim)
        {
            wantsSoldier = true;
            WaitingUntil = 0;
            return SoldierId >= 0 || TakeBest(sim, -1);
        }

        public bool Take(Simulation sim, int soldierId)
        {
            if (soldierId < 0 || soldierId >= sim.Soldiers.Length) return false;
            if (sim.Soldiers[soldierId].Side != Side || !sim.AssignController(soldierId, ControllerId)) return false;
            SoldierId = soldierId;
            WaitingUntil = 0;
            lastId = soldierId;
            wantsSoldier = true;
            return true;
        }

        /// <summary>Siguiente soldado vivo: primero la misma escuadra y después el resto.</summary>
        public bool Next(Simulation sim)
        {
            return TakeBest(sim, SoldierId);
        }

        /// <summary>Tras caer, entrar ya en otro soldado vivo en vez de agotar la espera; un segundo como mínimo.</summary>
        public bool Hurry(Simulation sim)
        {
            if (SoldierId >= 0 || !wantsSoldier || WaitingUntil <= 0 || sim.Finished) return false;
            if (sim.Tick < WaitingUntil - RespawnDelay + Simulation.TicksPerSecond) return false;
            return TakeBest(sim, -1, true);
        }

        public void Leave(Simulation sim)
        {
            wantsSoldier = false;
            if (SoldierId >= 0 && sim.Soldiers[SoldierId].ControllerId == ControllerId) sim.AssignController(SoldierId, Soldier.AiController);
            SoldierId = -1;
        }

        /// <summary>Llamar tras cada paso: si el soldado cayó, pasa a otro vivo.</summary>
        public void Update(Simulation sim)
        {
            if (SoldierId >= 0 && (!sim.Soldiers[SoldierId].Alive || sim.Soldiers[SoldierId].ControllerId != ControllerId))
            {
                SoldierId = -1;
                WaitingUntil = sim.Tick + RespawnDelay;
            }
            if (SoldierId < 0 && wantsSoldier && !sim.Finished && sim.Tick >= WaitingUntil)
                TakeBest(sim, -1, WaitingUntil > 0);
        }

        private bool TakeBest(Simulation sim, int current, bool preferHealth = false)
        {
            int count = sim.Soldiers.Length;
            int start = current >= 0 ? current : lastId;
            int squad = lastId >= 0 ? sim.Soldiers[lastId].SquadIndex : 0;
            if (WantedSquad >= 0) squad = WantedSquad;
            // La función tiene prioridad al entrar o reaparecer. Tab recorre también la otra función.
            bool? leader = current < 0 ? WantedLeader : null;
            int selected = -1;
            int bestRank = int.MaxValue;
            for (int i = 1; i <= count; i++)
            {
                Soldier s = sim.Soldiers[(start + i + count) % count];
                if (s.Side != Side || !s.Alive || s.Id == current) continue;
                if (s.ControllerId != Soldier.AiController && s.ControllerId != ControllerId) continue;
                int rank;
                if (ClassFirst)
                {
                    rank = s.SquadIndex == squad ? 0 : 1;
                    if (leader.HasValue && leader.Value != (s.Role == Role.Leader)) rank += 2;
                    if (WantedKind >= 0 && s.Kind != WantedKind) rank += 4;
                }
                else
                {
                    rank = s.SquadIndex == squad ? 0 : 2;
                    if (WantedKind >= 0 && s.Kind != WantedKind) rank++;
                    if (leader.HasValue && leader.Value != (s.Role == Role.Leader)) rank += 4;
                }
                // P1 · reaparición: el despliegue automático no mete al jugador en alguien a punto de caer si hay
                // otro. Las preferencias se comparan igual; el malherido solo se elige cuando no queda nadie más.
                if (preferHealth && s.Health < CriticalHealth) rank += 8;
                if (rank > bestRank) continue;
                if (rank == bestRank && (!preferHealth || s.Health <= sim.Soldiers[selected].Health)) continue;
                selected = s.Id;
                bestRank = rank;
                if (rank == 0 && (!preferHealth || s.Health >= 100.0)) break;
            }
            return selected >= 0 && Take(sim, selected);
        }
    }
}
