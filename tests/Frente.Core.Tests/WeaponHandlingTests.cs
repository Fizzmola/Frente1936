using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>F03-036: cada arma tiene su manejo; las armas sin perfil conservan la regla anterior.</summary>
    public sealed class WeaponHandlingTests
    {
        [Fact]
        public void WeaponsWithoutProfileKeepThePreviousRules()
        {
            Weapon burst = new Weapon("Ráfaga de escenario", 20, 80, 8, 0.04, 40.0, 90.0, 150.0);
            Weapon bolt = new Weapon("Cerrojo de escenario", 5, 60, 30, 0.012, 40.0, 90.0, 150.0);
            Assert.Equal(0.9, burst.KeepAfterShot());
            Assert.Equal(0.4, bolt.KeepAfterShot());
            Assert.Equal(0.08, bolt.SteadyGain);
            Assert.Equal(1.0, burst.DamageScale(500.0));
            Assert.Equal(0.0, bolt.KickRecover);
        }

        [Fact]
        public void SubmachineGunAndPistolLoseDamageWithDistance()
        {
            Arsenal arsenal = new Arsenal();
            Weapon smg = arsenal.Get(0, Arsenal.Assault);
            Assert.Equal(1.0, smg.DamageScale(25.0));
            Assert.Equal(0.85, smg.DamageScale(42.5), 6);
            Assert.Equal(0.7, smg.DamageScale(60.0));
            Assert.Equal(0.7, smg.DamageScale(120.0));
            Weapon pistol = arsenal.GetSidearm(0, Arsenal.Medic);
            Assert.True(pistol.DamageScale(40.0) < 0.6);
            // Los cerrojos no pierden fuerza dentro del alcance del juego.
            Assert.Equal(1.0, arsenal.Get(0, 0).DamageScale(150.0));
            Assert.Equal(1.0, arsenal.Get(0, Arsenal.Sniper).DamageScale(185.0));
            // A 60 m, el subfusil necesita más impactos que de cerca para tumbar a un soldado de 100.
            Assert.True(100.0 / (smg.DamageMax * smg.DamageScale(60.0)) > 100.0 / smg.DamageMax + 1.0);
        }

        [Fact]
        public void EachFamilyHasItsOwnKickAndRecovery()
        {
            Arsenal arsenal = new Arsenal();
            for (int side = 0; side < 2; side++)
            {
                Weapon rifle = arsenal.Get(side, 0);
                Weapon support = arsenal.Get(side, 1);
                Weapon smg = arsenal.Get(side, Arsenal.Assault);
                Weapon carbine = arsenal.Get(side, Arsenal.Medic);
                Weapon scoped = arsenal.Get(side, Arsenal.Sniper);
                // El cerrojo patea más por disparo; la ráfaga, menos pero sin dejar de subir.
                Assert.True(rifle.KickUp > 3.0 * smg.KickUp);
                Assert.True(carbine.KickUp > rifle.KickUp, "la carabina corta patea más que el fusil");
                Assert.True(support.KickUp > smg.KickUp);
                // Tras el disparo, el cerrojo pierde casi toda la estabilidad; las automáticas, poca.
                Assert.True(smg.KeepAfterShot() > rifle.KeepAfterShot());
                Assert.True(support.KeepAfterShot() > rifle.KeepAfterShot());
                Assert.True(scoped.KeepAfterShot() <= rifle.KeepAfterShot());
                // Las ráfagas abren más que antes (0,9): disparar sin parar se paga.
                Assert.True(smg.KeepAfterShot() < 0.9 && support.KeepAfterShot() < 0.9);
                // El subfusil se recupera más rápido que el fusil ametrallador y que el visor.
                Assert.True(smg.SteadyGain > support.SteadyGain && smg.SteadyGain > scoped.SteadyGain);
                foreach (Weapon w in new[] { rifle, support, smg, carbine, scoped, arsenal.GetSidearm(side, Arsenal.Medic) })
                {
                    Assert.InRange(w.KickRecover, 0.0, 1.0);
                    Assert.InRange(w.KeepAfterShot(), 0.0, 1.0);
                    Assert.True(w.SteadyGain > 0.0);
                }
            }
        }

        [Fact]
        public void BurstsOpenTheSpreadMoreThanSingleShots()
        {
            Arsenal arsenal = new Arsenal();
            Weapon smg = arsenal.Get(0, Arsenal.Assault);
            // Estabilidad tras cinco disparos seguidos desde pleno apuntado, sin recuperar entre medias.
            double steady = 1.0;
            for (int shot = 0; shot < 5; shot++) steady *= smg.KeepAfterShot();
            double before = 1.0;
            for (int shot = 0; shot < 5; shot++) before *= 0.9;
            Assert.True(steady < before, "la ráfaga debe abrir más que con la regla anterior");
            // Y en un segundo apuntando (20 ticks) vuelve a estar casi entera.
            double recovered = steady;
            for (int tick = 0; tick < Simulation.TicksPerSecond; tick++) recovered = System.Math.Min(1.0, recovered + smg.SteadyGain);
            Assert.Equal(1.0, recovered);
        }
    }
}
