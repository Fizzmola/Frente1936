using System;
using System.IO;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>
    /// P1-04 · mira con altura. El jugador manda la pendiente de su mira (metros que sube por metro
    /// que avanza). Un disparo que pasa por encima o por debajo del cuerpo no acierta, aunque el
    /// rumbo sea el del blanco. Sin pendiente (bots, versiones antiguas) todo sigue como antes.
    /// </summary>
    public sealed class AimHeightTests
    {
        private const int Controller = 7;
        private const double Distance = 50.0;
        private static readonly long[] Seeds = { 1936, 1937, 1938 };

        private static Scenario Load(string file)
        {
            ScenarioResult result = Scenario.Read(File.ReadAllText("Scenarios/" + file), relative => File.ReadAllText(Path.Combine("Scenarios", relative)));
            Assert.Equal("", result.Error);
            return result.Scenario;
        }

        private sealed class Shot
        {
            public bool Fired;
            public bool Hit;
            public long Checksum;
        }

        /// <summary>
        /// Campo de entrenamiento con semilla fija: tirador humano de pie a 50 m de un blanco, el resto
        /// de soldados lejos y fuera de alcance, 30 pasos apuntando quieto y un disparo.
        /// </summary>
        private static Shot Fire(long seed, double? slope, bool targetCrouched = false)
        {
            Scenario scenario = Load("training.scenario");
            scenario.Config.Seed = seed;
            scenario.Config.HumanSide = 0;
            Simulation sim = scenario.Start();
            Soldier me = sim.Soldiers.First(s => s.Side == 0);
            Soldier target = sim.Soldiers.First(s => s.Side == 1);
            PlayerSeat seat = new PlayerSeat(Controller, 0);
            Assert.True(seat.Take(sim, me.Id));
            int[] parked = new int[2];
            foreach (Soldier s in sim.Soldiers.Where(s => s != me && s != target))
            {
                int n = parked[s.Side]++;
                s.X = s.Side == 0 ? 2.0 + (n % 8) * 0.9 : 255.0 - (n % 8) * 0.9;
                s.Y = s.Side == 0 ? 116.0 - (n / 8) * 0.9 : 3.0 + (n / 8) * 0.9;
            }
            Intent wanted = new Intent { LookX = 1.0, LookY = 0.0, Aim = true };
            if (slope.HasValue)
            {
                wanted.HasAimSlope = true;
                wanted.AimSlope = slope.Value;
            }
            Shot shot = new Shot();
            for (int t = 0; t < 70 && !shot.Fired; t++)
            {
                me.X = 60.0; me.Y = 60.0;
                target.X = 60.0 + Distance; target.Y = 60.0;
                target.Crouched = targetCrouched;
                wanted.Fire = t >= 30;
                sim.Events.Clear();
                Assert.True(sim.Submit(Controller, me.Id, wanted));
                int last = me.LastShotTick;
                sim.Step();
                if (me.LastShotTick == last) continue;
                shot.Fired = true;
                shot.Hit = sim.Events.Any(e => e.Type == GameEvent.Hit && e.B == me.Id && e.A == target.Id);
            }
            shot.Checksum = sim.Checksum();
            Assert.True(shot.Fired, "el tirador no llegó a disparar");
            return shot;
        }

        /// <summary>Pendiente desde los ojos de un soldado de pie hasta una altura del blanco, en terreno llano.</summary>
        private static double SlopeTo(double heightOnTarget)
        {
            return (heightOnTarget - Simulation.EyeHeight(false, false)) / Distance;
        }

        [Fact]
        public void ShootingIntoTheAirAlongTheTargetBearingNeverHits()
        {
            double up30 = Math.Tan(30.0 * Math.PI / 180.0);
            foreach (long seed in Seeds) Assert.False(Fire(seed, up30).Hit, "semilla " + seed + ": el tiro a +30° acertó");
        }

        [Fact]
        public void AimingAtTheChestGivesTheSameBattleAsTheOldFlatAim()
        {
            // Con la mira sobre el cuerpo, la altura no cambia nada: mismo resultado y misma partida.
            foreach (long seed in Seeds)
            {
                Shot flat = Fire(seed, null);
                Shot chest = Fire(seed, SlopeTo(1.3));
                Assert.Equal(flat.Hit, chest.Hit);
                Assert.Equal(flat.Checksum, chest.Checksum);
            }
        }

        [Theory]
        [InlineData(1.65)] // cabeza
        [InlineData(0.15)] // pies
        public void HeadAndFeetStillCount(double height)
        {
            foreach (long seed in Seeds) Assert.Equal(Fire(seed, null).Hit, Fire(seed, SlopeTo(height)).Hit);
        }

        [Theory]
        [InlineData(2.4)]  // 0,6 m por encima de la cabeza
        [InlineData(-0.6)] // al suelo antes del blanco
        public void AboveTheHeadOrIntoTheGroundMisses(double height)
        {
            foreach (long seed in Seeds) Assert.False(Fire(seed, SlopeTo(height)).Hit, "semilla " + seed + " a " + height + " m");
        }

        [Fact]
        public void ACrouchedTargetIsLowerThanAStandingOne()
        {
            // A 1,5 m se acierta de pie y se pasa por encima del blanco agachado.
            double slope = SlopeTo(1.5);
            Assert.Contains(Seeds, seed => Fire(seed, slope).Hit);
            foreach (long seed in Seeds) Assert.False(Fire(seed, slope, targetCrouched: true).Hit, "semilla " + seed);
        }

        [Fact]
        public void TheSlopeTravelsWithTheIntent()
        {
            Intent sent = new Intent { HasAimSlope = true, AimSlope = -0.125 };
            StateCodec writer = new StateCodec();
            sent.Sync(writer);
            Intent read = new Intent();
            read.Sync(new StateCodec(writer.Text()));
            Assert.True(read.HasAimSlope);
            Assert.Equal(-0.125, read.AimSlope);
        }
    }
}
