using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Agua de los mapas grandes de la galería: el arroyo va en un cauce excavado en la malla del terreno, sigue fuera
    /// del mapa por un valle y alimenta la acequia. El núcleo no cambia: allí el agua es un cuerpo que no se cruza
    /// salvo por los puentes. Antes la lámina quedaba 0,85 m bajo un terreno sin excavar y no se veía.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const float StreamBed = -1.1f, StreamLevel = -0.45f, DammedLevel = -0.08f;
        private readonly List<Obstacle> stream = new List<Obstacle>();

        /// <summary>Tramos enteros del cauce, sin los cortes que abren los puentes en el núcleo.</summary>
        private void FindStream(World world)
        {
            stream.Clear();
            if (!world.HasRelief || !IsGaleriaMap()) return;
            foreach (Obstacle o in session.Scenario.Pieces) if (o.Water) stream.Add(o);
        }

        private bool StreamAt(float x, float y)
        {
            foreach (Obstacle o in stream) if (x >= o.X0 && x <= o.X1 && y >= o.Y0 && y <= o.Y1) return true;
            return false;
        }

        /// <summary>
        /// Altura del terreno con el cauce. Dentro del mapa solo bajan los puntos que tienen agua en las cuatro
        /// esquinas, así la orilla queda en el borde del cuerpo del núcleo. Fuera, el último tramo sigue recto y las
        /// lomas se abren en valle a los dos lados.
        /// </summary>
        private float StreamHeight(float w, float h, float x, float z, float ground)
        {
            if (stream.Count == 0) return ground;
            float y = h - z;
            if (x >= 0f && x <= w)
            {
                float a = Mathf.Max(0f, x - 0.05f), b = Mathf.Min(w, x + 0.05f);
                bool inside = StreamAt(a, y - 0.05f) && StreamAt(b, y - 0.05f) && StreamAt(a, y + 0.05f) && StreamAt(b, y + 0.05f);
                return inside ? ground + StreamBed : ground;
            }
            float side = StreamSide(w, x, y);
            if (side >= float.MaxValue) return ground;
            return side < -0.01f ? StreamBed : Mathf.Min(ground, side * 0.28f);
        }

        /// <summary>Fuera del mapa, distancia a la orilla del tramo que sale por ese lado (negativa dentro del agua).</summary>
        private float StreamSide(float w, float x, float y)
        {
            float best = float.MaxValue;
            foreach (Obstacle o in stream)
            {
                if (x < 0f ? o.X0 > 0.01 : o.X1 < w - 0.01) continue;
                best = Mathf.Min(best, Mathf.Max((float)o.Y0 - y, y - (float)o.Y1));
            }
            return best;
        }

        /// <summary>Altura de las lomas de fuera del mapa con el valle del arroyo.</summary>
        private float OuterHeight(float w, float h, float x, float z)
        {
            return StreamHeight(w, h, x, z, Shapes.TerrainHeight(w, h, x, z, 7));
        }

        /// <summary>Ni árboles ni parcelas en el cauce y su orilla fuera del mapa.</summary>
        private bool OuterStream(float w, float h, float x, float z)
        {
            return stream.Count > 0 && (x < 0f || x > w) && StreamSide(w, x, h - z) < 3f;
        }

        private void CarveStream(Mesh terrain, float w, float h)
        {
            if (stream.Count == 0) return;
            Vector3[] v = terrain.vertices;
            for (int i = 0; i < v.Length; i++) v[i].y = StreamHeight(w, h, v[i].x, v[i].z, v[i].y);
            terrain.vertices = v;
            terrain.RecalculateNormals();
            terrain.RecalculateBounds();
        }

        /// <summary>Lámina de agua: casi a ras de orilla por encima del azud y encajada por debajo.</summary>
        private void DrawStream(float w)
        {
            double dam = double.MaxValue;
            foreach (Dressing d in session.Scenario.Dresses) if (d.Kind == "azud") dam = (d.X0 + d.X1) / 2.0;
            foreach (Obstacle o in stream)
            {
                double x0 = o.X0 <= 0.01 ? -330.0 : o.X0, x1 = o.X1 >= w - 0.01 ? w + 330.0 : o.X1;
                float level = o.X0 >= dam - 0.01 ? DammedLevel : StreamLevel;
                Vector3 c = session.ToWorld((x0 + x1) / 2.0, (o.Y0 + o.Y1) / 2.0);
                c.y = level - 0.0175f;
                Static(Shapes.Cube, c, Quaternion.identity, new Vector3((float)(x1 - x0), 0.035f, (float)(o.Y1 - o.Y0)), WaterMaterial());
            }
        }

        private static bool IsWaterwork(string kind)
        {
            return kind == "azud" || kind == "paso_agua" || kind == "partidor";
        }

        private void Waterwork(Dressing d)
        {
            if (d.Kind == "azud")
            {
                // Presa baja de sillería de orilla a orilla, con estribos y la compuerta de la toma aguas arriba.
                Slab(d.X0, d.Y0 + 0.6, d.X1, d.Y1 - 0.6, -1.25f, -0.11f, stone);
                Slab(d.X0 - 0.3, d.Y0, d.X1 + 0.3, d.Y0 + 1.1, -0.9f, 0.35f, stone);
                Slab(d.X0 - 0.3, d.Y1 - 1.1, d.X1 + 0.3, d.Y1, -0.9f, 0.35f, stone);
                return;
            }
            if (d.Kind == "partidor")
            {
                // Arqueta de reparto: la madre sigue y de aquí sale el ramal.
                const double t = 0.22;
                Slab(d.X0, d.Y0, d.X1, d.Y0 + t, -0.1f, 0.30f, stone);
                Slab(d.X0, d.Y1 - t, d.X1, d.Y1, -0.1f, 0.30f, stone);
                Slab(d.X0, d.Y0 + t, d.X0 + t, d.Y1 - t, -0.1f, 0.30f, stone);
                Slab(d.X1 - t, d.Y0 + t, d.X1, d.Y1 - t, -0.1f, 0.30f, stone);
                Slab(d.X0 + t, d.Y0 + t, d.X1 - t, d.Y1 - t, -0.1f, 0.06f, WaterMaterial());
                return;
            }
            // Paso enterrado: la acequia baja en una boquilla, cruza bajo las losas de la calle y sale por la otra.
            bool alongX = d.X1 - d.X0 > d.Y1 - d.Y0;
            Slab(d.X0, d.Y0, d.X1, d.Y1, -0.05f, 0.035f, stone);
            for (int end = 0; end < 2; end++)
            {
                if (alongX)
                {
                    double x = end == 0 ? d.X0 : d.X1 - 0.35;
                    Slab(x, d.Y0 - 0.2, x + 0.35, d.Y1 + 0.2, -0.1f, 0.34f, stone);
                }
                else
                {
                    double y = end == 0 ? d.Y0 : d.Y1 - 0.35;
                    Slab(d.X0 - 0.2, y, d.X1 + 0.2, y + 0.35, -0.1f, 0.34f, stone);
                }
            }
        }

        /// <summary>Los muros de un edificio que asoma al cauce (el molino) bajan hasta el fondo.</summary>
        private void StreamFooting(GameObject building)
        {
            if (stream.Count == 0) return;
            foreach (Renderer r in building.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.name.Contains("Muros")) continue;
                Bounds b = r.bounds;
                float h = (float)session.Sim.World.Height;
                foreach (Obstacle o in stream)
                {
                    float x0 = Mathf.Max(b.min.x, (float)o.X0), x1 = Mathf.Min(b.max.x, (float)o.X1);
                    float z0 = Mathf.Max(b.min.z, h - (float)o.Y1 - 0.3f), z1 = Mathf.Min(b.max.z, h - (float)o.Y0);
                    if (x1 - x0 < 0.1f || z1 - z0 < 0.4f) continue;
                    Static(Shapes.Cube, new Vector3((x0 + x1) / 2f, -0.6f, (z0 + z1) / 2f), Quaternion.identity, new Vector3(x1 - x0, 1.24f, z1 - z0), stone);
                }
            }
        }
    }
}
