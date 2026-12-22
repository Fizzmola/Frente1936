using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P1 · reaparición. Vídeo de la Ofensiva, 40-50 s: el despliegue automático «con tus preferencias»
    /// metía al jugador en el único Apoyo de su escuadra, casi sin salud, y caía 4 s después.
    /// </summary>
    public sealed class RespawnTests
    {
        private const int Support = 1;

        private static Simulation Vega()
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText("Scenarios/pueblo_de_la_vega_ofensiva.scenario"), rel => File.ReadAllText(Path.Combine("Scenarios", rel)));
            Assert.Equal("", r.Error);
            return r.Scenario.Start();
        }

        /// <summary>El jugador cae y, tras la espera, el asiento elige solo con sus preferencias.</summary>
        private static Soldier RespawnAfterDeath(Simulation sim, PlayerSeat seat)
        {
            seat.RespawnDelay = 5 * Simulation.TicksPerSecond;
            // Se entra con un fusilero cualquiera que no es candidato, y cae.
            Soldier me = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0 && s.SquadIndex != seat.WantedSquad);
            Assert.True(seat.Take(sim, me.Id));
            me.Alive = false;
            seat.Update(sim);
            Assert.Equal(-1, seat.SoldierId);
            sim.Tick = seat.WaitingUntil;
            seat.Update(sim);
            Assert.True(seat.SoldierId >= 0);
            return sim.Soldiers[seat.SoldierId];
        }

        private static PlayerSeat SupportOfSquad(int squad)
        {
            return new PlayerSeat(7, 0) { WantedSquad = squad, WantedKind = Support, ClassFirst = true, WantedLeader = false };
        }

        [Fact]
        public void AutomaticRespawnSkipsTheOnlyMatchingSoldierWhenHeIsDying()
        {
            Simulation sim = Vega();
            Soldier[] squad = sim.Soldiers.Where(s => s.Side == 0 && s.SquadIndex == 3).ToArray();
            Soldier[] supports = squad.Where(s => s.Kind == Support).ToArray();
            // Se muere el que entra primero; el que queda en la escuadra es el Apoyo malherido.
            Soldier first = squad.First(s => s.Kind != Support);
            Soldier dying = Assert.Single(supports);
            dying.Health = 8.0;
            PlayerSeat seat = new PlayerSeat(7, 0) { WantedSquad = 3, WantedKind = first.Kind, ClassFirst = true };
            seat.RespawnDelay = 5 * Simulation.TicksPerSecond;
            Assert.True(seat.Take(sim, first.Id));
            seat.WantedKind = Support;
            first.Alive = false;
            seat.Update(sim);
            sim.Tick = seat.WaitingUntil;
            seat.Update(sim);
            Soldier chosen = sim.Soldiers[seat.SoldierId];
            Assert.NotEqual(dying.Id, chosen.Id);
            Assert.True(chosen.Health >= PlayerSeat.CriticalHealth, "salud " + chosen.Health);
            // Entre los que sí cumplen las mismas preferencias (Apoyo de otra escuadra), el más sano.
            Assert.Equal(Support, chosen.Kind);
        }

        [Fact]
        public void AmongSoldiersWithTheSamePreferencesTheHealthiestIsChosen()
        {
            Simulation sim = Vega();
            Soldier[] supports = sim.Soldiers.Where(s => s.Side == 0 && s.Kind == Support && s.SquadIndex != 0).ToArray();
            Assert.True(supports.Length >= 2);
            foreach (Soldier s in sim.Soldiers.Where(s => s.Side == 0 && s.SquadIndex == 0 && s.Kind == Support)) s.Alive = false;
            supports[0].Health = 60.0;
            supports[1].Health = 90.0;
            foreach (Soldier s in supports.Skip(2)) s.Health = 40.0;
            Soldier chosen = RespawnAfterDeath(sim, new PlayerSeat(7, 0) { WantedSquad = 0, WantedKind = Support, ClassFirst = true });
            Assert.Equal(supports[1].Id, chosen.Id);
        }

        [Fact]
        public void IfEveryoneIsDyingTheSeatStillTakesSomebody()
        {
            Simulation sim = Vega();
            foreach (Soldier s in sim.Soldiers.Where(s => s.Side == 0)) s.Health = 5.0;
            Soldier chosen = RespawnAfterDeath(sim, SupportOfSquad(2));
            Assert.True(chosen.Alive);
            Assert.Equal(Support, chosen.Kind);
            Assert.Equal(2, chosen.SquadIndex);
        }

        [Fact]
        public void AHealthyMatchStillWinsOverAHealthierStranger()
        {
            Simulation sim = Vega();
            Soldier mine = sim.Soldiers.First(s => s.Side == 0 && s.SquadIndex == 1 && s.Kind == Support);
            mine.Health = 50.0;
            Soldier chosen = RespawnAfterDeath(sim, SupportOfSquad(1));
            Assert.Equal(mine.Id, chosen.Id);
        }
    }
}
