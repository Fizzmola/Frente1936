using System.Collections.Generic;
using System.Linq;
using Frente.Core;
using Xunit;

namespace Frente.Core.Tests
{
    /// <summary>Red de seguridad del equilibrio (RX-022): cifras de juego que nunca deben ser absurdas.</summary>
    public sealed class WeaponBalanceTests
    {
        private static IEnumerable<Weapon> All()
        {
            Arsenal arsenal = new Arsenal();
            for (int side = 0; side < 2; side++)
                for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
                {
                    HashSet<Weapon> seen = new HashSet<Weapon>();
                    for (int variant = 0; variant < 30; variant++)
                    {
                        Weapon w = arsenal.Long(side, kind, variant);
                        if (w != null && seen.Add(w)) yield return w;
                    }
                    Weapon pistol = arsenal.GetSidearm(side, kind);
                    if (pistol != null) yield return pistol;
                }
        }

        [Fact]
        public void EveryWeaponHasUsableNumbers()
        {
            Assert.True(All().Count() > 20);
            Assert.All(All(), w =>
            {
                Assert.True(w.Rounds > 0 && w.ReloadTicks > 0 && w.IntervalTicks > 0 && w.Pellets > 0, w.Name);
                Assert.True(w.DamageMin >= 0.0 && w.DamageMax >= w.DamageMin, w.Name);
                Assert.True(w.Spread >= 0.0 && w.Range > 0.0, w.Name);
                Assert.InRange(w.KeepAfterShot(), 0.0, 1.0);
                Assert.InRange(w.KickRecover, 0.0, 1.0);
                Assert.True(w.SteadyGain > 0.0, w.Name);
            });
        }

        [Fact]
        public void DamageNeverGrowsWithDistance()
        {
            Assert.All(All(), w =>
            {
                double before = w.DamageScale(0.0);
                Assert.Equal(1.0, before);
                for (double d = 1.0; d <= 250.0; d += 1.0)
                {
                    double now = w.DamageScale(d);
                    Assert.True(now <= before + 1e-9 && now >= 0.0, w.Name + " a " + d + " m");
                    before = now;
                }
            });
        }

        /// <summary>Daño medio por segundo del jugador vaciando y recargando.</summary>
        private static double Sustained(Weapon w)
        {
            double interval = w.PlayerIntervalTicks > 0 ? w.PlayerIntervalTicks : w.Automatic() && w.Rpm > 0.0 ? 1200.0 / w.Rpm : w.IntervalTicks;
            return w.Rounds * w.Pellets * (w.DamageMin + w.DamageMax) / 2.0 / (w.Rounds * interval + w.ReloadTicks);
        }

        /// <summary>Entre las opciones de una misma clase, ninguna gana a otra en todo a la vez.</summary>
        [Fact]
        public void NoChoiceBeatsAnotherAtEverything()
        {
            Arsenal arsenal = new Arsenal();
            List<string> dominated = new List<string>();
            for (int kind = 0; kind < Arsenal.Classes.Length; kind++)
            {
                List<Weapon> options = new List<Weapon>();
                for (int v = 0; v < 30; v++)
                {
                    Weapon w = arsenal.Long(0, kind, v);
                    if (w != null && !w.Mortar && !w.Flame && !options.Contains(w)) options.Add(w);
                }
                foreach (Weapon a in options)
                    foreach (Weapon b in options)
                        if (a != b && !b.Emplaced && Sustained(a) > Sustained(b) * 1.02 && a.DamageMax * a.Pellets > b.DamageMax * b.Pellets
                            && a.Range > b.Range && a.Spread < b.Spread && a.Rounds > b.Rounds && a.ReloadTicks < b.ReloadTicks && a.KickUp < b.KickUp)
                            dominated.Add(Arsenal.Classes[kind] + ": " + a.Name + " > " + b.Name);
            }
            Assert.True(dominated.Count == 0, string.Join("; ", dominated));
        }

        [Fact]
        public void BlastsFadeWithDistance()
        {
            foreach (Grenade g in new[] { new Grenade(), new Grenade { Shell = true } })
            {
                for (double d = 0.0; d < 20.0; d += 0.25) Assert.True(g.Damage(d + 0.25) <= g.Damage(d));
                Assert.Equal(0.0, g.Damage(g.BlastRadius));
            }
        }
    }
}
