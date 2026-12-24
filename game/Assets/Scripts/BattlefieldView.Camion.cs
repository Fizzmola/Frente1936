using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Camión de tres toneladas de los años treinta, hecho aquí por código con el mismo banco que el coche: morro largo,
    /// cabina de chapa y caja de tablas con bancos. Genérico, sin marca. Cabe en la caja del núcleo, 6 x 2,2 m.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float CamionRueda = 0.42f, CabinaSuelo = 0.88f, CajaSuelo = 1.08f;
        /// <summary>Dónde se sienta cada uno a lo largo: el conductor en la cabina y los demás en los bancos, con las rodillas dentro de la caja.</summary>
        private static readonly float[] CamionPlazas = { 0.10f, -1.12f, -1.12f, -1.66f, -1.66f, -2.20f, -2.20f, -2.66f };

        private static Vector3 PlazaCamion(int seat, out float cadera)
        {
            cadera = seat == 0 ? 0.42f : 0.46f;
            float x = -(float)Vehicle.SeatAcross[seat];
            return P(seat == 0 ? -0.40f : x * 1.1f, seat == 0 ? CabinaSuelo : CajaSuelo, CamionPlazas[seat]);
        }

        private void Camion(TruckFigure t, int bando, bool lona)
        {
            PiezaLigera("Camión cabina", t.Root, Vector3.zero, bando, CamionCabina);
            PiezaLigera("Camión caja", t.Root, Vector3.zero, bando, CamionCaja);
            if (lona) PiezaLigera("Camión lona", t.Root, Vector3.zero, bando, CamionLona);
            t.Volante = PiezaLigera("Camión volante", t.Root, P(-0.40f, 1.50f, 0.53f), bando, k =>
            {
                k.De = Negro;
                Vector3[] aro = new Vector3[17];
                for (int i = 0; i < 17; i++) aro[i] = P(Mathf.Cos(i * Mathf.PI / 8f) * 0.21f, Mathf.Sin(i * Mathf.PI / 8f) * 0.21f, 0f);
                k.Curva(0.015f, 6, aro);
                for (int i = 0; i < 4; i++) k.Tubo(Vector3.zero, P(Mathf.Sin(i * 1.5708f) * 0.21f, Mathf.Cos(i * 1.5708f) * 0.21f, 0f), 0.011f, 0.009f, 6);
                k.Tubo(P(0f, 0f, 0.02f), P(0f, 0f, -0.025f), 0.04f, 0.035f, 12, true);
            });
            t.Volante.localRotation = Quaternion.Euler(38f, 0f, 0f);
            t.VolanteReposo = t.Volante.localRotation;
            List<Transform> giran = new List<Transform>(), doblan = new List<Transform>();
            foreach (int lado in new[] { -1, 1 })
            {
                Transform eje = Pivot("Eje", t.Root, P(lado * 0.84f, CamionRueda, 1.95f));
                giran.Add(PiezaLigera("Camión rueda", eje, Vector3.zero, bando, k => CamionLlanta(k, 0f)));
                doblan.Add(eje);
                Transform atras = Pivot("Eje", t.Root, P(lado * 0.81f, CamionRueda, -1.60f));
                giran.Add(PiezaLigera("Camión rueda doble", atras, Vector3.zero, bando, k => CamionLlanta(k, 0.12f)));
            }
            t.Spinning = giran.ToArray();
            t.Steered = doblan.ToArray();
        }

        private static void CamionLlanta(Chapista k, float doble)
        {
            foreach (int s in doble > 0f ? new[] { -1, 1 } : new[] { 1 })
            {
                float x = s * doble;
                k.De = Goma;
                k.Aro(P(x, 0f, 0f), 0.345f, 0.085f, 0.072f, 32, 10);
                // Tacos del dibujo.
                for (int i = 0; i < 32; i++)
                {
                    float g = i * 360f / 32f, r = g * Mathf.Deg2Rad;
                    k.Caja(P(x + (i % 2 == 0 ? 0.032f : -0.032f), Mathf.Sin(r) * 0.411f, Mathf.Cos(r) * 0.411f), P(0.055f, 0.016f, 0.04f), 90f - g);
                }
                k.De = Pintura;
                k.Aro(P(x, 0f, 0f), 0.265f, 0.075f, 0.018f, 32, 6);
                k.Tubo(P(x - 0.012f, 0f, 0f), P(x + 0.012f, 0f, 0f), 0.262f, 0.262f, 28, true);
                k.De = Negro;
                for (int i = 0; i < 6; i++)
                {
                    float g = i * Mathf.PI / 3f;
                    k.Tubo(P(x - 0.016f, Mathf.Sin(g) * 0.185f, Mathf.Cos(g) * 0.185f), P(x + 0.016f, Mathf.Sin(g) * 0.185f, Mathf.Cos(g) * 0.185f), 0.04f, 0.04f, 12, true);
                }
            }
            k.De = AceroLigero;
            k.Tubo(P(-0.09f - doble, 0f, 0f), P(0.09f + doble, 0f, 0f), 0.085f, 0.085f, 18, true);
            for (int i = 0; i < 8; i++)
            {
                float g = i * Mathf.PI / 4f;
                k.Tubo(P(-0.03f - doble, Mathf.Sin(g) * 0.115f, Mathf.Cos(g) * 0.115f), P(0.03f + doble, Mathf.Sin(g) * 0.115f, Mathf.Cos(g) * 0.115f), 0.013f, 0.013f, 6, true);
            }
        }

        private static void CamionCabina(Chapista k)
        {
            // Bastidor, ballestas, ejes y transmisión.
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.40f, 0.70f, -0.17f), P(0.08f, 0.18f, 5.5f));
                foreach (float z in new[] { 1.95f, -1.60f })
                    for (int i = 0; i < 4; i++)
                        k.Curva(0.013f, 5, P(s * 0.50f, 0.62f - i * 0.022f, z - 0.55f + i * 0.11f), P(s * 0.50f, 0.50f - i * 0.018f, z), P(s * 0.50f, 0.62f - i * 0.022f, z + 0.55f - i * 0.11f));
            }
            k.Tubo(P(-0.8f, 0.42f, 1.95f), P(0.8f, 0.42f, 1.95f), 0.035f, 0.035f);
            k.Tubo(P(-0.7f, 0.42f, -1.60f), P(0.7f, 0.42f, -1.60f), 0.06f, 0.06f, 10);
            k.Casco(2f, true, -1.80f, 0.05f, 0.36f, 0.48f, -1.72f, 0.15f, 0.27f, 0.57f, -1.48f, 0.15f, 0.27f, 0.57f, -1.38f, 0.05f, 0.36f, 0.48f);
            k.Tubo(P(0f, 0.44f, -1.40f), P(0f, 0.60f, 0.70f), 0.035f, 0.035f);
            // Aletas y estribos.
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Negro;
                k.Chapa(s * 0.50f, s * 1.05f, 0.06f, 2.60f, 0.60f, 2.54f, 0.80f, 2.34f, 0.98f, 2.02f, 1.05f, 1.70f, 1.00f, 1.44f, 0.82f, 1.24f, 0.65f, 1.02f, 0.585f);
                k.Caja(P(s * 0.86f, 0.575f, 0.36f), P(0.38f, 0.035f, 1.36f));
                k.De = Goma;
                for (int i = 0; i < 5; i++) k.Caja(P(s * (0.72f + i * 0.07f), 0.596f, 0.36f), P(0.03f, 0.012f, 1.26f));
                k.De = Negro;
                k.Caja(P(s * 0.68f, 0.69f, 0.36f), P(0.02f, 0.24f, 1.36f));
            }
            // Capó con sus rejillas, radiador y defensa.
            k.De = Pintura;
            k.Casco(4.5f, false, 0.92f, 0.70f, 0.80f, 1.58f, 1.02f, 0.62f, 0.82f, 1.57f, 1.45f, 0.53f, 0.84f, 1.54f, 2.36f, 0.40f, 0.86f, 1.49f);
            k.De = Negro;
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 13; i++)
                {
                    float z = 1.22f + i * 0.075f, w = Mathf.Lerp(0.578f, 0.415f, (z - 1.10f) / 1.2f);
                    k.Caja(P(s * w, 1.16f, z), P(0.02f, 0.30f, 0.024f), 0f, s * 10f);
                }
                k.Curva(0.007f, 5, P(s * 0.60f, 1.38f, 1.06f), P(s * 0.52f, 1.36f, 1.5f), P(s * 0.40f, 1.33f, 2.34f));
            }
            k.Curva(0.007f, 5, P(0f, 1.585f, 0.95f), P(0f, 1.545f, 1.5f), P(0f, 1.495f, 2.35f));
            k.De = Pintura;
            k.Casco(5f, true, 2.34f, 0.43f, 0.80f, 1.53f, 2.46f, 0.43f, 0.80f, 1.53f);
            k.De = Negro;
            k.Caja(P(0f, 1.15f, 2.462f), P(0.70f, 0.60f, 0.01f));
            k.De = AceroLigero;
            for (int i = 0; i < 22; i++) k.Caja(P(-0.336f + i * 0.032f, 1.15f, 2.472f), P(0.009f, 0.59f, 0.014f));
            k.Tubo(P(0f, 1.52f, 2.40f), P(0f, 1.60f, 2.40f), 0.045f, 0.035f, 12, true);
            k.De = Negro;
            k.Caja(P(0f, 0.64f, 2.83f), P(1.98f, 0.15f, 0.05f));
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Negro;
                k.Tubo(P(s * 0.40f, 0.66f, 2.5f), P(s * 0.40f, 0.64f, 2.82f), 0.035f, 0.035f, 8);
                k.Curva(0.02f, 6, P(s * 0.30f, 0.72f, 2.84f), P(s * 0.30f, 0.80f, 2.92f), P(s * 0.30f, 0.72f, 2.95f));
                k.Tubo(P(s * 0.42f, 1.08f, 2.40f), P(s * 0.63f, 1.14f, 2.42f), 0.018f, 0.018f, 8);
                Vector3 f = P(s * 0.62f, 1.24f, 2.42f);
                k.Tubo(f + P(0f, 0f, -0.16f), f + P(0f, 0f, -0.08f), 0.04f, 0.10f, 18, true);
                k.Tubo(f + P(0f, 0f, -0.08f), f + P(0f, 0f, 0.05f), 0.10f, 0.13f, 18);
                k.De = Cromo;
                k.Tubo(f + P(0f, 0f, 0.045f), f + P(0f, 0f, 0.065f), 0.134f, 0.13f, 18);
                k.De = Faro;
                k.Tubo(f + P(0f, 0f, 0.035f), f + P(0f, 0f, 0.058f), 0.122f, 0.122f, 18, true);
            }
            // Cabina: suelo, puertas, trasera con su ventanuco, montantes y techo combado.
            k.De = Negro;
            k.Caja(P(0f, CabinaSuelo - 0.03f, 0.30f), P(1.50f, 0.05f, 1.30f));
            k.De = Pintura;
            foreach (int s in new[] { -1, 1 })
            {
                k.Caja(P(s * 0.80f, 1.17f, 0.28f), P(0.045f, 0.74f, 1.30f));
                k.Tubo(P(s * 0.80f, 1.54f, -0.36f), P(s * 0.80f, 1.54f, 0.90f), 0.032f, 0.032f, 8, true);
                k.Tubo(P(s * 0.78f, 1.54f, 0.90f), P(s * 0.75f, 2.17f, 0.80f), 0.035f, 0.032f, 8);
                k.Caja(P(s * 0.79f, 1.86f, -0.32f), P(0.06f, 0.66f, 0.12f));
                k.De = Negro;
                foreach (float z in new[] { -0.22f, 0.82f }) k.Caja(P(s * 0.824f, 1.17f, z), P(0.006f, 0.72f, 0.012f));
                foreach (float y in new[] { 0.95f, 1.40f }) k.Tubo(P(s * 0.832f, y - 0.05f, 0.84f), P(s * 0.832f, y + 0.05f, 0.84f), 0.014f, 0.014f, 6, true);
                k.De = Cromo;
                k.Tubo(P(s * 0.845f, 1.42f, -0.16f), P(s * 0.845f, 1.42f, -0.04f), 0.012f, 0.012f, 6, true);
                k.De = Pintura;
            }
            k.Caja(P(0f, 1.20f, -0.37f), P(1.64f, 0.80f, 0.04f));
            foreach (int s in new[] { -1, 1 }) k.Caja(P(s * 0.56f, 1.77f, -0.37f), P(0.52f, 0.36f, 0.04f));
            k.Caja(P(0f, 2.05f, -0.37f), P(1.64f, 0.22f, 0.04f));
            k.Casco(4f, true, -0.44f, 0.76f, 2.12f, 2.20f, -0.38f, 0.83f, 2.10f, 2.27f, 0.20f, 0.84f, 2.10f, 2.30f, 0.80f, 0.83f, 2.11f, 2.27f, 1.00f, 0.79f, 2.12f, 2.19f);
            // Parabrisas partido, sin lunas, y salpicadero.
            k.Tubo(P(-0.78f, 1.58f, 0.90f), P(0.78f, 1.58f, 0.90f), 0.028f, 0.028f, 8);
            k.De = Negro;
            k.Tubo(P(0f, 1.58f, 0.90f), P(0f, 2.14f, 0.81f), 0.013f, 0.013f, 6);
            k.Tubo(P(-0.76f, 1.88f, 0.855f), P(0.76f, 1.88f, 0.855f), 0.01f, 0.01f, 6);
            k.De = Tablero;
            k.Casco(4.5f, true, 0.80f, 0.74f, 1.30f, 1.56f, 0.92f, 0.76f, 1.28f, 1.58f);
            k.De = Cromo;
            for (int i = 0; i < 3; i++) k.Tubo(P(-0.10f + i * 0.16f, 1.44f, 0.805f), P(-0.10f + i * 0.16f, 1.44f, 0.785f), 0.055f, 0.055f, 16, true);
            k.De = Negro;
            k.Tubo(P(-0.40f, 1.49f, 0.54f), P(-0.40f, 1.0f, 0.95f), 0.02f, 0.02f, 8);
            k.Curva(0.011f, 6, P(0f, 0.88f, 0.62f), P(0.01f, 1.12f, 0.58f), P(0f, 1.30f, 0.48f));
            k.Casco(2f, true, 0.45f, 0.02f, 1.28f, 1.32f, 0.48f, 0.03f, 1.27f, 1.33f, 0.51f, 0.02f, 1.28f, 1.32f);
            // Asiento corrido.
            k.De = Cuero;
            k.Casco(5f, true, -0.20f, 0.71f, 0.98f, 1.21f, -0.12f, 0.73f, 0.96f, 1.25f, 0.26f, 0.73f, 0.96f, 1.25f, 0.32f, 0.71f, 0.99f, 1.21f);
            for (int i = 0; i < 9; i++) k.Curva(0.05f, 8, P(-0.64f + i * 0.16f, 1.22f, -0.19f), P(-0.64f + i * 0.16f, 1.44f, -0.25f), P(-0.64f + i * 0.16f, 1.62f, -0.29f));
            // Depósito, caja de herramientas y escape.
            k.De = Pintura;
            k.Tubo(P(-0.68f, 0.70f, -0.42f), P(-0.68f, 0.70f, -1.00f), 0.17f, 0.17f, 18, true);
            k.De = Negro;
            foreach (float z in new[] { -0.52f, -0.90f }) k.Tubo(P(-0.68f, 0.70f, z), P(-0.68f, 0.70f, z - 0.035f), 0.175f, 0.175f, 18);
            k.Caja(P(0.70f, 0.74f, -0.70f), P(0.34f, 0.28f, 0.52f));
            k.De = AceroLigero;
            k.Tubo(P(0.22f, 0.52f, 1.2f), P(0.22f, 0.50f, -2.8f), 0.028f, 0.028f, 8, true);
            k.Tubo(P(0.22f, 0.51f, -0.2f), P(0.22f, 0.51f, -0.9f), 0.085f, 0.085f, 14, true);
        }

        private static void CamionCaja(Chapista k)
        {
            const float delante = -0.50f, detras = -2.96f, medio = (delante + detras) / 2f, largo = delante - detras;
            // Travesaños y suelo de tablas, con su junta.
            k.De = Madera;
            for (int i = 0; i < 5; i++) k.Caja(P(0f, 0.93f, delante - 0.15f - i * 0.54f), P(1.94f, 0.10f, 0.09f));
            foreach (int s in new[] { -1, 1 }) k.Caja(P(s * 0.40f, 0.84f, medio), P(0.09f, 0.10f, largo));
            for (int i = 0; i < 12; i++) k.Caja(P(-0.924f + i * 0.168f, CajaSuelo - 0.03f, medio), P(0.16f, 0.045f, largo));
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Madera;
                for (int i = 0; i < 3; i++) k.Caja(P(s * 1.02f, 1.18f + i * 0.17f, medio), P(0.032f, 0.145f, largo));
                // Bancos sobre sus pies.
                for (int i = 0; i < 2; i++) k.Caja(P(s * (0.60f + i * 0.19f), 1.495f, medio + 0.1f), P(0.175f, 0.035f, largo - 0.34f));
                for (int i = 0; i < 3; i++) k.Caja(P(s * 0.68f, 1.27f, delante - 0.35f - i * 0.85f), P(0.30f, 0.41f, 0.05f));
                k.De = Negro;
                for (int i = 0; i < 5; i++) k.Caja(P(s * 1.045f, 1.30f, delante - 0.06f - i * 0.585f), P(0.018f, 0.62f, 0.055f));
                k.Caja(P(s * 1.0f, 1.03f, medio), P(0.03f, 0.10f, largo));
                // Guardabarros traseros y pilotos.
                k.Chapa(s * 0.58f, s * 1.05f, 0.02f, -1.02f, 0.66f, -1.10f, 0.82f, -1.30f, 0.90f, -1.60f, 0.915f, -1.90f, 0.90f, -2.10f, 0.82f, -2.18f, 0.66f);
                k.De = AceroLigero;
                k.Tubo(P(s * 0.80f, 0.86f, detras + 0.04f), P(s * 0.80f, 0.86f, detras - 0.02f), 0.045f, 0.045f, 12, true);
            }
            // Testero y portón, con sus herrajes.
            k.De = Madera;
            for (int i = 0; i < 4; i++) k.Caja(P(0f, 1.18f + i * 0.17f, delante), P(2.0f, 0.145f, 0.032f));
            for (int i = 0; i < 3; i++) k.Caja(P(0f, 1.18f + i * 0.17f, detras), P(2.0f, 0.145f, 0.032f));
            k.Caja(P(0f, 1.495f, -2.70f), P(0.90f, 0.035f, 0.30f));
            foreach (int s in new[] { -1, 1 }) k.Caja(P(s * 0.40f, 1.27f, -2.70f), P(0.05f, 0.41f, 0.24f));
            k.De = Negro;
            foreach (float x in new[] { -0.7f, 0f, 0.7f })
            {
                k.Caja(P(x, 1.43f, delante + 0.024f), P(0.055f, 0.70f, 0.018f));
                k.Caja(P(x, 1.33f, detras - 0.024f), P(0.055f, 0.52f, 0.018f));
                k.Tubo(P(x - 0.05f, 1.07f, detras - 0.03f), P(x + 0.05f, 1.07f, detras - 0.03f), 0.02f, 0.02f, 8, true);
            }
            foreach (int s in new[] { -1, 1 }) k.Curva(0.007f, 5, P(s * 1.03f, 1.55f, detras + 0.10f), P(s * 1.05f, 1.40f, detras + 0.02f), P(s * 0.92f, 1.50f, detras - 0.03f));
            // Rueda de repuesto bajo la caja, tumbada.
            k.De = Goma;
            Vector3[] rueda = new Vector3[21];
            for (int i = 0; i < 21; i++) rueda[i] = P(Mathf.Cos(i * Mathf.PI / 10f) * 0.33f, 0.68f, -2.55f + Mathf.Sin(i * Mathf.PI / 10f) * 0.33f);
            k.Curva(0.075f, 8, rueda);
        }

        /// <summary>Aros de hierro y toldo con los costados enrollados: da sombra y deja ver a quien va dentro.</summary>
        private static void CamionLona(Chapista k)
        {
            const float delante = -0.52f, detras = -2.94f;
            System.Func<float, float, Vector3> arco = (u, z) =>
            {
                float g = u * Mathf.PI, c = Mathf.Cos(g), e = Mathf.Sin(g);
                return P(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.5f) * 1.0f, 2.12f + Mathf.Pow(Mathf.Abs(e), 0.6f) * 0.44f, z);
            };
            k.De = Negro;
            for (int i = 0; i < 4; i++)
            {
                float z = Mathf.Lerp(delante, detras, i / 3f);
                Vector3[] p = new Vector3[11];
                p[0] = P(1.0f, 1.55f, z);
                p[10] = P(-1.0f, 1.55f, z);
                for (int j = 0; j < 9; j++) p[j + 1] = arco(j / 8f, z);
                k.Curva(0.014f, 6, p);
            }
            k.De = Capota;
            Vector3[][] f = new Vector3[25][];
            for (int i = 0; i < 25; i++)
            {
                float v = i / 24f, hundido = Mathf.Abs(Mathf.Sin(v * 3f * Mathf.PI)) * 0.045f;
                f[i] = new Vector3[21];
                for (int j = 0; j < 21; j++) f[i][j] = arco(j / 20f, Mathf.Lerp(delante + 0.04f, detras - 0.04f, v)) + Vector3.up * (0.02f - hundido * Mathf.Sin(j / 20f * Mathf.PI));
            }
            k.Tela(f, true);
            foreach (int s in new[] { -1, 1 })
            {
                k.De = Capota;
                k.Curva(0.055f, 8, P(s * 1.03f, 2.12f, delante + 0.04f), P(s * 1.03f, 2.09f, -1.2f), P(s * 1.03f, 2.09f, -2.2f), P(s * 1.03f, 2.12f, detras - 0.04f));
                k.De = Cuero;
                for (int i = 0; i < 4; i++) k.Aro(P(s * 1.03f, 2.10f, -0.8f - i * 0.62f), 0.06f, 0.012f, 0.004f, 10, 4);
            }
        }
    }
}
