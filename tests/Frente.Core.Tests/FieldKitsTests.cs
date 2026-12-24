using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    public sealed class FieldKitsTests
    {
        private static Scenario Vega()
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/pueblo_de_la_vega.scenario"), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            // Aquí se prueban las curas con las escuadras de siempre; la de armas pesadas tiene sus pruebas.
            result.Scenario.Config.HeavySquad = false;
            return result.Scenario;
        }

        [Fact]
        public void VegaKeepsRiflemenCommonAndSpecialistsInTheirOwnSlots()
        {
            Scenario vega = Vega();
            ScenarioResult roundTrip = Scenario.Read(Scenario.Write(vega));
            Assert.Equal("", roundTrip.Error);
            Assert.Equal(vega.Landmarks.Select(l => l.Name), roundTrip.Scenario.Landmarks.Select(l => l.Name));
            Simulation sim = roundTrip.Scenario.Start();
            Soldier[] side = sim.Soldiers.Where(s => s.Side == 0).ToArray();
            Assert.Equal(18, side.Count(s => s.Kind == 0));
            Assert.Equal(4, side.Count(s => s.Kind == Arsenal.Officer && s.Role == Role.Leader));
            Assert.Equal(2, side.Count(s => s.Kind == Arsenal.Medic));
            Assert.Single(side, s => s.Kind == Arsenal.Engineer && s.Grenades == 1);
            Assert.Single(side, s => s.Kind == Arsenal.Sniper);
            Assert.All(side, s => Assert.True(s.HasSidearm));
        }

        /// <summary>Revisión 5: la Vega rehecha no es simétrica y cada referencia cae en el centro de su edificio.</summary>
        [Fact]
        public void RebuiltVegaIsNotMirroredAndLandmarksSitOnTheirBuildings()
        {
            Scenario vega = Vega();
            Assert.False(vega.Mirror);
            World world = vega.CreateWorld();
            Assert.Equal(2, world.Vehicles.Length);
            foreach (var landmark in vega.Landmarks)
            {
                bool onHouse = world.Houses.Any(h => (h.X0 + h.X1) / 2.0 == landmark.X && (h.Y0 + h.Y1) / 2.0 == landmark.Y);
                bool onBlock = vega.Pieces.Any(o => o.Tall && (o.X0 + o.X1) / 2.0 == landmark.X && (o.Y0 + o.Y1) / 2.0 == landmark.Y);
                Assert.True(onHouse || onBlock, landmark.Name);
            }
            Assert.Contains(world.Breakables, b => b.State == Breakable.Partial);
            Assert.Contains(world.Breakables, b => b.State == Breakable.Destroyed);
            Assert.True(world.Houses.Length >= 18, "casas: " + world.Houses.Length);
        }

        [Fact]
        public void MedicDeploysOneCrateAndRevivesOnceWithoutSpendingReinforcements()
        {
            Scenario scenario = Vega();
            Simulation sim = scenario.Start();
            Soldier medic = sim.Soldiers.First(s => s.Side == 0 && s.IsMedic);
            Soldier patient = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Assert.True(sim.AssignController(medic.Id, 1));
            Assert.True(sim.AssignController(patient.Id, 2));
            medic.X = 18;
            medic.Y = 20;
            patient.X = 19;
            patient.Y = 20;
            patient.Health = 52.0;
            Assert.True(sim.Submit(1, medic.Id, new Intent { Throw = true }));
            sim.Step();
            Assert.Equal(72.0, patient.Health);
            Assert.Equal(2, medic.AidCharges);
            Assert.False(sim.CanPlaceAid(medic));

            // Se aparta la caja del punto de reanimación para probar el resultado sin curación adicional.
            medic.X = 32;
            patient.X = 33;
            patient.Alive = false;
            patient.Health = 0.0;
            patient.DownedAt = sim.Tick;
            patient.RespawnTick = sim.Tick + 8 * Simulation.TicksPerSecond;
            int reinforcements = sim.Reinforcements[0];
            for (int i = 0; i < Simulation.ReviveDuration; i++)
            {
                Assert.True(sim.Submit(1, medic.Id, new Intent { Revive = true }));
                sim.Step();
            }
            Assert.True(patient.Alive);
            Assert.True(patient.HasBeenRevived);
            Assert.True(medic.UsedRevival);
            Assert.Equal(Soldier.SyringesPerLife - 1, medic.Syringes);
            Assert.Equal(45.0, patient.Health);
            Assert.Equal(reinforcements, sim.Reinforcements[0]);
            LoadResult loaded = SaveGame.Load(SaveGame.Save(scenario, sim));
            Assert.Equal("", loaded.Error);
            Assert.True(loaded.Sim.Soldiers[medic.Id].UsedRevival);
            Assert.Equal(2, loaded.Sim.Soldiers[medic.Id].AidCharges);
        }

        /// <summary>Un caído de un tiro en la cabeza no se puede reanimar; el resto sí, mientras queden jeringuillas.</summary>
        [Fact]
        public void HeadshotCannotBeRevivedAndSyringesRunOut()
        {
            Scenario scenario = Vega();
            Simulation sim = scenario.Start();
            Soldier medic = sim.Soldiers.First(s => s.Side == 0 && s.IsMedic);
            Soldier enemy = sim.Soldiers.First(s => s.Side == 1);
            Soldier[] fallen = sim.Soldiers.Where(s => s.Side == 0 && s.Kind == 0).Take(4).ToArray();
            Assert.True(sim.AssignController(medic.Id, 1));
            Assert.Equal(Soldier.SyringesPerLife, medic.Syringes);
            medic.X = 32;
            medic.Y = 20;
            for (int k = 0; k < fallen.Length; k++)
            {
                Soldier p = fallen[k];
                p.X = 33;
                p.Y = 20;
                p.PendingDamage = 500.0;
                p.PendingFrom = enemy.Id;
                p.PendingHead = k == 0;
                sim.Step();
                Assert.False(p.Alive);
                if (k == 0)
                {
                    Assert.Equal(-1, p.DownedAt);
                    Assert.Null(sim.RevivalPatient(medic));
                    p.X = 60;
                    continue;
                }
                Assert.True(p.DownedAt >= 0);
                for (int i = 0; i < Simulation.ReviveDuration; i++)
                {
                    Assert.True(sim.Submit(1, medic.Id, new Intent { Revive = true }));
                    sim.Step();
                }
                Assert.True(p.Alive, "reanimado " + k);
                p.X = 70 + k;
            }
            Assert.Equal(0, medic.Syringes);
            Soldier last = sim.Soldiers.Where(s => s.Side == 0 && s.Kind == 0).Skip(4).First();
            last.X = 33;
            last.Y = 20;
            last.PendingDamage = 500.0;
            last.PendingFrom = enemy.Id;
            sim.Step();
            Assert.True(last.DownedAt >= 0);
            Assert.Null(sim.RevivalPatient(medic));
        }

        /// <summary>Cada cura gasta una venda; sin vendas no se cura, y una caja de munición repone una.</summary>
        [Fact]
        public void BandagesRunOutAndAnAmmoBoxRefillsThem()
        {
            Scenario scenario = Vega();
            Simulation sim = scenario.Start();
            Soldier rifle = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0);
            Assert.True(sim.AssignController(rifle.Id, 1));
            Assert.Equal(Soldier.BandagesPerLife, rifle.Bandages);
            rifle.X = 32;
            rifle.Y = 20;
            for (int n = 0; n < Soldier.BandagesPerLife; n++)
            {
                rifle.Health = 40.0;
                for (int i = 0; i <= Soldier.BandageDuration; i++)
                {
                    sim.Submit(1, rifle.Id, new Intent { Bandage = true });
                    sim.Step();
                }
                Assert.Equal(Soldier.BandageRecovery, rifle.Health);
            }
            Assert.Equal(0, rifle.Bandages);
            rifle.Health = 40.0;
            Assert.False(rifle.CanBandage);
            Assert.Null(sim.Patient(rifle));
            rifle.Reserve = rifle.MaxReserve;
            Assert.True(Simulation.WantsSupplies(rifle));
        }

        [Fact]
        public void SniperCanHitAtRangeImmediatelyAfterTurning()
        {
            const string text = "version 1\nname Campo\nsize 220 70\nsector A 150 35 12\n"
                + "force 0 1 5\nforce 1 1 5\nsquad sniper\nmode conquest\n";
            ScenarioResult read = Scenario.Read(text);
            Assert.Equal("", read.Error);
            Simulation sim = read.Scenario.Start();
            Soldier sniper = sim.Soldiers[0];
            Soldier target = sim.Soldiers[1];
            Assert.True(sim.AssignController(sniper.Id, 1));
            Assert.True(sim.AssignController(target.Id, 2));
            sniper.X = 20; sniper.Y = 24;
            target.X = 176; target.Y = 24;
            sniper.LookX = -1; sniper.LookY = 0;
            sniper.Steady = 1.0;
            Assert.True(sim.Submit(1, sniper.Id, new Intent { LookX = 1, Aim = true, Fire = true }));
            sim.Step();
            Assert.Contains(sim.Events, e => e.Type == GameEvent.Hit && e.A == target.Id && e.B == sniper.Id);
            Assert.InRange(target.Health, 1.0, 60.0);
        }
    }
}
