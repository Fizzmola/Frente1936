using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Zoom de los mapas a pantalla grande (táctico, de tiro y despliegue). Se abren cerca del soldado y no con el
    /// mapa entero: en uno de varios kilómetros no se distinguía nada. Rueda: acercar o alejar donde está el ratón;
    /// botón derecho: arrastrar; y botones para quien juegue sin rueda.
    /// </summary>
    public sealed partial class Hud
    {
        /// <summary>Metros que se ven de lado a lado (por el lado corto) al abrir el mapa táctico.</summary>
        private const float TacticalMetres = 420f;
        /// <summary>Lo mismo en el despliegue, donde hay que ver dónde está cada escuadra.</summary>
        private const float DeployMetres = 700f;
        /// <summary>Píxeles por metro con el mapa acercado del todo.</summary>
        private const float LensMax = 8f;

        private string lensKey;
        private int lensFrame = -10;
        private float lensK;
        /// <summary>Punto del mapa en el centro del recuadro, en metros.</summary>
        private Vector2 lensAt;
        /// <summary>El jugador ha movido el mapa: deja de seguir al soldado.</summary>
        private bool lensFree;
        private bool lensDragging;
        private Vector2 lensMouse;

        /// <summary>
        /// Atiende la rueda y el arrastre, y devuelve dónde queda el mapa entero respecto a la esquina del recuadro.
        /// metres: lo que se ve al abrir; 0, el mapa entero. cx, cy: lo que se sigue mientras no se mueva a mano.
        /// </summary>
        private Rect Lens(string key, Rect win, float metres, double cx, double cy, out float k)
        {
            World world = session.Sim.World;
            float w = (float)world.Width, h = (float)world.Height;
            float fit = Mathf.Min(win.width / w, win.height / h), top = Mathf.Max(fit, LensMax);
            if (key != lensKey || Time.frameCount > lensFrame + 2)
            {
                lensKey = key;
                lensK = metres > 0f ? Mathf.Min(win.width, win.height) / metres : fit;
                lensFree = false;
                lensDragging = false;
            }
            lensFrame = Time.frameCount;
            lensK = Mathf.Clamp(lensK, fit, top);
            if (!lensFree) lensAt = new Vector2((float)cx, (float)cy);
            LensClamp(win, w, h);
            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && win.Contains(e.mousePosition))
            {
                LensZoom(win, e.mousePosition, Mathf.Pow(1.07f, -e.delta.y), fit, top);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 1 && win.Contains(e.mousePosition))
            {
                lensDragging = true;
                lensMouse = e.mousePosition;
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && lensDragging)
            {
                lensAt -= (e.mousePosition - lensMouse) / lensK;
                lensMouse = e.mousePosition;
                lensFree = true;
                e.Use();
            }
            else if (e.rawType == EventType.MouseUp && e.button == 1) lensDragging = false;
            LensClamp(win, w, h);
            k = lensK;
            return new Rect(win.width / 2f - lensAt.x * k, win.height / 2f - lensAt.y * k, w * k, h * k);
        }

        /// <summary>Acerca o aleja sin mover el punto del mapa que está bajo el ratón.</summary>
        private void LensZoom(Rect win, Vector2 mouse, float factor, float fit, float top)
        {
            Vector2 off = mouse - win.center;
            float next = Mathf.Clamp(lensK * factor, fit, top);
            Vector2 under = lensAt + off / lensK;
            lensK = next;
            // Con el ratón en el centro se sigue al soldado; si no, el mapa se queda donde se ha puesto.
            if (off == Vector2.zero) return;
            lensAt = under - off / next;
            lensFree = true;
        }

        /// <summary>Sin salirse por los bordes; si un lado cabe entero, queda centrado.</summary>
        private void LensClamp(Rect win, float w, float h)
        {
            float hx = win.width / 2f / lensK, hy = win.height / 2f / lensK;
            lensAt.x = hx * 2f >= w ? w / 2f : Mathf.Clamp(lensAt.x, hx, w - hx);
            lensAt.y = hy * 2f >= h ? h / 2f : Mathf.Clamp(lensAt.y, hy, h - hy);
        }

        /// <summary>Botones de zoom en la esquina del recuadro. Van antes que el clic del mapa, que no debe recibirlos.</summary>
        private void LensButtons(Rect win, bool own)
        {
            World world = session.Sim.World;
            float fit = Mathf.Min(win.width / (float)world.Width, win.height / (float)world.Height), top = Mathf.Max(fit, LensMax);
            float x = win.xMax - 48f, y = win.y + 8f;
            if (LensButton(new Rect(x, y, 40f, 34f), "+")) LensZoom(win, win.center, 1.5f, fit, top);
            if (LensButton(new Rect(x, y + 38f, 40f, 34f), "−")) LensZoom(win, win.center, 1f / 1.5f, fit, top);
            if (LensButton(new Rect(x - 74f, y, 70f, 34f), "Todo")) { lensK = fit; lensFree = true; }
            if (own && LensButton(new Rect(x - 74f, y + 38f, 70f, 34f), "A mí"))
            {
                lensK = Mathf.Clamp(Mathf.Min(win.width, win.height) / TacticalMetres, fit, top);
                lensFree = false;
            }
            Rect tip = new Rect(win.x + 8f, win.yMax - 28f, 330f, 20f);
            Look.Fill(tip, new Color(0.05f, 0.045f, 0.04f, 0.78f));
            Look.Text(tip, "Rueda: acercar y alejar · botón derecho: mover", CenterTiny(), Look.Paper);
            // Escala.
            float metres = lensK > 3f ? 20f : lensK > 1f ? 50f : lensK > 0.4f ? 200f : 500f;
            Look.Fill(new Rect(win.xMax - 16f - metres * lensK, win.yMax - 12f, metres * lensK, 2f), Look.Paper);
            Look.Text(new Rect(win.xMax - 96f, win.yMax - 32f, 80f, 18f), (int)metres + " m", Look.RightMid(Look.Tiny), Look.Paper);
        }

        private bool LensButton(Rect r, string label)
        {
            bool over = r.Contains(Event.current.mousePosition);
            Look.Fill(r, over ? Look.Gold : new Color(0.05f, 0.045f, 0.04f, 0.88f));
            Look.Frame(r, Look.PaperDim, 1f);
            Look.Text(r, label, CenterBold(), over ? Look.Ink : Look.Paper);
            if (!GUI.Button(r, "", GUIStyle.none)) return false;
            Look.PlayClick();
            return true;
        }

        /// <summary>Hacia dónde mira el soldado que se sigue, encima de su punto.</summary>
        private void LensHeading(Rect win, Rect map, float k, Soldier me)
        {
            if (me == null) return;
            float x = win.x + map.x + (float)me.X * k, y = win.y + map.y + (float)me.Y * k, heading = Mathf.Atan2((float)me.LookX, -(float)me.LookY) * Mathf.Rad2Deg;
            if (!win.Contains(new Vector2(x, y))) return;
            Look.Arrow(x, y, 12f, heading, Look.Ink);
            Look.Arrow(x, y, 9f, heading, Look.Gold);
        }

        /// <summary>Los objetivos que no caben se señalan en el borde, hacia donde quedan. Coordenadas del recuadro.</summary>
        private void EdgeSectors(float left, float top, float k, float w, float h)
        {
            World world = session.Sim.World;
            edges.Clear();
            for (int i = 0; i < world.Sectors.Length; i++)
            {
                Sector s = world.Sectors[i];
                float x = left + (float)s.X * k, y = top + (float)s.Y * k;
                if (!s.Active || x > 0f && y > 0f && x < w && y < h) continue;
                float dx = x - w / 2f, dy = y - h / 2f;
                float across = (w / 2f - 12f) / Mathf.Max(0.001f, Mathf.Abs(dx)), down = (h / 2f - 12f) / Mathf.Max(0.001f, Mathf.Abs(dy));
                float shrink = Mathf.Min(across, down);
                x = w / 2f + dx * shrink;
                y = h / 2f + dy * shrink;
                // Dos objetivos en la misma dirección: el segundo se corre por el borde.
                bool vertical = across < down;
                for (int guard = 0; guard < 8; guard++)
                {
                    bool busy = false;
                    foreach (Vector2 q in edges) busy |= Mathf.Abs(q.x - x) + Mathf.Abs(q.y - y) < 19f;
                    if (!busy) break;
                    if (vertical) y += y > h / 2f ? -20f : 20f;
                    else x += x > w / 2f ? -20f : 20f;
                }
                edges.Add(new Vector2(x, y));
                Look.Disc(x, y, 9.5f, Look.Ink);
                Look.Disc(x, y, 8f, SectorColor(s, 0.95f));
                Look.Text(new Rect(x - 10f, y - 10f, 20f, 20f), Tag(s), CenterTiny(), Color.white);
            }
        }
    }
}
