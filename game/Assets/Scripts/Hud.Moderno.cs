using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Avisos y marcas propios de los mapas v2.</summary>
    public sealed partial class Hud
    {
        /// <summary>Avisos de puntos de reunión e incendios. Verdadero si el suceso era de estos.</summary>
        private bool OnModern(GameEvent e, int me)
        {
            if (e.Type == GameEvent.HouseOnFire)
            {
                if (me >= 0 && Vector3.Distance(session.PositionOf(me), session.ToWorld(e.X, e.Y)) < 80f) Tell("¡Arde una casa cerca! Sal si estás dentro", new Color(1f, 0.6f, 0.3f));
                return true;
            }
            if (e.Type != GameEvent.RallyBuilt && e.Type != GameEvent.RallyLost && e.Type != GameEvent.RallyPlaced) return false;
            if (e.Type == GameEvent.RallyPlaced || me < 0) return true;
            Soldier s = session.Sim.Soldiers[me];
            // El que lo levanta viene por su número; el perdido, por bando y escuadra.
            Soldier by = e.Type == GameEvent.RallyBuilt ? session.Sim.Soldiers[e.A] : null;
            if ((by != null ? by.Side : e.A) != s.Side || (by != null ? by.SquadIndex : e.B) != s.SquadIndex) return true;
            if (e.Type == GameEvent.RallyBuilt) Tell("Punto de reunión listo: tu escuadra vuelve por ahí", Look.Good);
            else Tell("Tu escuadra ha perdido el punto de reunión", new Color(1f, 0.75f, 0.5f));
            return true;
        }

        private float nextCall;

        /// <summary>Lo que grita tu escuadra, escrito: todavía no hay voces grabadas con licencia.</summary>
        private void Calls(GameEvent e)
        {
            Soldier[] all = session.Sim.Soldiers;
            int me = rig.Subject();
            if (Time.time < nextCall || Prefs.Hud == 2 || me < 0 || session.InMenu) return;
            bool spotted = e.Type == GameEvent.Spotted;
            if (!spotted && e.Type != GameEvent.Reload && e.Type != GameEvent.GrenadeThrown && e.Type != GameEvent.Death && e.Type != GameEvent.Revived) return;
            int id = spotted ? e.B : e.A;
            if (id < 0 || id >= all.Length || id == me) return;
            Soldier s = all[id], mine = all[me];
            if (s.Side != mine.Side || s.SquadIndex != mine.SquadIndex) return;
            double away = System.Math.Sqrt((s.X - mine.X) * (s.X - mine.X) + (s.Y - mine.Y) * (s.Y - mine.Y));
            // De recargar solo se avisa al que está al lado.
            if (away > (e.Type == GameEvent.Reload ? 12.0 : 45.0)) return;
            string what = spotted ? "¡Enemigo a la vista!" : e.Type == GameEvent.Reload ? "¡Recargo, cúbreme!" : e.Type == GameEvent.GrenadeThrown ? "¡Va granada!" : e.Type == GameEvent.Revived ? "¡Arriba, estoy bien!" : "¡Me han dado!";
            nextCall = Time.time + (e.Type == GameEvent.Death ? 3f : 5f);
            Tell(ClassName[s.Kind] + ": " + what, e.Type == GameEvent.Death ? new Color(1f, 0.6f, 0.5f) : Look.Paper);
        }

        /// <summary>Lo que está pasando con las manos: arma apoyada, arrastrando, y dónde queda el punto de reunión.</summary>
        private void ModernPrompts(Simulation sim, Soldier me)
        {
            if (input.Busy) return;
            float x = width / 2f, y = height / 2f;
            if (me.Dragging >= 0) Look.Text(new Rect(x - 200f, y + 84f, 400f, 20f), "ARRASTRANDO A UN COMPAÑERO", CenterTiny(), Look.Gold);
            else if (sim.Rested(me) && !rig.ScopeActive) Look.Text(new Rect(x - 100f, y + 84f, 200f, 20f), "ARMA APOYADA", CenterTiny(), Look.PaperDim);
            if (input.Choosing) Look.Text(new Rect(x - 260f, y + 108f, 520f, 20f), "ELIGE SOLDADO · 1-9 su puesto en la escuadra · suelta para el siguiente", CenterTiny(), Look.Gold);
            Rally r = sim.RallyOf(me.Side, me.SquadIndex);
            if (r == null || Prefs.Hud == 2) return;
            Vector3 at = session.ToWorld(r.X, r.Y) + Vector3.up * 2.9f, p = rig.OnScreen(at);
            if (p.z <= 0f) return;
            float away = Vector3.Distance(at, session.PositionOf(me.Id)), px = p.x / scale, py = p.y / scale;
            // Donde se apunta no se pinta nada encima.
            float alpha = Mathf.Clamp01((new Vector2(px - x, py - y).magnitude - 40f) / 80f) * 0.85f;
            Color c = new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, alpha);
            Look.Arrow(px, py, 8f, 0f, new Color(0f, 0f, 0f, alpha * 0.6f));
            Look.Arrow(px, py, 6f, 0f, c);
            string text = r.Built ? "Reunión · " + Mathf.RoundToInt(away) + " m · quedan " + r.Uses : "Por construir " + Mathf.RoundToInt((float)r.Progress / Rally.WorkTicks * 100f) + " %";
            Look.Text(new Rect(px - 110f, py + 8f, 220f, 18f), text, CenterTiny(), c);
        }

        private Texture2D vignette;

        /// <summary>Bajo fuego o malherido, la vista se cierra por los bordes, sin cortes.</summary>
        private void Pressure(float suppression, float pain)
        {
            float force = Mathf.Max(Mathf.Clamp01(suppression * 1.1f - 0.08f), pain * 0.8f);
            if (force <= 0.01f) return;
            if (vignette == null)
            {
                const int n = 96;
                vignette = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                Color[] dots = new Color[n * n];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float u = (i + 0.5f) / n * 2f - 1f, v = (j + 0.5f) / n * 2f - 1f, k = Mathf.Clamp01((Mathf.Sqrt(u * u + v * v) - 0.55f) / 0.8f);
                        dots[j * n + i] = new Color(1f, 1f, 1f, k * k * (3f - 2f * k));
                    }
                vignette.SetPixels(dots);
                vignette.Apply();
            }
            Color old = GUI.color;
            GUI.color = new Color(0.22f * pain, 0f, 0f, 0.85f * force);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), vignette);
            GUI.color = old;
        }

        /// <summary>Recién caído en un mapa v2: con quién se sigue, sin tapar la batalla.</summary>
        private void HandOver()
        {
            if (session.Seat == null || session.Seat.HandOverTick < 0 || session.Seat.SoldierId >= 0) return;
            int mate = session.Seat.Mate(session.Sim);
            string who = mate < 0 ? "tu escuadra" : ClassName[session.Sim.Soldiers[mate].Kind].ToLower();
            Rect r = new Rect(width / 2f - 230f, height * 0.62f, 460f, 72f);
            Look.Glass(r, 14f, 0.7f);
            Look.Text(new Rect(r.x, r.y + 6f, r.width, 38f), "HAS CAÍDO · sigues con " + who, CenterHeading(), Look.Paper);
            Look.Text(new Rect(r.x, r.y + 46f, r.width, 20f), Keys.Name(Act.NextSoldier) + ": ya · " + Keys.Name(Act.NextSoldier) + " + número: elegir compañero", CenterTiny(), Look.PaperDim);
        }
    }
}
