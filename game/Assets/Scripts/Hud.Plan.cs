using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// F03-031: planta y leyenda comunes al minimapa, al despliegue y al mapa táctico. Las tres vistas dibujan
    /// el mismo plano con los mismos colores; solo cambian el tamaño y cuánto detalle cabe.
    /// Lo que se ve lo decide <see cref="TacticalPicture"/> en el núcleo: del enemigo, solo lo que sabe el soldado.
    /// </summary>
    public sealed partial class Hud
    {
        // Colores de la planta, iguales en las tres vistas.
        private static readonly Color PlanGround = new Color(0.5f, 0.43f, 0.3f, 0.95f);
        private static readonly Color PlanTall = new Color(0.2f, 0.17f, 0.13f, 0.95f);
        private static readonly Color PlanLow = new Color(0.34f, 0.29f, 0.2f, 0.85f);
        private static readonly Color PlanWater = new Color(0.20f, 0.39f, 0.48f, 0.95f);
        private static readonly Color PlanBridge = new Color(0.70f, 0.62f, 0.43f, 0.95f);
        private static readonly Color PlanRelief = new Color(0.70f, 0.65f, 0.47f, 0.22f);
        private static readonly Color PlanClosed = new Color(0.9f, 0.5f, 0.15f, 0.95f);
        private static readonly Color PlanOpen = new Color(0.55f, 0.95f, 0.55f, 0.95f);
        private static readonly Color PlanInactive = new Color(0.4f, 0.4f, 0.4f, 0.28f);
        private static readonly Color PlanOrder = Look.Gold;
        private static readonly Color PlanPlan = new Color(0.92f, 0.87f, 0.74f, 0.55f);

        /// <summary>Qué y cómo dibuja la planta.</summary>
        private struct PlanView
        {
            /// <summary>Esquina superior izquierda del plano y píxeles por metro.</summary>
            public Rect Area;
            public float K;
            /// <summary>Despliegue y mapa táctico: más grande, con sectores inactivos, marcas de escuadra y rótulos.</summary>
            public bool Large;
            /// <summary>Bando de quien mira; -1 si observa la batalla (ve los dos).</summary>
            public int Side;
            /// <summary>Soldado que se sigue (dorado) o -1.</summary>
            public int Subject;
            /// <summary>Sector bajo el ratón, resaltado; -1 ninguno.</summary>
            public int Hover;
            /// <summary>Lado del recuadro si el plano se ve recortado (minimapa); 0 si se ve entero.</summary>
            public float Window;

            /// <summary>Tamaño del recuadro en los mapas grandes con zoom; cero si se ve entero.</summary>
            public Vector2 View;

            public bool Outside(float x, float y, float margin)
            {
                float w = View.x > 0f ? View.x : Window, h = View.x > 0f ? View.y : Window;
                return w > 0f && (x < -margin || y < -margin || x > w + margin || y > h + margin);
            }

            /// <summary>Una pieza que cae fuera del recuadro no se dibuja.</summary>
            public bool Hides(Rect r)
            {
                float w = View.x > 0f ? View.x : Window, h = View.x > 0f ? View.y : Window;
                return w > 0f && (r.xMax < 0f || r.yMax < 0f || r.x > w || r.y > h);
            }

            public float X(double x) { return Area.x + (float)x * K; }
            public float Y(double y) { return Area.y + (float)y * K; }
        }

        /// <summary>Color de un sector según de quién es (Control &lt; 0 es del bando 0).</summary>
        private static Color SectorColor(Sector s, float alpha)
        {
            if (!s.Active) return PlanInactive;
            Color c = s.Owner < 0 ? Look.Neutral : Look.Side[s.Owner];
            c.a = alpha;
            return c;
        }

        /// <summary>Color del bando hacia el que se inclina el control, o el neutral.</summary>
        private static Color LeaningColor(Sector s)
        {
            int side = TacticalPicture.Leaning(s);
            return side < 0 ? Look.Neutral : Look.Side[side];
        }

        private void Plan(PlanView v)
        {
            Simulation sim = session.Sim;
            World world = sim.World;
            float minimum = v.Large ? 2f : 1.5f;
            if (v.Large)
            {
                Look.Fill(new Rect(v.Area.x, v.Area.y, (float)world.Width * v.K, (float)world.Height * v.K), PlanGround);
                foreach (Mesa m in world.Mesas)
                {
                    foreach (double radius in new[] { m.Base, (m.Base + m.Top) / 2.0, m.Top })
                    {
                        float r = (float)radius * v.K;
                        Look.Fill(new Rect(v.X(m.X) - r, v.Y(m.Y) - r, r * 2f, r * 2f), PlanRelief);
                    }
                }
            }
            if (GameSession.MediterraneanVillage(session.Scenario))
                foreach (StreetSegment street in world.Streets)
                    if (street.Area == "exterior") Look.PlanStreet(street, v.Area.x, v.Area.y, v.K);
            if (world.Plantas.Length > 0)
                GUI.DrawTexture(new Rect(v.Area.x, v.Area.y, (float)world.Width * v.K, (float)world.Height * v.K), BattlefieldView.PuebloPlan(world));
            // Los edificios huecos de la galería salen por su huella: sus miles de paredes no caben en el plano.
            foreach (Dressing d in session.Scenario.Dresses)
                if (d.Hollow) Look.Fill(new Rect(v.X(d.X0), v.Y(d.Y0), Mathf.Max(minimum, (float)(d.X1 - d.X0) * v.K), Mathf.Max(minimum, (float)(d.Y1 - d.Y0) * v.K)), PlanTall);
            foreach (Obstacle o in world.Obstacles)
            {
                if (o.Unseen) continue;
                if (o.Points != null) continue;
                if (o.Open && !o.PedestrianOnly) continue;
                Color tone = o.Water ? PlanWater : o.PedestrianOnly ? PlanBridge : o.Tall ? PlanTall : PlanLow;
                Rect body = new Rect(v.X(o.X0), v.Y(o.Y0), Mathf.Max(minimum, (float)(o.X1 - o.X0) * v.K), Mathf.Max(minimum, (float)(o.Y1 - o.Y0) * v.K));
                if (!v.Hides(body)) Look.Fill(body, tone);
            }
            if (v.Large && world.Houses.Length == 6 && session.Scenario.Name.StartsWith("Pueblo de pruebas", System.StringComparison.Ordinal))
            {
                PlanLandmark(v, 82, 80, "Iglesia");
                PlanLandmark(v, 104, 20, "Escuela");
                PlanLandmark(v, 104, 108, "Ayuntamiento");
                PlanLandmark(v, 136, 140, "Puesto de Socorro");
            }
            // Con el mapa muy alejado los rótulos se amontonan y tapan los sectores: salen al acercarlo.
            if (v.Large && v.K > 0.6f)
                foreach (var landmark in session.Scenario.Landmarks)
                {
                    // El sector ya escribe su letra y su nombre: un rótulo en el mismo sitio los taparía.
                    bool covered = false;
                    foreach (Sector s in world.Sectors) covered |= System.Math.Abs(s.X - landmark.X) < 12.0 && System.Math.Abs(s.Y - landmark.Y) < 6.0;
                    if (!covered) PlanLandmark(v, landmark.X, landmark.Y, landmark.Name);
                }
            // Pasos: barricada en pie = cerrado (naranja macizo); rota = abierto (marco verde).
            foreach (Barricade bar in world.Barricades)
            {
                Rect r = new Rect(v.X(bar.Body.X0), v.Y(bar.Body.Y0), Mathf.Max(minimum + 1f, (float)(bar.Body.X1 - bar.Body.X0) * v.K), Mathf.Max(minimum + 1f, (float)(bar.Body.Y1 - bar.Body.Y0) * v.K));
                if (TacticalPicture.Passage(bar) == PassageView.Closed) Look.Fill(r, PlanClosed);
                else Look.Frame(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), PlanOpen, v.Large ? 2f : 1f);
            }
            // Revisión 5: muros y vallas destructibles; el minimapa sigue su estado (abierto en verde).
            foreach (Breakable brk in world.Breakables)
            {
                Rect r = new Rect(v.X(brk.Body.X0), v.Y(brk.Body.Y0), Mathf.Max(minimum, (float)(brk.Body.X1 - brk.Body.X0) * v.K), Mathf.Max(minimum, (float)(brk.Body.Y1 - brk.Body.Y0) * v.K));
                if (v.Hides(r)) continue;
                int st = brk.State;
                if (st == Breakable.Destroyed) Look.Frame(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), PlanOpen, 1f);
                else Look.Fill(r, st == Breakable.Partial || !brk.Wall ? new Color(0.55f, 0.5f, 0.42f, 0.7f) : new Color(0.35f, 0.32f, 0.28f, 0.95f));
            }
            // Zonas exclusivas de cada bando.
            foreach (double[] z in world.SafeZones)
            {
                Color c = Look.Side[(int)z[3]];
                c.a = 0.14f;
                float r = (float)z[2] * v.K;
                if (v.Outside(v.X(z[0]), v.Y(z[1]), r)) continue;
                Look.Disc(v.X(z[0]), v.Y(z[1]), r, c);
                c.a = 0.8f;
                Look.Ring(v.X(z[0]), v.Y(z[1]), r, c);
            }
            foreach (Mine m in session.Sim.Mines)
            {
                if (v.Side >= 0 && m.Side != v.Side || v.Outside(v.X(m.X), v.Y(m.Y), 4f)) continue;
                Look.Disc(v.X(m.X), v.Y(m.Y), v.Large ? 4f : 3f, Look.Ink);
                Look.Disc(v.X(m.X), v.Y(m.Y), v.Large ? 2.5f : 1.8f, Look.Bad);
            }
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < world.Sectors.Length; i++)
            {
                Sector s = world.Sectors[i];
                if (!s.Active && !v.Large) continue;
                float r = (float)s.Radius * v.K;
                Rect box = new Rect(v.X(s.X) - r, v.Y(s.Y) - r, r * 2f, r * 2f);
                if (v.Outside(v.X(s.X), v.Y(s.Y), r)) continue;
                Look.Disc(v.X(s.X), v.Y(s.Y), r, SectorColor(s, v.Large ? 0.34f : 0.26f));
                Look.Ring(v.X(s.X), v.Y(s.Y), r, SectorColor(s, 0.9f));
                if (s.Active && TacticalPicture.Contested(sim, s))
                {
                    // Disputado: marco que parpadea con el color de quien va ganando.
                    Color c = LeaningColor(s);
                    c.a = 0.35f + 0.6f * blink;
                    Look.Ring(v.X(s.X), v.Y(s.Y), r + 3f, c);
                    Look.Ring(v.X(s.X), v.Y(s.Y), r + 5f, c);
                }
                if (i == v.Hover) Look.Frame(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), Look.Gold, 2f);
                if (v.Large)
                {
                    Look.Text(new Rect(v.X(s.X) - 20f, v.Y(s.Y) - 16f, 40f, 28f), Tag(s), CenterHeading(), Color.white);
                    // Cuánto control tiene quien va ganando.
                    if (s.Active) Look.Bar(new Rect(v.X(s.X) - 18f, v.Y(s.Y) + 12f, 36f, 4f), Mathf.Abs((float)s.Control), LeaningColor(s));
                    Look.Text(new Rect(v.X(s.X) - 60f, v.Y(s.Y) + 18f, 120f, 18f), s.Name.ToUpper(), CenterTiny(), Look.Paper);
                }
                else Look.Text(new Rect(v.X(s.X) - 10f, v.Y(s.Y) - 10f, 20f, 20f), Tag(s), CenterTiny(), Color.white);
            }
            bool spectator = v.Side < 0;
            Soldier subject = v.Subject >= 0 ? sim.Soldiers[v.Subject] : null;
            // Órdenes: línea de puntos de cada escuadra propia a su sector; dorada si es la tuya.
            foreach (Squad q in sim.Squads)
            {
                if (q.AliveCount == 0 || (!spectator && q.Side != v.Side)) continue;
                bool mine = subject != null && q.Side == subject.Side && q.Index == subject.SquadIndex;
                if (!mine && !v.Large) continue;
                if (q.Following || q.SectorIndex < 0 || q.SectorIndex >= world.Sectors.Length) continue;
                Sector target = world.Sectors[q.SectorIndex];
                Color c = mine ? PlanOrder : PlanPlan;
                if (!mine && spectator) c = new Color(Look.Side[q.Side].r, Look.Side[q.Side].g, Look.Side[q.Side].b, 0.55f);
                DottedLine(v.X(q.CenterX), v.Y(q.CenterY), v.X(target.X), v.Y(target.Y), v.Large ? 7f : 5f, mine ? (v.Large ? 4f : 3f) : 2f, c);
            }
            // Soldados propios (o todos al observar). Los de tu escuadra, con borde; tú, en dorado.
            foreach (Soldier s in sim.Soldiers)
            {
                if (!s.Alive || s.Riding >= 0 || (!spectator && s.Side != v.Side)) continue;
                bool self = s.Id == v.Subject;
                bool squad = subject != null && !self && s.Side == subject.Side && s.SquadIndex == subject.SquadIndex;
                float size = (self ? 7f : squad ? 5f : 4f) * (v.Large ? 1.4f : 1f);
                float x = v.X(s.X), y = v.Y(s.Y);
                // En el minimapa el propio es la flecha.
                if (v.Outside(x, y, 6f) || self && v.Window > 0f) continue;
                if (v.Window > 0f) size += 1.5f;
                Look.Disc(x, y, size / 2f + 1.6f, squad ? Look.Paper : Look.Ink);
                Look.Disc(x, y, size / 2f + 0.4f, self ? Look.Gold : Look.Side[s.Side]);
            }
            // Puntos de reunión propios: tienda ámbar el de tu escuadra, del color del bando los demás; a medio montar, apagada.
            foreach (Rally r in sim.Rallies)
            {
                if (!spectator && r.Side != v.Side) continue;
                float x = v.X(r.X), y = v.Y(r.Y), size = v.Large ? 10f : 7f;
                if (v.Outside(x, y, 6f)) continue;
                Color c = subject != null && r.Squad == subject.SquadIndex ? Look.Gold : Look.Side[r.Side];
                c.a = r.Built ? 1f : 0.45f;
                Look.Arrow(x, y, size + 2f, 0f, Look.Ink);
                Look.Arrow(x, y, size, 0f, c);
            }
            foreach (HouseFire f in sim.HouseFires)
            {
                Planta p = world.Plantas[f.House];
                float x = v.X((p.X0 + p.X1) / 2.0), y = v.Y((p.Y0 + p.Y1) / 2.0);
                if (!v.Outside(x, y, 6f)) Look.Disc(x, y, v.Large ? 6f : 4.5f, new Color(1f, 0.42f, 0.10f, 0.85f));
            }
            // Vehículos: cuadrado, más pequeño cuanto menor es. Camiones: cuadrado grande del color del bando con borde oscuro.
            foreach (Vehicle truck in world.Vehicles)
            {
                if (truck.Model.Fixed)
                {
                    // El cañón de posición no se mueve de su sitio: todos saben dónde está y de quién es.
                    Color dueño = truck.Wrecked || truck.Side < 0 ? new Color(0.45f, 0.45f, 0.43f) : Look.Side[truck.Side];
                    float lado = v.Large ? 17f : 12f, cx = v.X(truck.X), cy = v.Y(truck.Y) + (v.Large ? 20f : 14f);
                    Dot(cx, cy, lado + 2f, Look.Ink);
                    Dot(cx, cy, lado, dueño);
                    Look.Text(new Rect(cx - 12f, cy - 9f, 24f, 18f), "C", CenterTiny(), Color.white);
                    continue;
                }
                if (truck.Wrecked || !spectator && truck.Side != v.Side) continue;
                float size = (v.Large ? 12f : 8f) * (truck.Model.Armed ? 1.25f : truck.Model == VehicleModel.Truck ? 1f : truck.Model == VehicleModel.Car ? 0.8f : 0.5f);
                Dot(v.X(truck.X), v.Y(truck.Y), size + 2f, Look.Ink);
                Dot(v.X(truck.X), v.Y(truck.Y), size, Look.Side[truck.Side]);
                if (truck.Model.Armed) Look.Text(new Rect(v.X(truck.X) - 12f, v.Y(truck.Y) - 9f, 24f, 18f), truck.Model.Flies ? "A" : truck.Model.Turret ? "B" : "T", CenterTiny(), Color.white);
            }
            if (spectator || subject == null) return;
            // Del adversario, solo lo que tu soldado ha visto u oído, y cada vez con menos certeza.
            Knowledge know = subject.Knowledge;
            foreach (Soldier s in sim.Soldiers)
            {
                if (s.Side == v.Side || know.Tick[s.Id] < 0 || know.Confidence[s.Id] < 0.2) continue;
                Color c = Look.Side[s.Side];
                c.a = (float)know.Confidence[s.Id];
                float size = v.Large ? 7f : 5f;
                float x = v.X(know.X[s.Id]), y = v.Y(know.Y[s.Id]);
                if (v.Outside(x, y, 6f)) continue;
                // Rombo: no se confunde con los propios aunque no se distingan los colores.
                Look.Arrow(x, y, size, 0f, new Color(0f, 0f, 0f, c.a * 0.7f));
                Look.Arrow(x, y, size - 1.6f, 0f, c);
            }
        }

        private void PlanLandmark(PlanView v, double x, double y, string name)
        {
            // Placa oscura con punto dorado: los edificios se leen sobre los tejados y no se confunden con los sectores.
            float w = 14f + 7f * name.Length;
            Rect label = new Rect(v.X(x) - w / 2f, v.Y(y) - 9f, w, 18f);
            Look.Fill(label, new Color(0.05f, 0.045f, 0.04f, 0.78f));
            Look.Fill(new Rect(label.x + 4f, label.y + 7f, 4f, 4f), Look.Gold);
            Look.Text(new Rect(label.x + 6f, label.y, label.width - 6f, label.height), name, CenterTiny(), Look.Paper);
        }

        private static void DottedLine(float x0, float y0, float x1, float y1, float step, float size, Color color)
        {
            float length = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
            int n = Mathf.Max(1, Mathf.FloorToInt(length / step));
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n;
                Dot(Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), size, color);
            }
        }

        /// <summary>
        /// Leyenda común. Al observar, los dos bandos por su nombre; si no, «tuyos» y «enemigo».
        /// columns: 1 en los mapas grandes, 2 bajo el minimapa. Devuelve la altura usada; con draw falso solo la mide.
        /// </summary>
        private float Legend(Rect area, int side, int columns, bool draw = true)
        {
            bool spectator = side < 0;
            int other = spectator ? 1 : 1 - side;
            int own = spectator ? 0 : side;
            string ownName = spectator ? SideName[0] : "Tuyos";
            string otherName = spectator ? SideName[1] : "Enemigo visto u oído";
            float row = columns == 1 ? 20f : 16f;
            float colWidth = area.width / columns;
            int index = 0;
            System.Action<string, System.Action<Rect>> entry = (label, swatch) =>
            {
                if (!draw)
                {
                    index++;
                    return;
                }
                float x = area.x + (index % columns) * colWidth;
                float y = area.y + (index / columns) * row;
                swatch(new Rect(x + 2f, y + row / 2f - 5f, 10f, 10f));
                Look.Text(new Rect(x + 18f, y, colWidth - 18f, row), label, Look.Tiny, Look.Paper);
                index++;
            };
            entry(spectator ? "Soldado que sigues" : "Tú", r => Look.Fill(r, Look.Gold));
            if (!spectator) entry("Tu escuadra", r => { Look.Fill(r, Look.Paper); Look.Fill(new Rect(r.x + 2f, r.y + 2f, 6f, 6f), Look.Side[own]); });
            entry(ownName, r => Look.Fill(new Rect(r.x + 2f, r.y + 2f, 6f, 6f), Look.Side[own]));
            if (spectator) entry(otherName, r => Look.Fill(new Rect(r.x + 2f, r.y + 2f, 6f, 6f), Look.Side[other]));
            else entry(otherName, r => Look.Frame(r, Look.Side[other], 2f));
            entry("Camión", r => { Look.Fill(r, Look.Ink); Look.Fill(new Rect(r.x + 1f, r.y + 1f, 8f, 8f), Look.Side[own]); });
            if (session.Sim.World.SafeZones.Length > 0)
            {
                entry("Tanque (T) o avión (A)", r => { Look.Fill(r, Look.Ink); Look.Fill(new Rect(r.x + 1f, r.y + 1f, 8f, 8f), Look.Side[own]); });
                entry("Zona exclusiva", r => Look.Ring(r.center.x, r.center.y, 5f, Look.Side[own]));
            }
            entry("Sector neutral", r => Look.Fill(r, new Color(Look.Neutral.r, Look.Neutral.g, Look.Neutral.b, 0.5f)));
            entry(spectator ? "Sector de " + SideName[0] : "Sector propio", r => Look.Fill(r, new Color(Look.Side[own].r, Look.Side[own].g, Look.Side[own].b, 0.5f)));
            entry(spectator ? "Sector de " + SideName[1] : "Sector enemigo", r => Look.Fill(r, new Color(Look.Side[other].r, Look.Side[other].g, Look.Side[other].b, 0.5f)));
            entry("Sector disputado", r => Look.Frame(r, Look.Neutral, 2f));
            if (session.Sim.World.Mesas.Length > 0) entry("Relieve", r => Look.Fill(r, PlanRelief));
            if (session.Scenario.Dresses.Count > 0) entry("Agua / puente", r => { Look.Fill(new Rect(r.x, r.y + 3f, 10f, 5f), PlanWater); Look.Frame(r, PlanBridge, 1f); });
            entry("Paso cerrado", r => Look.Fill(new Rect(r.x, r.y + 3f, 10f, 4f), PlanClosed));
            entry("Paso abierto", r => Look.Frame(new Rect(r.x, r.y + 2f, 10f, 6f), PlanOpen, 1f));
            entry(spectator ? "Objetivo de cada escuadra" : "Orden de tu escuadra", r => { for (int i = 0; i < 3; i++) Dot(r.x + 1f + i * 4f, r.y + 5f, 3f, PlanOrder); });
            return ((index + columns - 1) / columns) * row;
        }

        // ---- mapa táctico ---------------------------------------------------

        /// <summary>
        /// Mapa grande durante la partida (tecla reasignable, J por defecto). Muestra la planta común con la
        /// leyenda y la orden de tu escuadra. Si eres el jefe, pulsar un sector envía la escuadra allí con
        /// la misma orden que la tecla de orden al mirar el sector.
        /// </summary>
        private void TacticalMap()
        {
            Simulation sim = session.Sim;
            World world = sim.World;
            int subject = rig.Subject();
            bool controlling = input.Controlling();
            Soldier me = controlling ? sim.Soldiers[session.Seat.SoldierId] : null;
            int side = session.Seat == null ? -1 : session.Seat.Side;
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.05f, 0.045f, 0.04f, 0.6f));
            Look.Fill(new Rect(50f, 30f, 6f, 46f), Look.Accent);
            Look.Text(new Rect(70f, 24f, 900f, 40f), "MAPA TÁCTICO", Look.Title, Look.Paper);
            Look.Text(new Rect(72f, 66f, 1100f, 22f), GameSession.MapName(session.Scenario) + (side < 0 ? " · observando la batalla" : " · " + SideName[side]), Look.Small, Look.Gold);

            const float panelWidth = 320f;
            Rect win = new Rect(50f, 104f, width - panelWidth - 140f, height - 152f);
            Soldier seen = subject >= 0 && rig.Mode != ViewMode.Free ? sim.Soldiers[subject] : null;
            Vector3 eye = rig.CameraPosition;
            float k;
            Rect map = Lens("táctico", win, side < 0 ? 0f : TacticalMetres, seen != null ? seen.X : eye.x, seen != null ? seen.Y : world.Height - eye.z, out k);
            Look.Fill(new Rect(win.x - 6f, win.y - 6f, win.width + 12f, win.height + 12f), Look.Ink);

            // Sector bajo el ratón: solo los que se disputan ahora se pueden elegir.
            Vector2 mouse = Event.current.mousePosition - win.position;
            int hover = win.Contains(Event.current.mousePosition) && map.Contains(mouse) ? TacticalPicture.SectorAt(world, (mouse.x - map.x) / k, (mouse.y - map.y) / k) : -1;
            GUI.BeginGroup(win);
            Plan(new PlanView { Area = map, K = k, Large = true, Side = side, Subject = subject, Hover = hover, View = win.size });
            EdgeSectors(map.x, map.y, k, win.width, win.height);
            GUI.EndGroup();
            LensHeading(win, map, k, seen);
            LensButtons(win, seen != null);

            // Panel lateral: tu escuadra, su orden, cómo dar otra y la leyenda.
            Rect panel = new Rect(win.xMax + 30f, win.y, panelWidth, win.height);
            Look.Panel(panel);
            float x = panel.x + 16f;
            float w = panel.width - 32f;
            float y = panel.y + 12f;
            bool leader = me != null && me.Alive && (me.Role == Role.Leader || sim.Modern);
            Squad squad = me != null ? SquadOf(me) : null;
            if (squad != null)
            {
                Look.Text(new Rect(x, y, w, 22f), "ESCUADRA " + (squad.Index + 1) + " · " + squad.AliveCount + " en pie", Look.Small, Look.Paper);
                y += 24f;
                bool ordered = TacticalPicture.PlayerOrder(sim, squad);
                Look.Text(new Rect(x, y, w, 22f), TacticalPicture.OrderText(sim, squad), Look.Small, ordered ? Look.Gold : Look.PaperDim);
                y += 30f;
                if (leader)
                {
                    Look.Text(new Rect(x, y, w, 40f), "Eres el jefe: pulsa un sector en el mapa para enviar allí a tu escuadra.", Look.Tiny, Look.Paper);
                    y += 40f;
                    float bw = (w - 8f) / 2f;
                    if (Look.Button(new Rect(x, y, bw, 34f), "Conmigo (" + Keys.Name(Act.OrderFollow) + ")", false, false, Look.Tiny)) input.OrderFromMap(Simulation.OrderFollow, -1);
                    if (Look.Button(new Rect(x + bw + 8f, y, bw, 34f), "Plan (" + Keys.Name(Act.OrderPlan) + ")", false, false, Look.Tiny)) input.OrderFromMap(Simulation.OrderCancel, -1);
                    y += 44f;
                }
                else
                {
                    Look.Text(new Rect(x, y, w, 40f), "Solo el jefe (★) da órdenes. Despliega como jefe desde la pausa (Esc › Cambiar de clase).", Look.Tiny, Look.PaperDim);
                    y += 44f;
                }
            }
            else
            {
                Look.Text(new Rect(x, y, w, 40f), side < 0 ? "Observas la batalla: ves a los dos bandos." : "Sin soldado: despliega con " + Keys.Name(Act.Jump) + ".", Look.Tiny, Look.PaperDim);
                y += 44f;
            }
            Look.Fill(new Rect(x, y, w, 1f), Look.PaperDim);
            y += 10f;
            Look.Text(new Rect(x, y, w, 20f), "LEYENDA", Look.Tiny, Look.Gold);
            y += 22f;
            Legend(new Rect(x, y, w, panel.yMax - y), side, 1);
            if (Look.Button(new Rect(50f, height - 40f, 220f, 32f), "Cerrar (" + Keys.Name(Act.TacticalMap) + ")", false, false, Look.Tiny)) input.OpenMap(false);

            // Clic en un sector: la misma orden que la tecla de orden mirando el sector.
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && win.Contains(e.mousePosition))
            {
                if (hover >= 0 && leader)
                {
                    input.OrderFromMap(Simulation.OrderSector, hover);
                    Look.PlayClick();
                }
                else if (hover >= 0 && me != null) session.Say("No puede ser: solo el jefe puede dar órdenes");
                e.Use();
            }
        }
    }
}
