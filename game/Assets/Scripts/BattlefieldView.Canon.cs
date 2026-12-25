using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// El cañón de posición del castillo. Modelo genérico de los años treinta, inventado para el juego: no representa una
    /// pieza concreta. Gira entero sobre el eje de sus ruedas; el tubo sube, baja y retrocede.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Eje de giro del tubo: a la altura desde la que el núcleo lanza el proyectil.</summary>
        private static readonly Vector3 CunaEn = new Vector3(0f, (float)Simulation.GunMouth, 0f);

        private void CanonDePosicion(TruckFigure t)
        {
            t.Steered = t.Spinning = new Transform[0];
            t.Torre = Pivot("Giro", t.Root, Vector3.zero);
            PiezaLigera("Cañón afuste", t.Torre, Vector3.zero, 0, CanonAfuste);
            foreach (int s in new[] { -1, 1 }) PiezaLigera("Cañón rueda", t.Torre, P(s * 0.80f, 0.60f, 0.05f), 0, CanonRueda);
            t.Canon = PiezaLigera("Cañón tubo", t.Torre, CunaEn, 0, CanonTubo);
            t.Distintivos = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int bando = i;
                // Franja en el escudo del color de quien lo tiene. Es del juego, no histórica.
                t.Distintivos[i] = PiezaLigera("Cañón distintivo " + i, t.Torre, Vector3.zero, 0, k =>
                {
                    k.De = bando == 0 ? Bermellon : Encalado;
                    foreach (int s in new[] { -1, 1 })
                    {
                        k.Caja(P(s * 0.44f, 1.50f, 0.335f), P(0.44f, 0.09f, 0.012f), -10f);
                        k.Caja(P(s * 0.44f, 1.495f, 0.290f), P(0.44f, 0.09f, 0.012f), -10f);
                    }
                });
                t.Distintivos[i].gameObject.SetActive(false);
            }
        }

        private static void CanonRueda(Chapista k)
        {
            k.De = AceroLigero;
            k.Aro(Vector3.zero, 0.585f, 0.075f, 0.015f, 40, 6);
            k.De = Madera;
            k.Aro(Vector3.zero, 0.54f, 0.065f, 0.035f, 40, 6);
            for (int i = 0; i < 12; i++)
            {
                float g = i * Mathf.PI / 6f;
                Vector3 o = P(0f, Mathf.Sin(g), Mathf.Cos(g));
                k.Tubo(o * 0.07f, o * 0.53f, 0.026f, 0.020f, 8);
            }
            k.De = AceroLigero;
            k.Tubo(P(-0.10f, 0f, 0f), P(0.10f, 0f, 0f), 0.095f, 0.095f, 16, true);
            k.De = Negro;
            k.Tubo(P(-0.13f, 0f, 0f), P(0.13f, 0f, 0f), 0.045f, 0.045f, 12, true);
        }

        private static void CanonAfuste(Chapista k)
        {
            k.De = TanqueVerde;
            // Eje, cureña de caja con su reja clavada detrás y muñones donde bascula el tubo.
            k.Tubo(P(-0.72f, 0.60f, 0.05f), P(0.72f, 0.60f, 0.05f), 0.05f, 0.05f, 14, true);
            foreach (int s in new[] { -1, 1 })
            {
                Prisma(k, s * 0.17f - 0.02f, s * 0.17f + 0.02f, 0.22f, 0.50f, 0.20f, 0.86f, 0.10f, 1.30f, -0.10f, 1.30f, -0.34f, 0.84f, -1.62f, 0.26f, -1.62f, 0.08f, -1.40f, 0.08f, -0.30f, 0.50f);
                k.Tubo(P(s * 0.14f, 1.25f, 0f), P(s * 0.23f, 1.25f, 0f), 0.055f, 0.055f, 14, true);
            }
            k.Caja(P(0f, 0.30f, -1.18f), P(0.32f, 0.03f, 0.75f), -22f);
            k.Caja(P(0f, 0.62f, -0.36f), P(0.32f, 0.03f, 0.40f), -22f);
            // Escudo inclinado, con el hueco del tubo, y las chapas que lo sujetan al eje.
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.44f, 1.13f, 0.375f), P(0.50f, 1.00f, 0.014f), -10f);
                k.Tubo(P(s * 0.52f, 0.62f, 0.06f), P(s * 0.52f, 1.10f, 0.36f), 0.018f, 0.018f, 8);
                k.Tubo(P(s * 0.52f, 0.62f, 0.06f), P(s * 0.52f, 0.72f, 0.44f), 0.018f, 0.018f, 8);
            }
            k.Caja(P(0f, 1.545f, 0.302f), P(0.40f, 0.17f, 0.014f), -10f);
            k.Caja(P(0f, 0.80f, 0.433f), P(0.40f, 0.34f, 0.014f), -10f);
            k.De = AceroLigero;
            // Reja, argolla y asiento del apuntador y del cargador.
            k.Caja(P(0f, 0.10f, -1.64f), P(0.52f, 0.26f, 0.03f), 24f);
            k.Caja(P(0f, 0.28f, -1.66f), P(0.12f, 0.05f, 0.14f));
            foreach (int s in new[] { -1, 1 })
            {
                float x = s > 0 ? 0.55f : -0.60f, z = s > 0 ? -0.78f : -0.98f;
                k.Tubo(P(s * 0.18f, 0.42f, z + 0.04f), P(x, 0.42f, z), 0.022f, 0.022f, 8);
                k.Tubo(P(x, 0.42f, z), P(x, 0.47f, z), 0.022f, 0.022f, 8);
                k.Tubo(P(x, 0.465f, z), P(x, 0.485f, z), 0.17f, 0.17f, 18, true);
            }
            // Volantes de puntería y anteojo del apuntador, a su lado del escudo.
            k.Tubo(P(0.20f, 1.02f, -0.16f), P(0.40f, 1.02f, -0.16f), 0.014f, 0.014f, 8);
            k.Aro(P(0.40f, 1.02f, -0.16f), 0.12f, 0.02f, 0.012f, 24, 6);
            k.Tubo(P(0.40f, 0.91f, -0.16f), P(0.40f, 1.13f, -0.16f), 0.009f, 0.009f, 6);
            k.De = Negro;
            k.Tubo(P(0.30f, 1.36f, 0.02f), P(0.30f, 1.52f, 0.02f), 0.020f, 0.020f, 10, true);
            k.Tubo(P(0.30f, 1.52f, -0.09f), P(0.30f, 1.52f, 0.13f), 0.030f, 0.026f, 12, true);
        }

        private static void CanonTubo(Chapista k)
        {
            k.De = TanqueVerde;
            // Cuna y freno de retroceso, debajo del tubo.
            k.Caja(P(0f, -0.10f, 0.12f), P(0.20f, 0.10f, 1.35f));
            k.Tubo(P(0f, -0.09f, 0.75f), P(0f, -0.09f, 1.10f), 0.055f, 0.050f, 16, true);
            k.Tubo(P(0f, 0.13f, -0.35f), P(0f, 0.13f, 0.62f), 0.045f, 0.045f, 14, true);
            k.De = AceroLigero;
            k.Tubo(P(0f, 0f, -0.45f), P(0f, 0f, 0.55f), 0.095f, 0.085f, 22, true);
            k.Tubo(P(0f, 0f, 0.55f), P(0f, 0f, 1.86f), 0.072f, 0.054f, 22);
            k.Tubo(P(0f, 0f, 1.80f), P(0f, 0f, 1.90f), 0.066f, 0.066f, 22, true);
            // Cierre y su palanca.
            k.Caja(P(0f, 0f, -0.55f), P(0.24f, 0.24f, 0.24f));
            k.Tubo(P(0.12f, 0.04f, -0.58f), P(0.27f, 0.12f, -0.62f), 0.014f, 0.014f, 8);
            k.De = Negro;
            k.Tubo(P(0f, 0f, 1.895f), P(0f, 0f, 1.905f), 0.038f, 0.038f, 16, true);
        }
    }
}
