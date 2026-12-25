using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Coche blindado y cañón antitanque de los mapas v2. Modelos genéricos de los años treinta hechos aquí por código:
    /// no reproducen ningún vehículo ni pieza concretos.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float BlindadoRueda = 0.44f;
        private static readonly Vector3 TorreBlindadoEn = new Vector3(0f, 1.62f, -0.30f);

        /// <summary>Dónde gira la torre de cada uno, y a qué altura bascula el tubo de cada cañón.</summary>
        private static Vector3 TorreDe(VehicleModel m) { return m.Fixed ? Vector3.zero : m.Turret ? TorreBlindadoEn : TorreEn; }
        private static Vector3 CunaDe(VehicleModel m) { return m.Fixed ? new Vector3(0f, (float)m.Mouth, 0f) : CanonEn; }

        private void Blindado(TruckFigure t, int bando)
        {
            t.WheelR = BlindadoRueda;
            PiezaLigera("Blindado casco", t.Root, Vector3.zero, 0, BlindadoCasco);
            t.Torre = Pivot("Giro", t.Root, TorreBlindadoEn);
            t.Torre.localScale = Vector3.one * 0.94f;
            PiezaLigera("Tanque torre", t.Torre, Vector3.zero, 0, TanqueTorre);
            t.Canon = PiezaLigera("Tanque cañón", t.Torre, CanonEn, 0, TanqueCanon);
            PiezaLigera("Tanque franja " + bando, t.Torre, Vector3.zero, 0, k =>
            {
                k.De = bando == 0 ? Bermellon : Encalado;
                k.Tubo(P(0f, 0.30f, 0f), P(0f, 0.40f, 0f), 0.708f, 0.708f, 40);
            });
            List<Transform> giran = new List<Transform>(), doblan = new List<Transform>();
            foreach (int lado in new[] { -1, 1 })
            {
                Transform eje = Pivot("Eje", t.Root, P(lado * 0.80f, BlindadoRueda, 1.45f));
                giran.Add(PiezaLigera("Blindado rueda", eje, Vector3.zero, 0, k => BlindadoLlanta(k, 0f)));
                doblan.Add(eje);
                Transform atras = Pivot("Eje", t.Root, P(lado * 0.76f, BlindadoRueda, -1.45f));
                giran.Add(PiezaLigera("Blindado rueda doble", atras, Vector3.zero, 0, k => BlindadoLlanta(k, 0.10f)));
            }
            t.Spinning = giran.ToArray();
            t.Steered = doblan.ToArray();
        }

        private static void BlindadoLlanta(Chapista k, float doble)
        {
            foreach (int s in doble > 0f ? new[] { -1, 1 } : new[] { 1 })
            {
                float x = s * doble;
                k.De = Goma;
                k.Aro(P(x, 0f, 0f), 0.365f, 0.085f, 0.075f, 32, 10);
                for (int i = 0; i < 28; i++)
                {
                    float g = i * 360f / 28f, r = g * Mathf.Deg2Rad;
                    k.Caja(P(x + (i % 2 == 0 ? 0.034f : -0.034f), Mathf.Sin(r) * 0.432f, Mathf.Cos(r) * 0.432f), P(0.06f, 0.016f, 0.05f), 90f - g);
                }
                k.De = TanqueVerde;
                k.Aro(P(x, 0f, 0f), 0.28f, 0.075f, 0.02f, 32, 6);
                k.Tubo(P(x - 0.015f, 0f, 0f), P(x + 0.015f, 0f, 0f), 0.278f, 0.278f, 28, true);
            }
            k.De = AceroLigero;
            foreach (int s in new[] { -1, 1 })
            {
                k.Tubo(P(s * doble, 0f, 0f), P(s * (doble + 0.075f), 0f, 0f), 0.095f, 0.080f, 18, true);
                for (int i = 0; i < 8; i++)
                {
                    float g = i * Mathf.PI / 4f;
                    k.Tubo(P(s * doble, Mathf.Sin(g) * 0.15f, Mathf.Cos(g) * 0.15f), P(s * (doble + 0.035f), Mathf.Sin(g) * 0.15f, Mathf.Cos(g) * 0.15f), 0.016f, 0.016f, 6, true);
                }
            }
        }

        private static void BlindadoCasco(Chapista k)
        {
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.40f, 0.56f, 0f), P(0.09f, 0.15f, 4.35f));
                foreach (float z in new[] { 1.45f, -1.45f })
                    k.Curva(0.028f, 6, P(s * 0.40f, 0.52f, z - 0.52f), P(s * 0.40f, 0.42f, z), P(s * 0.40f, 0.52f, z + 0.52f));
            }
            k.De = AceroLigero;
            k.Tubo(P(-0.78f, 0.44f, 1.45f), P(0.78f, 0.44f, 1.45f), 0.04f, 0.04f, 10);
            k.Tubo(P(-0.62f, 0.44f, -1.45f), P(0.62f, 0.44f, -1.45f), 0.06f, 0.06f, 10);
            k.Tubo(P(-0.17f, 0.44f, -1.45f), P(0.17f, 0.44f, -1.45f), 0.16f, 0.16f, 16, true);
            k.De = TanqueVerde;
            // Morro largo y estrecho del motor, cámara de combate ancha y popa en pendiente.
            Prisma(k, -0.44f, 0.44f, 2.20f, 0.62f, 2.26f, 0.80f, 2.14f, 1.12f, 0.92f, 1.24f, 0.92f, 0.62f);
            Prisma(k, -0.88f, 0.88f, 0.94f, 0.66f, 0.96f, 1.06f, 0.72f, 1.60f, -0.98f, 1.60f, -1.98f, 1.24f, -2.10f, 0.66f);
            // Guardabarros delanteros y traseros, sobre las ruedas, y estribos.
            foreach (int s in new[] { -1, 1 })
            {
                k.De = TanqueVerde;
                float x0 = s * 0.46f, x1 = s * 0.95f;
                k.Chapa(x0, x1, 0.04f, 2.06f, 0.62f, 2.02f, 0.80f, 1.84f, 0.96f, 1.45f, 1.03f, 1.08f, 0.96f, 0.90f, 0.74f, 0.80f, 0.56f);
                k.Caja(P(s * 0.915f, 0.80f, -1.45f), P(0.07f, 0.05f, 1.26f));
                k.Caja(P(s * 0.915f, 0.67f, -0.78f), P(0.07f, 0.26f, 0.05f));
                k.Caja(P(s * 0.915f, 0.67f, -2.08f), P(0.07f, 0.26f, 0.05f));
                k.Caja(P(s * 0.86f, 0.52f, 0.02f), P(0.20f, 0.03f, 1.30f));
                // Puerta lateral con bisagras, mirilla y asa.
                k.Caja(P(s * 0.888f, 1.14f, 0.16f), P(0.022f, 0.80f, 0.66f));
                k.De = Negro;
                k.Caja(P(s * 0.902f, 1.36f, 0.20f), P(0.014f, 0.035f, 0.20f));
                foreach (float y in new[] { 0.88f, 1.42f }) k.Tubo(P(s * 0.905f, y - 0.05f, 0.47f), P(s * 0.905f, y + 0.05f, 0.47f), 0.020f, 0.020f, 8, true);
                k.Curva(0.010f, 5, P(s * 0.895f, 1.10f, -0.02f), P(s * 0.945f, 1.10f, -0.02f), P(s * 0.945f, 1.10f, -0.14f), P(s * 0.895f, 1.10f, -0.14f));
                k.Caja(P(s * 0.888f, 1.38f, -0.66f), P(0.014f, 0.035f, 0.18f));
                // Rejillas del motor.
                for (int i = 0; i < 9; i++) k.Caja(P(s * 0.446f, 0.94f, 1.10f + i * 0.095f), P(0.016f, 0.30f, 0.036f), 0f, s * 14f);
                k.De = TanqueVerde;
                for (int i = 0; i < 17; i++) foreach (float y in new[] { 0.72f, 1.54f }) Roblon(k, P(s * 0.88f, y, 0.66f - i * 0.10f), Vector3.right * s);
                for (int i = 0; i < 9; i++) Roblon(k, P(s * 0.44f, 1.12f, 1.02f + i * 0.125f), Vector3.right * s);
                // Faros con su aro.
                k.De = Negro;
                k.Tubo(P(s * 0.62f, 1.10f, 1.92f), P(s * 0.62f, 1.12f, 2.12f), 0.045f, 0.10f, 18, true);
                k.De = Faro;
                k.Tubo(P(s * 0.62f, 1.12f, 2.11f), P(s * 0.62f, 1.121f, 2.13f), 0.088f, 0.088f, 18, true);
                k.De = AceroLigero;
                k.Curva(0.022f, 6, P(s * 0.30f, 0.62f, 2.22f), P(s * 0.30f, 0.56f, 2.36f), P(s * 0.30f, 0.66f, 2.38f), P(s * 0.30f, 0.72f, 2.28f));
            }
            // Frontal: persianas del radiador, parachoques y las dos mirillas de quien conduce y su ayudante.
            k.De = Negro;
            k.Caja(P(0f, 0.86f, 2.262f), P(0.66f, 0.40f, 0.02f), 0f);
            k.De = TanqueVerde;
            for (int i = 0; i < 7; i++) k.Caja(P(0f, 0.70f + i * 0.055f, 2.275f), P(0.64f, 0.034f, 0.016f), 32f);
            k.De = AceroLigero;
            k.Tubo(P(-0.92f, 0.56f, 2.34f), P(0.92f, 0.56f, 2.34f), 0.035f, 0.035f, 10, true);
            foreach (float x in new[] { -0.44f, 0.44f })
            {
                Vector3 fuera = P(0f, 0.41f, 0.91f);
                k.De = TanqueVerde;
                PlacaPegada(k, P(x, 1.34f, 0.838f), 0.46f, 0.34f, 0.035f, fuera);
                k.De = Negro;
                PlacaPegada(k, P(x, 1.36f, 0.850f), 0.24f, 0.030f, 0.03f, fuera);
            }
            // Ametralladora de casco, en su bola, delante del ayudante.
            k.De = TorreVerde;
            k.Tubo(P(0.40f, 1.18f, 0.84f), P(0.40f, 1.18f, 1.00f), 0.10f, 0.075f, 18, true);
            k.De = AceroLigero;
            k.Tubo(P(0.40f, 1.18f, 0.98f), P(0.40f, 1.18f, 1.46f), 0.026f, 0.019f, 10, true);
            // Popa: portón, rueda de repuesto y escape con su silenciador.
            k.De = Goma;
            Vector3[] rueda = new Vector3[25];
            for (int i = 0; i < 25; i++) rueda[i] = P(Mathf.Cos(i * Mathf.PI / 12f) * 0.33f, 0.98f + Mathf.Sin(i * Mathf.PI / 12f) * 0.33f, -2.17f);
            k.Curva(0.075f, 10, rueda);
            k.De = TanqueVerde;
            k.Tubo(P(0f, 0.98f, -2.08f), P(0f, 0.98f, -2.20f), 0.27f, 0.26f, 24, true);
            k.De = Oxido;
            k.Tubo(P(-0.80f, 0.50f, 0.70f), P(-0.80f, 0.50f, -0.80f), 0.028f, 0.028f, 8, true);
            k.Tubo(P(-0.80f, 0.50f, -0.10f), P(-0.80f, 0.50f, -0.70f), 0.075f, 0.075f, 14, true);
            // Herramienta a los lados: pala, pico y cajón.
            k.De = Madera;
            k.Tubo(P(-0.92f, 1.02f, -0.60f), P(-0.92f, 1.02f, -1.55f), 0.018f, 0.018f, 8, true);
            k.De = AceroLigero;
            k.Caja(P(-0.92f, 1.02f, -1.64f), P(0.018f, 0.17f, 0.22f));
            k.De = TanqueVerde;
            k.Caja(P(0.93f, 0.93f, -1.40f), P(0.12f, 0.20f, 0.62f));
        }

        // ---- cañón antitanque ------------------------------------------------

        private void CanonAntitanque(TruckFigure t)
        {
            t.Steered = t.Spinning = new Transform[0];
            t.Torre = Pivot("Giro", t.Root, Vector3.zero);
            PiezaLigera("Antitanque afuste", t.Torre, Vector3.zero, 0, AntitanqueAfuste);
            foreach (int s in new[] { -1, 1 }) PiezaLigera("Antitanque rueda", t.Torre, P(s * 0.62f, 0.40f, -0.02f), 0, AntitanqueRueda);
            t.Canon = PiezaLigera("Antitanque tubo", t.Torre, CunaDe(VehicleModel.AntiTank), 0, AntitanqueTubo);
            t.Distintivos = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int bando = i;
                t.Distintivos[i] = PiezaLigera("Antitanque distintivo " + i, t.Torre, Vector3.zero, 0, k =>
                {
                    k.De = bando == 0 ? Bermellon : Encalado;
                    foreach (int s in new[] { -1, 1 })
                    {
                        k.Caja(P(s * 0.34f, 0.98f, 0.212f), P(0.34f, 0.06f, 0.010f), -16f);
                        k.Caja(P(s * 0.34f, 0.972f, 0.178f), P(0.34f, 0.06f, 0.010f), -16f);
                    }
                });
                t.Distintivos[i].gameObject.SetActive(false);
            }
        }

        private static void AntitanqueRueda(Chapista k)
        {
            k.De = Goma;
            k.Aro(Vector3.zero, 0.335f, 0.065f, 0.050f, 32, 10);
            k.De = TanqueVerde;
            k.Aro(Vector3.zero, 0.265f, 0.055f, 0.018f, 32, 6);
            k.Tubo(P(-0.012f, 0f, 0f), P(0.012f, 0f, 0f), 0.262f, 0.262f, 28, true);
            k.De = AceroLigero;
            k.Tubo(P(-0.07f, 0f, 0f), P(0.07f, 0f, 0f), 0.06f, 0.06f, 14, true);
            for (int i = 0; i < 5; i++)
            {
                float g = i * Mathf.PI * 0.4f;
                k.Tubo(P(-0.022f, Mathf.Sin(g) * 0.13f, Mathf.Cos(g) * 0.13f), P(0.022f, Mathf.Sin(g) * 0.13f, Mathf.Cos(g) * 0.13f), 0.013f, 0.013f, 6, true);
            }
        }

        private static void AntitanqueAfuste(Chapista k)
        {
            k.De = TanqueVerde;
            k.Tubo(P(-0.58f, 0.40f, -0.02f), P(0.58f, 0.40f, -0.02f), 0.040f, 0.040f, 12, true);
            // Peana, muñones y dos mástiles abiertos con su reja clavada.
            k.Tubo(P(0f, 0.38f, 0f), P(0f, 0.60f, 0f), 0.13f, 0.10f, 18, true);
            foreach (int s in new[] { -1, 1 })
            {
                Prisma(k, s * 0.13f - 0.012f, s * 0.13f + 0.012f, 0.14f, 0.52f, 0.11f, 0.84f, -0.10f, 0.84f, -0.16f, 0.52f);
                k.Tubo(P(s * 0.10f, 0.80f, 0f), P(s * 0.17f, 0.80f, 0f), 0.040f, 0.040f, 12, true);
                Vector3 punta = P(s * 0.62f, 0.09f, -1.72f);
                k.Tubo(P(s * 0.12f, 0.42f, -0.06f), punta, 0.045f, 0.036f, 12, true);
                k.De = AceroLigero;
                k.Caja(punta + P(0f, 0.00f, -0.03f), P(0.26f, 0.24f, 0.022f), 22f, s * -18f);
                k.Curva(0.012f, 6, punta + P(-0.05f, 0.05f, 0.18f), punta + P(-0.05f, 0.14f, 0.20f), punta + P(0.05f, 0.14f, 0.20f), punta + P(0.05f, 0.05f, 0.18f));
                k.De = TanqueVerde;
                // Escudo bajo, inclinado y partido por el tubo, con sus tirantes.
                k.Caja(P(s * 0.34f, 0.76f, 0.262f), P(0.42f, 0.52f, 0.010f), -16f);
                k.Caja(P(s * 0.50f, 0.42f, 0.30f), P(0.10f, 0.18f, 0.010f), -4f);
                k.Tubo(P(s * 0.34f, 0.44f, 0.02f), P(s * 0.34f, 0.86f, 0.22f), 0.014f, 0.014f, 8);
                for (int i = 0; i < 5; i++) Roblon(k, P(s * (0.17f + i * 0.085f), 0.55f, 0.329f), P(0f, 0.28f, 1f));
            }
            k.Caja(P(0f, 0.955f, 0.206f), P(0.30f, 0.12f, 0.010f), -16f);
            // Caja de munición abierta a un lado.
            k.De = Madera;
            k.Caja(P(-0.78f, 0.13f, -0.92f), P(0.30f, 0.24f, 0.52f), 0f, 12f);
            k.De = Cromo;
            for (int i = 0; i < 8; i++) k.Tubo(P(-0.86f + (i % 2) * 0.12f, 0.24f, -1.08f + (i / 2) * 0.10f), P(-0.86f + (i % 2) * 0.12f, 0.31f, -1.08f + (i / 2) * 0.10f), 0.030f, 0.026f, 10, true);
            // Volante de puntería y anteojo.
            k.De = AceroLigero;
            k.Aro(P(0.27f, 0.68f, -0.12f), 0.085f, 0.016f, 0.010f, 20, 6);
            k.Tubo(P(0.14f, 0.68f, -0.12f), P(0.27f, 0.68f, -0.12f), 0.011f, 0.011f, 6);
        }

        private static void AntitanqueTubo(Chapista k)
        {
            k.De = TanqueVerde;
            k.Caja(P(0f, -0.075f, 0.12f), P(0.13f, 0.07f, 0.95f));
            k.Tubo(P(0f, -0.07f, 0.55f), P(0f, -0.07f, 0.72f), 0.036f, 0.032f, 14, true);
            k.De = AceroLigero;
            k.Tubo(P(0f, 0f, -0.30f), P(0f, 0f, 0.36f), 0.060f, 0.052f, 20, true);
            k.Tubo(P(0f, 0f, 0.36f), P(0f, 0f, 1.84f), 0.040f, 0.027f, 20);
            k.Tubo(P(0f, 0f, 1.80f), P(0f, 0f, 1.92f), 0.038f, 0.038f, 18, true);
            k.Caja(P(0f, 0f, -0.36f), P(0.14f, 0.15f, 0.15f));
            k.Tubo(P(0.07f, 0.03f, -0.38f), P(0.17f, 0.09f, -0.42f), 0.010f, 0.010f, 8);
            k.De = Negro;
            k.Tubo(P(0f, 0f, 1.915f), P(0f, 0f, 1.925f), 0.021f, 0.021f, 14, true);
            // Anteojo a la izquierda del tubo.
            k.Tubo(P(0.13f, 0.10f, -0.28f), P(0.13f, 0.10f, 0.06f), 0.022f, 0.026f, 12, true);
        }
    }
}
