using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Fachadas, mercado y lavadero del Pueblo Mediterráneo. Todo va por encima de los modelos ya importados y sin
    /// cuerpo en el núcleo: se apoya en huellas que ya existen, cuelga por encima de las cabezas o queda dentro del
    /// cauce, por donde no se pasa. Ningún paso, muro ni parapeto cambia.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Colores de la malla importada: del azul y blanco de isla griega a cal, madera pintada y barro.</summary>
        private static Color MediterraneanTone(int material, Color own)
        {
            switch (material)
            {
                case 1: return new Color(0.95f, 0.91f, 0.82f);
                case 2: return new Color(0.47f, 0.43f, 0.38f);
                case 4: return new Color(0.2f, 0.25f, 0.26f);
                case 5: return new Color(0.4f, 0.47f, 0.4f);
                case 6: return new Color(0.9f, 0.86f, 0.77f);
                case 7: return new Color(0.76f, 0.5f, 0.36f);
                case 11: return new Color(0.72f, 0.3f, 0.36f);
                default: return own;
            }
        }

        private void DrawMediterraneanDetail(World world)
        {
            foreach (var f in mediterraneanFootprints)
            {
                double x = f.X / 100.0, y = f.Y / 100.0;
                // Seis huellas llevan otra casa, la del paisaje rural, con su propia fachada.
                if (RuralHouse(f.X, f.Y)) continue;
                bool west = x < 108.0;
                // Muros medidos en la malla: cada modelo se aparta de su huella solo por el lado de la fachada.
                if (f.Depth == 449 && (f.Width == 505 || f.Width == 405)) Facade(x + 0.02, y + 0.47, x + f.Width / 100.0 - 0.03, y + 4.47, 5.66f);
                else if (f.Width == 449 && (f.Depth == 505 || f.Depth == 405)) Facade(x + (west ? 0.02 : 0.47), y + 0.02, x + (west ? 4.02 : 4.47), y + f.Depth / 100.0 - 0.03, 5.66f);
                else if (f.Width == 416 && f.Depth == 405) Facade(x + (west ? 0.03 : 0.13), y + 0.03, x + (west ? 4.03 : 4.13), y + 4.03, 0f);
            }
            Market();
            WashHouse();
        }

        private static bool RuralHouse(int x, int y)
        {
            return (y == 6153 && (x == 5748 || x == 15348)) || (y == 4753 && (x == 6098 || x == 15098)) || (y == 7748 && (x == 7698 || x == 13453));
        }

        /// <summary>Zócalo pintado contra las salpicaduras y, en las casas de azotea, alero de teja corrida.</summary>
        private void Facade(double x0, double y0, double x1, double y1, float eave)
        {
            Color[] tones = { new Color(0.6f, 0.36f, 0.27f), new Color(0.71f, 0.56f, 0.36f), new Color(0.56f, 0.54f, 0.5f), new Color(0.45f, 0.53f, 0.58f) };
            int pick = Mathf.Abs((int)(x0 * 1.7 + y0 * 2.3)) % tones.Length;
            Material skirt = Paint(tones[pick]);
            const double lip = 0.018;
            Slab(x0 - lip, y0 - lip, x1 + lip, y0, 0.3f, 0.92f, skirt);
            Slab(x0 - lip, y1, x1 + lip, y1 + lip, 0.3f, 0.92f, skirt);
            Slab(x0 - lip, y0, x0, y1, 0.3f, 0.92f, skirt);
            Slab(x1, y0, x1 + lip, y1, 0.3f, 0.92f, skirt);
            if (eave <= 0f) return;
            Eave(x0, y0, x1, y0, 0f, -1f, eave);
            Eave(x0, y1, x1, y1, 0f, 1f, eave);
            Eave(x0, y0, x0, y1, -1f, 0f, eave);
            Eave(x1, y0, x1, y1, 1f, 0f, eave);
        }

        /// <summary>Hilera de tejas que asoma un palmo, con la caída hacia fuera (nx, ny).</summary>
        private void Eave(double x0, double y0, double x1, double y1, float nx, float ny, float height)
        {
            Material[] clay = { Paint(new Color(0.69f, 0.41f, 0.28f)), Paint(new Color(0.62f, 0.36f, 0.25f)), Paint(new Color(0.74f, 0.49f, 0.35f)) };
            float length = (float)(System.Math.Abs(x1 - x0) + System.Math.Abs(y1 - y0));
            int count = Mathf.RoundToInt(length / 0.24f);
            // En el mundo la y del núcleo va al revés. El eje del cilindro (su y) apunta hacia fuera y un poco abajo.
            Quaternion lean = Quaternion.FromToRotation(Vector3.up, new Vector3(nx, -0.24f, -ny).normalized);
            for (int i = 0; i < count; i++)
            {
                double t = (i + 0.5) / count;
                Vector3 at = session.ToWorld(x0 + (x1 - x0) * t + nx * 0.1, y0 + (y1 - y0) * t + ny * 0.1);
                Static(Shapes.Hex, at + Vector3.up * (height + (i % 3 == 1 ? 0.012f : 0f)), lean, new Vector3(0.2f, 0.36f, 0.2f), clay[(i * 7 + (int)(x0 + y0)) % 3]);
            }
        }

        /// <summary>Lona a tiras entre dos alturas, con su faldón delantero.</summary>
        private void Awning(double x0, double y0, double x1, double y1, float high, float low, Color stripe)
        {
            Material a = Paint(stripe), b = Paint(new Color(0.86f, 0.8f, 0.67f));
            float depth = (float)System.Math.Abs(y1 - y0), drop = high - low;
            // y0 es el borde alto (pared o fondo) e y1 el bajo.
            float tilt = Mathf.Atan2(drop, depth) * Mathf.Rad2Deg * (y1 > y0 ? -1f : 1f);
            int count = Mathf.Max(4, Mathf.RoundToInt((float)(x1 - x0) / 0.34f));
            float w = (float)(x1 - x0) / count;
            for (int i = 0; i < count; i++)
            {
                double x = x0 + (i + 0.5) * w;
                Material m = i % 2 == 0 ? a : b;
                Vector3 middle = session.ToWorld(x, (y0 + y1) / 2.0) + Vector3.up * ((high + low) / 2f);
                Static(Shapes.Cube, middle, Quaternion.Euler(tilt, 0f, 0f), new Vector3(w, 0.025f, Mathf.Sqrt(depth * depth + drop * drop)), m);
                Static(Shapes.Cube, session.ToWorld(x, y1) + Vector3.up * (low - 0.09f), Quaternion.identity, new Vector3(w, 0.2f - (i % 2) * 0.03f, 0.02f), m);
            }
        }

        private void Pole(double x, double y, float from, float to, float thick, Material m)
        {
            Vector3 at = session.ToWorld(x, y);
            Static(Shapes.Hex, at + Vector3.up * ((from + to) / 2f), Quaternion.identity, new Vector3(thick, to - from, thick), m);
        }

        /// <summary>Cajón con género encima: naranjas, melones, tomates...</summary>
        private void Produce(double x, double y, float top, Color fruit, float size, int seed)
        {
            Material box = Paint(new Color(0.56f, 0.44f, 0.3f)), skin = Paint(fruit), shade = Paint(fruit * 0.86f);
            Vector3 at = session.ToWorld(x, y) + Vector3.up * top;
            Static(Shapes.Cube, at + Vector3.up * 0.07f, Quaternion.Euler(0f, seed * 11 % 14 - 7, 0f), new Vector3(0.44f, 0.14f, 0.34f), box);
            for (int i = 0; i < 8; i++)
            {
                Vector3 spot = new Vector3(-0.14f + (i % 4) * 0.093f, 0.15f + (i > 5 ? 0.05f : 0f), i < 4 ? -0.07f : 0.07f);
                Static(Shapes.Ico, at + spot, Quaternion.Euler(seed * 40 + i * 70, i * 50, 0f), Vector3.one * size, i % 3 == 0 ? shade : skin);
            }
        }

        private void Market()
        {
            Material post = Paint(new Color(0.42f, 0.32f, 0.22f));
            Color red = new Color(0.66f, 0.3f, 0.23f), green = new Color(0.36f, 0.45f, 0.33f), ochre = new Color(0.76f, 0.56f, 0.28f);

            // El mostrador de la plaza: cuatro palos dentro de su propia huella, toldo y género.
            const double x0 = 114.44, y0 = 63.26, x1 = 116.96, y1 = 64.75;
            foreach (double x in new[] { x0, x1 })
            {
                Pole(x, y0, 0f, 2.3f, 0.07f, post);
                Pole(x, y1, 0f, 2.72f, 0.07f, post);
            }
            Awning(x0 - 0.12, y1 + 0.1, x1 + 0.12, y0 - 0.45, 2.74f, 2.24f, red);
            Produce(114.75, 63.5, 1.06f, new Color(0.88f, 0.52f, 0.16f), 0.11f, 1);
            Produce(115.3, 63.42, 1.06f, new Color(0.74f, 0.24f, 0.17f), 0.1f, 2);
            Produce(116.65, 63.5, 1.06f, new Color(0.55f, 0.6f, 0.28f), 0.12f, 3);
            Produce(116.62, 64.45, 1.12f, new Color(0.83f, 0.74f, 0.45f), 0.12f, 4);
            // Ristras de ajos y pimientos colgadas del palo delantero.
            for (int i = 0; i < 5; i++)
            {
                Vector3 cord = session.ToWorld(x0 + 0.5 + i * 0.4, y0 - 0.02);
                Material food = Paint(i % 2 == 0 ? new Color(0.9f, 0.86f, 0.76f) : new Color(0.62f, 0.17f, 0.12f));
                for (int k = 0; k < 5; k++)
                    Static(Shapes.Ico, cord + new Vector3(k % 2 * 0.03f - 0.015f, 2.2f - k * 0.07f, 0f), Quaternion.Euler(k * 50, i * 40, 0f), new Vector3(0.06f, 0.08f, 0.06f), food);
            }

            // Toldos de las tiendas que dan a la plaza, por encima de puertas y ventanas.
            Awning(97.25, 66.48, 99.2, 65.35, 2.98f, 2.56f, green);
            Awning(112.95, 66.48, 116.55, 65.35, 2.98f, 2.56f, ochre);
            Awning(116.8, 66.48, 118.75, 65.35, 2.98f, 2.56f, red);
        }

        /// <summary>
        /// Lavadero cubierto sobre la acequia, entre el paso del centro y el de levante: pila con losas inclinadas de
        /// lavar a los dos lados, pilares de piedra y tejado a dos aguas. Entero dentro del agua, que ya cortaba el paso.
        /// </summary>
        private void WashHouse()
        {
            Obstacle ditch = null;
            foreach (Obstacle o in session.Scenario.Pieces) if (o.Water && o.X0 < 111.0 && o.X1 > 120.0) ditch = o;
            if (ditch == null) return;
            const double x0 = 111.4, x1 = 119.0;
            double y0 = ditch.Y0 + 0.04, y1 = ditch.Y1 - 0.04;
            Material block = Paint(new Color(0.66f, 0.61f, 0.52f)), slab = Paint(new Color(0.75f, 0.71f, 0.62f));
            Material beam = Paint(new Color(0.38f, 0.28f, 0.19f)), clay = Paint(new Color(0.68f, 0.42f, 0.29f)), ridge = Paint(new Color(0.58f, 0.34f, 0.24f));
            Block(x0, y0, x1, y0 + 0.34, -1.2f, 0.4f, block);
            Block(x0, y1 - 0.34, x1, y1, -1.2f, 0.4f, block);
            Block(x0, y0, x0 + 0.34, y1, -1.2f, 0.4f, block);
            Block(x1 - 0.34, y0, x1, y1, -1.2f, 0.4f, block);
            Block(x0 + 0.34, y0 + 0.34, x1 - 0.34, y1 - 0.34, 0.1f, 0.16f, WaterMaterial());
            // Losas de lavar: del borde al agua.
            for (int i = 0; i < 9; i++)
            {
                double x = x0 + 0.75 + i * (x1 - x0 - 1.5) / 8.0;
                Static(Shapes.Cube, session.ToWorld(x, y0 + 0.42) + Vector3.up * 0.33f, Quaternion.Euler(-22f, 0f, 0f), new Vector3(0.66f, 0.07f, 0.74f), i % 2 == 0 ? slab : block);
                Static(Shapes.Cube, session.ToWorld(x, y1 - 0.42) + Vector3.up * 0.33f, Quaternion.Euler(22f, 0f, 0f), new Vector3(0.66f, 0.07f, 0.74f), i % 2 == 1 ? slab : block);
            }
            for (int i = 0; i < 4; i++)
            {
                double x = x0 + 0.17 + i * (x1 - x0 - 0.34) / 3.0;
                foreach (double y in new[] { y0 + 0.17, y1 - 0.17 })
                {
                    Block(x - 0.15, y - 0.15, x + 0.15, y + 0.15, 0.4f, 2.36f, slab);
                    Block(x - 0.2, y - 0.2, x + 0.2, y + 0.2, 2.28f, 2.38f, block);
                }
                Block(x - 0.08, y0, x + 0.08, y1, 2.38f, 2.52f, beam);
            }
            Block(x0 - 0.2, y0 + 0.08, x1 + 0.2, y0 + 0.26, 2.38f, 2.54f, beam);
            Block(x0 - 0.2, y1 - 0.26, x1 + 0.2, y1 - 0.08, 2.38f, 2.54f, beam);
            // Tejado: dos faldones con sus canales.
            double middle = (y0 + y1) / 2.0;
            const float low = 2.5f, high = 3.3f;
            float run = (float)(middle - y0) + 0.35f, tilt = Mathf.Atan2(high - low, run) * Mathf.Rad2Deg, slope = Mathf.Sqrt(run * run + (high - low) * (high - low));
            float wide = (float)(x1 - x0) + 0.7f;
            for (int side = -1; side <= 1; side += 2)
            {
                double y = middle + side * run / 2f;
                Quaternion lean = Quaternion.Euler(tilt * -side, 0f, 0f);
                Vector3 c = session.ToWorld((x0 + x1) / 2.0, y) + Vector3.up * ((low + high) / 2f + 0.06f);
                Static(Shapes.Cube, c, lean, new Vector3(wide, 0.09f, slope), clay);
                Static(Shapes.Cube, c - Vector3.up * 0.07f, lean, new Vector3(wide - 0.1f, 0.04f, slope - 0.1f), beam);
                int tiles = Mathf.RoundToInt(wide / 0.27f);
                for (int i = 0; i < tiles; i++)
                {
                    Vector3 at = c + new Vector3(-wide / 2f + (i + 0.5f) * wide / tiles, 0.04f, 0f);
                    Static(Shapes.Hex, at, lean * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.15f, slope + 0.06f, 0.15f), i % 4 == 1 ? ridge : clay);
                }
            }
            Static(Shapes.Hex, session.ToWorld((x0 + x1) / 2.0, middle) + Vector3.up * (high + 0.1f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, wide + 0.04f, 0.22f), ridge);
            // Ropa a medio lavar, cubos y un cesto sobre el pretil.
            Color[] cloth = { new Color(0.9f, 0.88f, 0.82f), new Color(0.5f, 0.58f, 0.68f), new Color(0.74f, 0.62f, 0.5f) };
            for (int i = 0; i < 5; i++)
            {
                double x = x0 + 1.2 + i * 1.3, y = i % 2 == 0 ? y0 + 0.2 : y1 - 0.2;
                Static(Shapes.Ico, session.ToWorld(x, y) + Vector3.up * 0.45f, Quaternion.Euler(0f, i * 40f, 0f), new Vector3(0.46f, 0.17f, 0.3f), Paint(cloth[i % 3]));
            }
            Material zinc = Paint(new Color(0.5f, 0.52f, 0.53f)), wicker = Paint(new Color(0.65f, 0.52f, 0.33f));
            Pole(x0 + 0.62, y1 - 0.17, 0.4f, 0.68f, 0.3f, zinc);
            Pole(x0 + 3.0, y0 + 0.17, 0.4f, 0.66f, 0.28f, zinc);
            Pole(x1 - 0.7, y1 - 0.17, 0.4f, 0.64f, 0.34f, wicker);
            // Caño que llena la pila.
            Block(x0 + 0.02, middle - 0.22, x0 + 0.32, middle + 0.22, 0.4f, 1.15f, slab);
            Static(Shapes.Hex, session.ToWorld(x0 + 0.42, middle) + Vector3.up * 0.9f, Quaternion.Euler(0f, 0f, 80f), new Vector3(0.06f, 0.26f, 0.06f), zinc);
            Pole(x0 + 0.54, middle, 0.14f, 0.88f, 0.035f, WaterMaterial());
        }

        /// <summary>Caja a cotas fijas sobre la orilla: dentro del cauce el suelo de la malla está excavado.</summary>
        private void Block(double x0, double y0, double x1, double y1, float from, float to, Material m)
        {
            Vector3 c = session.ToWorld((x0 + x1) / 2.0, (y0 + y1) / 2.0);
            Static(Shapes.Cube, c + Vector3.up * ((from + to) / 2f), Quaternion.identity, new Vector3((float)(x1 - x0), to - from, (float)(y1 - y0)), m);
        }
    }
}
