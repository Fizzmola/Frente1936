using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// La iglesia de Berganuy. Solo se sabe que es del siglo XII, reformada en el XVIII: nave única de piedra, torre cuadrada baja
    /// con un arco por cara y puerta de medio punto son una aproximación a las parroquias pequeñas de la zona, no su retrato.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>Lo que queda a poniente del mapa del pueblo de Arén.</summary>
        private bool EnBerganuy(Planta p) { return arenOeste > 0f && p.X1 < arenOeste; }

        /// <summary>Arco de dovelas sobre la puerta, con sus jambas y el tímpano de tablas.</summary>
        private void PortadaRural(Vector3 at, Vector3 u, Vector3 outward, float ground)
        {
            float w = (float)Planta.DoorWidth / 2f, spring = ground + PuebloDoorHeight;
            Color stone = new Color(0.9f, 0.83f, 0.74f);
            Vano(8, at + outward * 0.03f, u, outward, w, spring, spring + 0.02f, new Color(0.5f, 0.4f, 0.3f));
            Rosca(at + outward * 0.09f, u, outward, w, 0.42f, spring + 0.02f, 11, stone);
            Rosca(at + outward * 0.15f, u, outward, w + 0.42f, 0.13f, spring + 0.02f, 13, Shade(stone, 0.92f));
            foreach (float e in new[] { -1f, 1f })
                for (int k = 0; k < 5; k++)
                {
                    float y = ground - 0.35f + k * (PuebloDoorHeight + 0.35f) / 5f, wide = k % 2 == 0 ? 0.5f : 0.36f;
                    obra.Box(3, at + u * (e * (w + wide / 2f)) + outward * 0.03f, u, outward, wide, 0.12f, y, y + (PuebloDoorHeight + 0.35f) / 5f - 0.012f, Shade(stone, 0.86f + 0.16f * Propio(k * 1.7, e)));
                }
        }

        private void Rosca(Vector3 at, Vector3 u, Vector3 outward, float inner, float deep, float spring, int stones, Color tone)
        {
            Vector3 o = at + Vector3.up * spring, back = outward * 0.12f;
            for (int k = 0; k < stones; k++)
            {
                float a = (k + 0.03f) * Mathf.PI / stones, b = (k + 0.97f) * Mathf.PI / stones, r = inner + deep;
                Vector3 da = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a), db = u * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                Color c = Shade(tone, 0.86f + 0.17f * Propio(k * 2.3, inner));
                obra.Quad(3, o + da * inner, o + db * inner, o + db * r, o + da * r, outward, c);
                obra.Quad(3, o + da * r, o + db * r, o + db * r - back, o + da * r - back, da + db, c);
                obra.Quad(3, o + da * inner, o + db * inner, o + db * inner - back, o + da * inner - back, -(da + db), Shade(c, 0.8f));
            }
        }

        /// <summary>Torre cuadrada de mampostería: caña ciega, imposta, cuerpo de campanas abierto por los cuatro lados y tejado a cuatro aguas.</summary>
        private void TorreRural(Vector2[] ring, float low, float eaves, Color tone)
        {
            const float thick = 0.6f, half = 0.62f;
            float floor = eaves - 3f, spring = floor + 1.55f;
            Vector2 c = Vector2.zero;
            foreach (Vector2 v in ring) c += v / ring.Length;
            Vector3 center = obra.P(c.x, c.y, 0f);
            Color stone = new Color(0.9f, 0.83f, 0.74f), bronze = new Color(0.45f, 0.34f, 0.16f);
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length], e = (b - a).normalized, m = (a + b) / 2f;
                Vector3 u = new Vector3(e.x, 0f, -e.y), outward = new Vector3(e.y, 0f, e.x), at = obra.P(m.x, m.y, 0f);
                float wide = (b - a).magnitude, pier = wide / 2f - half;
                obra.Quad(1, obra.P(a.x, a.y, low - 1.5f), obra.P(b.x, b.y, low - 1.5f), obra.P(b.x, b.y, floor), obra.P(a.x, a.y, floor), outward, tone);
                foreach (float s in new[] { -1f, 1f }) obra.Box(1, at + u * (s * (half + pier / 2f)) - outward * (thick / 2f), u, outward, pier, thick, floor, eaves, tone);
                Arco(at, u, outward, half, spring, half, eaves, thick, 1, tone, false);
                // Impostas y cornisa.
                foreach (float y in new[] { floor - 0.18f, eaves - 0.16f }) obra.Box(3, at + outward * 0.05f, u, outward, wide + 0.26f, 0.26f, y, y + 0.18f, stone);
                // Una saetera a media altura.
                float slit = low + (floor - low) * 0.55f;
                obra.Box(3, at + outward * 0.01f, u, outward, 0.5f, 0.1f, slit - 0.15f, slit + 1.15f, stone);
                obra.Quad(0, at + outward * 0.07f - u * 0.1f + Vector3.up * slit, at + outward * 0.07f + u * 0.1f + Vector3.up * slit, at + outward * 0.07f + u * 0.1f + Vector3.up * (slit + 1f), at + outward * 0.07f - u * 0.1f + Vector3.up * (slit + 1f), outward, new Color(0.05f, 0.05f, 0.05f));
                // Un faldón de teja por cara, con el alero volado.
                Vector2 oa = a + (a - c).normalized * 0.45f, ob = b + (b - c).normalized * 0.45f;
                Vector3 p = obra.P(oa.x, oa.y, eaves), q = obra.P(ob.x, ob.y, eaves), top = obra.P(c.x, c.y, eaves + 1.5f);
                obra.Tri(7, p, q, top, outward + Vector3.up * 1.4f, Color.white);
                obra.Quad(8, p, q, obra.P(b.x, b.y, eaves), obra.P(a.x, a.y, eaves), Vector3.down, new Color(0.62f, 0.5f, 0.38f));
            }
            foreach (int[] t in Triangulate(ring))
                obra.Tri(8, obra.P(ring[t[0]].x, ring[t[0]].y, floor), obra.P(ring[t[1]].x, ring[t[1]].y, floor), obra.P(ring[t[2]].x, ring[t[2]].y, floor), Vector3.up, Color.white);
            EsquinasGruesas(ring, low - 0.5f, eaves - 0.2f, false);
            Vector2 w = (ring[1] - ring[0]).normalized;
            obra.Box(8, center, new Vector3(w.x, 0f, -w.y), new Vector3(w.y, 0f, w.x), (ring[1] - ring[0]).magnitude - thick, 0.18f, spring + 0.35f, spring + 0.55f, Color.white);
            obra.Drum(0, center, 12, 0.46f, 0.38f, spring - 0.6f, spring - 0.4f, bronze, true);
            obra.Drum(0, center, 12, 0.36f, 0.24f, spring - 0.4f, spring + 0.35f, bronze, true);
            obra.Box(0, center, Vector3.right, Vector3.forward, 0.05f, 0.05f, eaves + 1.4f, eaves + 2.7f, new Color(0.1f, 0.1f, 0.1f));
            obra.Box(0, center, Vector3.right, Vector3.forward, 0.55f, 0.05f, eaves + 2.2f, eaves + 2.26f, new Color(0.1f, 0.1f, 0.1f));
        }
    }
}
