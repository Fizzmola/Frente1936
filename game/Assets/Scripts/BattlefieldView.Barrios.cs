using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Cada barrio de un pueblo de la galería con su revoco, su carpintería y su teja. Los modelos son los mismos: se
    /// cambian los tintes de unos pocos materiales compartidos, sin tocar el trazado ni las texturas.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private struct Barrio
        {
            public Color[] Revoco;
            public Color[] Madera;
            public Color Teja, Piedra;
        }

        private static Color Tinte(float r, float g, float b) { return new Color(r, g, b); }

        // Tintes que multiplican la textura del modelo: 1 la deja como está.
        private static readonly Dictionary<string, Barrio> barrios = new Dictionary<string, Barrio>
        {
            // Cal limpia y tonos crema, carpintería oscura de nogal: las casas buenas.
            { "Plaza", new Barrio { Revoco = new[] { Tinte(1f, 0.99f, 0.95f), Tinte(1f, 0.93f, 0.78f), Tinte(0.98f, 0.86f, 0.72f) }, Madera = new[] { Tinte(0.72f, 0.58f, 0.48f), Tinte(0.62f, 0.52f, 0.45f) }, Teja = Tinte(1f, 1f, 1f), Piedra = Tinte(1.0f, 0.98f, 0.93f) } },
            // Almagre y ocre de obra ferroviaria, puertas verdes.
            { "Estacion", new Barrio { Revoco = new[] { Tinte(0.98f, 0.85f, 0.62f), Tinte(0.93f, 0.72f, 0.58f), Tinte(0.97f, 0.92f, 0.82f) }, Madera = new[] { Tinte(0.52f, 0.68f, 0.52f), Tinte(0.70f, 0.62f, 0.50f) }, Teja = Tinte(1f, 0.90f, 0.86f), Piedra = Tinte(0.96f, 0.93f, 0.90f) } },
            // Barro y vino: revocos pardos y rojizos.
            { "Bodega", new Barrio { Revoco = new[] { Tinte(0.90f, 0.76f, 0.62f), Tinte(0.86f, 0.68f, 0.56f), Tinte(0.95f, 0.87f, 0.74f) }, Madera = new[] { Tinte(0.74f, 0.48f, 0.42f), Tinte(0.66f, 0.56f, 0.48f) }, Teja = Tinte(0.92f, 0.82f, 0.76f), Piedra = Tinte(0.95f, 0.86f, 0.76f) } },
            // Encalado azulado y ventanas añiles contra las moscas, junto al agua.
            { "Huerta", new Barrio { Revoco = new[] { Tinte(0.97f, 0.99f, 1f), Tinte(0.88f, 0.94f, 1f), Tinte(1f, 0.98f, 0.92f) }, Madera = new[] { Tinte(0.48f, 0.62f, 0.78f), Tinte(0.56f, 0.70f, 0.66f) }, Teja = Tinte(0.96f, 0.94f, 0.88f), Piedra = Tinte(0.93f, 0.96f, 0.92f) } },
            // Tapial y paja: dorados, madera gris sin pintar.
            { "Era", new Barrio { Revoco = new[] { Tinte(0.96f, 0.84f, 0.60f), Tinte(0.90f, 0.78f, 0.56f), Tinte(0.98f, 0.90f, 0.72f) }, Madera = new[] { Tinte(0.86f, 0.84f, 0.80f), Tinte(0.76f, 0.72f, 0.66f) }, Teja = Tinte(1f, 0.94f, 0.82f), Piedra = Tinte(1f, 0.94f, 0.80f) } },
            // Casas viejas del borde: cal gastada, piedra gris.
            { "Masada", new Barrio { Revoco = new[] { Tinte(0.84f, 0.82f, 0.77f), Tinte(0.90f, 0.86f, 0.78f), Tinte(0.78f, 0.74f, 0.68f) }, Madera = new[] { Tinte(0.70f, 0.68f, 0.66f), Tinte(0.60f, 0.52f, 0.46f) }, Teja = Tinte(0.86f, 0.84f, 0.80f), Piedra = Tinte(0.88f, 0.89f, 0.90f) } },
        };

        private readonly Dictionary<(Material, string, int), Material> tenidos = new Dictionary<(Material, string, int), Material>();

        private void Tenir(GameObject casa, Dressing d)
        {
            double x = (d.X0 + d.X1) / 2.0, y = (d.Y0 + d.Y1) / 2.0, cerca = double.MaxValue;
            string nombre = null;
            foreach (Sector s in session.Sim.World.Sectors)
            {
                double q = (s.X - x) * (s.X - x) + (s.Y - y) * (s.Y - y);
                if (q >= cerca || !barrios.ContainsKey(s.Name)) continue;
                cerca = q;
                nombre = s.Name;
            }
            if (nombre == null) return;
            Barrio b = barrios[nombre];
            // Reparto fijo por posición: el mismo pueblo en cada partida, sin gastar el azar de la vista.
            int dado = Mathf.Abs(Mathf.RoundToInt((float)(d.X0 * 13.7 + d.Y0 * 31.3)));
            foreach (Renderer r in casa.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                bool cambia = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    string m = ms[i].name.ToLowerInvariant();
                    int tono = 0;
                    Color t;
                    if (m == "cal" || m.StartsWith("cal.") || m.StartsWith("cal ")) { tono = dado % b.Revoco.Length; t = b.Revoco[tono]; }
                    else if (m.StartsWith("madera")) { tono = dado / 3 % b.Madera.Length; t = b.Madera[tono]; }
                    else if (m.StartsWith("teja")) t = b.Teja;
                    else if (m.StartsWith("piedra") || m.StartsWith("caliza")) t = b.Piedra;
                    else continue;
                    var clave = (ms[i], nombre, tono);
                    Material copia;
                    if (!tenidos.TryGetValue(clave, out copia))
                    {
                        copia = new Material(ms[i]);
                        Color c = ms[i].color;
                        copia.color = new Color(c.r * t.r, c.g * t.g, c.b * t.b, c.a);
                        tenidos[clave] = copia;
                    }
                    ms[i] = copia;
                    cambia = true;
                }
                if (cambia) r.sharedMaterials = ms;
            }
        }
    }
}
