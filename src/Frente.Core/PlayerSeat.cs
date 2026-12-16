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
        /// <summary>Pasos de espera tras caer, para entender qué ha pasado y poder elegir.</summary>
        public int RespawnDelay;
        /// <summary>Paso en que tomará otro soldado; 0 si no está esperando.</summary>
        public int WaitingUntil;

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
            if (SoldierId < 0 && wantsSoldier && !sim.Finished && sim.Tick >= WaitingUntil) TakeBest(sim, -1);
        }

        private bool TakeBest(Simulation sim, int current)
        {
            int count = sim.Soldiers.Length;
            int start = current >= 0 ? current : lastId;
            int squad = lastId >= 0 ? sim.Soldiers[lastId].SquadIndex : 0;
            if (WantedSquad >= 0) squad = WantedSquad;
            // Primero clase y escuadra; después escuadra; después clase; por último, cualquiera.
            for (int pass = 0; pass < 4; pass++)
            {
                for (int i = 1; i <= count; i++)
                {
                    Soldier s = sim.Soldiers[(start + i + count) % count];
                    if (s.Side != Side || !s.Alive || s.Id == current) continue;
                    if (pass < 2 && s.SquadIndex != squad) continue;
                    if (pass % 2 == 0 && WantedKind >= 0 && s.Kind != WantedKind) continue;
                    if (Take(sim, s.Id)) return true;
                }
            }
            return false;
        }
    }
}
