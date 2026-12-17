using System.IO;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-031: lectura común del mapa táctico y órdenes dadas desde el mapa.</summary>
    public sealed class TacticalPictureTests
    {
        private static Simulation Village(long seed)
        {
            ScenarioResult r = Scenario.Read(File.ReadAllText("Scenarios/village_32.scenario"));
            Assert.Equal("", r.Error);
            r.Scenario.Config.Seed = seed;
            return r.Scenario.Start();
        }

        [Fact]
        public void NegativeControlBelongsToSideZero()
        {
            Sector s = new Sector("A", 10.0, 10.0, 8.0) { Control = -1.0, Owner = 0 };
            Assert.Equal(0, TacticalPicture.Leaning(s));
            Assert.Equal(SectorView.Own, TacticalPicture.SectorFor(s, 0));
            Assert.Equal(SectorView.Enemy, TacticalPicture.SectorFor(s, 1));
            s.Control = 0.4;
            s.Owner = -1;
            Assert.Equal(1, TacticalPicture.Leaning(s));
            Assert.Equal(SectorView.Neutral, TacticalPicture.SectorFor(s, 1));
            s.Active = false;
            Assert.Equal(SectorView.Inactive, TacticalPicture.SectorFor(s, 0));
        }

        [Fact]
        public void SectorAtFindsActiveSectorsOnly()
        {
            MatchConfig c = MatchConfig.Battle32(5);
            Simulation sim = new Simulation(TestField.Create(), c, c.Conquest());
            World w = sim.World;
            for (int i = 0; i < w.Sectors.Length; i++)
            {
                Assert.Equal(i, TacticalPicture.SectorAt(w, w.Sectors[i].X + 1.0, w.Sectors[i].Y - 1.0));
            }
            Assert.Equal(-1, TacticalPicture.SectorAt(w, -50.0, -50.0));
            w.Sectors[1].Active = false;
            Assert.Equal(-1, TacticalPicture.SectorAt(w, w.Sectors[1].X, w.Sectors[1].Y));
        }

        [Fact]
        public void MapOrderUsesTheSameContractAsTheLookOrder()
        {
            MatchConfig c = MatchConfig.Battle32(5);
            Simulation byMap = new Simulation(TestField.Create(), c, c.Conquest());
            Simulation byLook = new Simulation(TestField.Create(), c, c.Conquest());
            Squad squad = byMap.Squads[2];
            Assert.True(byMap.AssignController(squad.LeaderId, 1));
            Assert.True(byLook.AssignController(squad.LeaderId, 1));
            Assert.StartsWith("Plan: ", TacticalPicture.OrderText(byMap, squad));

            // El clic cae dentro del sector 2: el mapa da el mismo índice que la mirada y el mismo resultado.
            Sector target = byMap.World.Sectors[2];
            int picked = TacticalPicture.SectorAt(byMap.World, target.X + 2.0, target.Y + 2.0);
            Assert.Equal(2, picked);
            Assert.Equal("", byMap.OrderSquad(1, squad.LeaderId, Simulation.OrderSector, picked));
            Assert.Equal("", byLook.OrderSquad(1, squad.LeaderId, Simulation.OrderSector, 2));
            Assert.Equal("Orden: sector " + target.Name + " (90 s)", TacticalPicture.OrderText(byMap, squad));
            for (int i = 0; i < 200; i++)
            {
                byMap.Step();
                byLook.Step();
            }
            Assert.Equal(byLook.Checksum(), byMap.Checksum());
            Assert.Equal(2, squad.SectorIndex);

            // «Conmigo» y la vuelta al plan también se leen en el mapa.
            Assert.Equal("", byMap.OrderSquad(1, squad.LeaderId, Simulation.OrderFollow, -1));
            Assert.Equal("Orden: conmigo (90 s)", TacticalPicture.OrderText(byMap, squad));
            Assert.Equal("", byMap.OrderSquad(1, squad.LeaderId, Simulation.OrderCancel, -1));
            Assert.False(TacticalPicture.PlayerOrder(byMap, squad));

            // Un sector fuera de juego no se elige con el clic y, si se pide, se rechaza con el mismo motivo.
            byMap.World.Sectors[1].Active = false;
            Assert.Equal(-1, TacticalPicture.SectorAt(byMap.World, byMap.World.Sectors[1].X, byMap.World.Sectors[1].Y));
            Assert.Equal("ese sector no se disputa ahora", byMap.OrderSquad(1, squad.LeaderId, Simulation.OrderSector, 1));
            Assert.Equal("no hay ningún objetivo ahí", byMap.OrderSquad(1, squad.LeaderId, Simulation.OrderSector, -1));
        }

        [Fact]
        public void PassagesAndContestedSectorsAreRead()
        {
            Simulation sim = Village(7);
            Barricade b = sim.World.Barricades[0];
            Assert.Equal(PassageView.Closed, TacticalPicture.Passage(b));
            sim.World.SetOpen(b, true);
            b.Health = 0.0;
            Assert.Equal(PassageView.Open, TacticalPicture.Passage(b));

            Sector s = sim.World.Sectors[0];
            s.Control = 0.0;
            Assert.False(TacticalPicture.Contested(sim, s));
            Soldier a = null;
            Soldier e = null;
            foreach (Soldier x in sim.Soldiers)
            {
                if (a == null && x.Side == 0 && x.Riding < 0) a = x;
                if (e == null && x.Side == 1 && x.Riding < 0) e = x;
            }
            a.X = s.X;
            a.Y = s.Y;
            Assert.False(TacticalPicture.Contested(sim, s));
            e.X = s.X + 1.0;
            e.Y = s.Y;
            Assert.True(TacticalPicture.Contested(sim, s));
            e.X = -100.0;
            s.Control = -0.5;
            Assert.True(TacticalPicture.Contested(sim, s));
        }
    }
}
