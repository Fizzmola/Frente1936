using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Interfaz de las armas de apoyo: montar y desmontar, arco de la ametralladora, depósito del lanzallamas y el mapa
    /// de tiro del mortero. Todo lo que explica lo decide el núcleo (Simulation.Support); aquí solo se dibuja.
    /// </summary>
    public sealed partial class Hud
    {
        /// <summary>Aviso centrado bajo la mira para el soldado del jugador.</summary>
        private void SupportPrompt(Simulation sim, Soldier me)
        {
            float cx = width / 2f, y = height / 2f + 96f;
            Rect line = new Rect(cx - 320f, y, 640f, 22f);
            string mount = Keys.Name(Act.Mount);
            if (me.BurnUntil > sim.Tick)
                Look.Text(new Rect(cx - 320f, height / 2f - 130f, 640f, 34f), "¡ESTÁS ARDIENDO! · " + Keys.Name(Act.Prone) + ": rodar por el suelo", Look.Center, Look.Bad);
            foreach (Grenade g in sim.Grenades)
            {
                if (!g.Shell) continue;
                double dx = g.X - me.X, dy = g.Y - me.Y;
                float left = (g.LandTick - sim.Tick) / (float)Simulation.TicksPerSecond;
                if (left > 3f || dx * dx + dy * dy > g.BlastRadius * g.BlastRadius * 1.7) continue;
                Look.Text(new Rect(cx - 320f, height / 2f - 170f, 640f, 34f), "¡PROYECTIL CAYENDO AQUÍ! APÁRTATE", Look.Center, Look.Bad);
                break;
            }
            if (!Simulation.CarriesHeavy(me) || me.Slot != 0) return;
            bool mortar = me.Primary.Mortar;
            string what = mortar ? "el mortero" : "la ametralladora";
            if (me.DeployUntil > 0)
            {
                int total = me.Deployed ? Simulation.PackTicks : Simulation.DeployTicks;
                Look.Text(line, me.Deployed ? "DESMONTANDO…" : "MONTANDO…", CenterTiny(), Look.Gold);
                Look.Bar(new Rect(cx - 110f, y + 24f, 220f, 6f), 1f - (me.DeployUntil - sim.Tick - session.Blend) / total, Look.Gold);
                return;
            }
            if (!me.Deployed)
            {
                string problem = sim.DeployProblem(me);
                Look.Text(line, problem == "" ? "[" + mount + "]  Montar " + what + " aquí" : "Para montar " + what + ": " + problem, CenterTiny(), problem == "" ? Look.Paper : Look.PaperDim);
                return;
            }
            if (mortar)
            {
                Look.Text(line, "[clic]  Abrir el mapa de tiro     [" + mount + "]  Desmontar y moverse", CenterTiny(), Look.Paper);
                return;
            }
            Look.Text(line, "[" + mount + "]  Desmontar y moverse", CenterTiny(), Look.PaperDim);
            // Arco: por dónde va el cañón entre sus dos topes; en rojo al llegar a uno.
            float arc = (float)Simulation.GunArcDegrees;
            float centre = Mathf.Atan2((float)me.ArcX, -(float)me.ArcY) * Mathf.Rad2Deg;
            float now = Mathf.DeltaAngle(centre, Mathf.Atan2((float)me.LookX, -(float)me.LookY) * Mathf.Rad2Deg) / arc;
            bool stop = Mathf.Abs(now) > 0.97f;
            Rect bar = new Rect(cx - 90f, y + 26f, 180f, 3f);
            Look.Fill(bar, new Color(1f, 1f, 1f, 0.3f));
            Look.Fill(new Rect(bar.x - 1f, bar.y - 5f, 2f, 13f), Look.PaperDim);
            Look.Fill(new Rect(bar.xMax - 1f, bar.y - 5f, 2f, 13f), Look.PaperDim);
            Look.Fill(new Rect(cx - 1f, bar.y - 2f, 2f, 7f), Look.PaperDim);
            Look.Fill(new Rect(cx + Mathf.Clamp(now, -1f, 1f) * 90f - 3f, bar.y - 4f, 6f, 11f), stop ? Look.Bad : Look.Gold);
            if (stop) Look.Text(new Rect(cx - 320f, y + 36f, 640f, 20f), "Tope del trípode: desmonta para cubrir ese lado", CenterTiny(), Look.Bad);
        }

        /// <summary>Texto del modo de disparo de las armas de apoyo, o null si es un arma corriente.</summary>
        private static string SupportMode(Weapon w)
        {
            return w.Mortar ? "TIRO CON MAPA" : w.Flame ? "LLAMA CONTINUA" : null;
        }

        // ---- mapa de tiro ------------------------------------------------------

        private static readonly Color RangeLine = new Color(0.95f, 0.86f, 0.55f, 0.75f);
        private static readonly Color BlastArea = new Color(0.95f, 0.35f, 0.12f, 0.30f);

        /// <summary>
        /// El mortero no se apunta con la mira: se señala en el mapa. Enseña el alcance, dónde puede caer, el radio de
        /// la explosión, cuánto tarda y qué proyectiles van por el aire. Del enemigo, solo lo que sabe tu soldado.
        /// </summary>
        private void MortarMap()
        {
            Simulation sim = session.Sim;
            World world = sim.World;
            Soldier me = sim.Soldiers[session.Seat.SoldierId];
            float second = Simulation.TicksPerSecond;
            float tick = sim.Tick + session.Blend;
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.05f, 0.045f, 0.04f, 0.72f));
            Look.Fill(new Rect(50f, 30f, 6f, 46f), Look.Accent);
            Look.Text(new Rect(70f, 24f, 900f, 40f), "MAPA DE TIRO", Look.Title, Look.Paper);
            Look.Text(new Rect(72f, 66f, 1100f, 22f), "Mortero · alcance de " + (int)Simulation.MortarMinRange + " a " + (int)Simulation.MortarMaxRange + " m · pulsa en el mapa para disparar ahí", Look.Small, Look.Gold);

            const float panelWidth = 320f;
            Rect win = new Rect(50f, 104f, width - panelWidth - 140f, height - 152f), view = new Rect(0f, 0f, win.width, win.height);
            float k;
            // Se abre con todo el alcance del mortero a la vista.
            Rect map = Lens("tiro", win, (float)Simulation.MortarMaxRange * 2f + 30f, me.X, me.Y, out k);
            Look.Fill(new Rect(win.x - 6f, win.y - 6f, win.width + 12f, win.height + 12f), Look.Ink);
            GUI.BeginGroup(win);
            Plan(new PlanView { Area = map, K = k, Large = true, Side = me.Side, Subject = me.Id, Hover = -1, View = win.size });
            EdgeSectors(map.x, map.y, k, win.width, win.height);

            float mx = map.x + (float)me.X * k, my = map.y + (float)me.Y * k;
            Ring(view, mx, my, (float)Simulation.MortarMinRange * k, RangeLine, 2f, 6f);
            Ring(view, mx, my, (float)Simulation.MortarMaxRange * k, RangeLine, 2f, 6f);

            // Proyectiles en el aire: dónde caen y cuánto les falta.
            foreach (Grenade g in sim.Grenades)
            {
                if (!g.Shell || g.Side != me.Side) continue;
                float gx = map.x + (float)g.X * k, gy = map.y + (float)g.Y * k;
                float left = Mathf.Max(0f, (g.LandTick - tick) / second);
                Ring(view, gx, gy, (float)g.FullRadius * k + left * 5f, Look.Bad, 2f, 5f);
                Dot(gx, gy, 6f, Look.Bad);
                Look.Text(new Rect(gx - 30f, gy + 6f, 60f, 16f), left.ToString("0.0") + " s", CenterTiny(), Look.Paper);
            }

            Vector2 mouse = Event.current.mousePosition;
            bool over = view.Contains(mouse) && map.Contains(mouse);
            double tx = (mouse.x - map.x) / k, ty = (mouse.y - map.y) / k;
            string problem = over ? sim.MortarProblem(me, tx, ty) : "";
            double distance = System.Math.Sqrt((tx - me.X) * (tx - me.X) + (ty - me.Y) * (ty - me.Y));
            float blast = (float)Grenade.ShellRadius, spread = (float)Simulation.MortarSpread(distance);
            int friends = 0, enemies = 0;
            if (over && problem == "")
            {
                foreach (Soldier s in sim.Soldiers)
                {
                    if (!s.Alive) continue;
                    bool ally = s.Side == me.Side;
                    if (!ally && (me.Knowledge.Tick[s.Id] < 0 || me.Knowledge.Confidence[s.Id] < 0.2)) continue;
                    double dx = (ally ? s.X : me.Knowledge.X[s.Id]) - tx, dy = (ally ? s.Y : me.Knowledge.Y[s.Id]) - ty;
                    if (dx * dx + dy * dy > (blast + spread) * (blast + spread)) continue;
                    if (ally) friends++;
                    else enemies++;
                }
                DottedLine(mx, my, mouse.x, mouse.y, 8f, 3f, friends > 0 ? Look.Bad : Look.Gold);
                Look.Disc(mouse.x, mouse.y, blast * k, BlastArea);
                Ring(view, mouse.x, mouse.y, (blast + spread) * k, new Color(1f, 0.55f, 0.3f, 0.7f), 2f, 6f);
                Ring(view, mouse.x, mouse.y, spread * k, Look.Paper, 2f, 4f);
            }
            if (over)
            {
                Color c = problem != "" || friends > 0 ? Look.Bad : Look.Gold;
                Look.Fill(new Rect(mouse.x - 12f, mouse.y - 1f, 24f, 2f), c);
                Look.Fill(new Rect(mouse.x - 1f, mouse.y - 12f, 2f, 24f), c);
                string tip = problem != "" ? problem.ToUpper() : (int)distance + " m";
                Rect plate = new Rect(mouse.x + 14f, mouse.y - 24f, 24f + 8f * tip.Length, 20f);
                Look.Fill(plate, new Color(0.05f, 0.045f, 0.04f, 0.85f));
                Look.Text(plate, tip, CenterTiny(), c);
            }
            double px, py;
            if (input.QueuedShell(out px, out py))
            {
                float qx = map.x + (float)px * k, qy = map.y + (float)py * k;
                Look.Frame(new Rect(qx - 8f, qy - 8f, 16f, 16f), Look.Gold, 2f);
            }

            GUI.EndGroup();
            LensHeading(win, map, k, me);
            LensButtons(win, true);

            // Panel: el arma, el blanco que se señala y qué significa cada círculo.
            Rect panel = new Rect(win.xMax + 30f, win.y, panelWidth, win.height);
            Look.Panel(panel);
            float x = panel.x + 16f, w = panel.width - 32f, y = panel.y + 12f;
            bool dry = me.Rounds == 0 && me.Reserve == 0;
            bool loading = me.ReloadUntil > 0;
            Look.Text(new Rect(x, y, w, 28f), dry ? "SIN PROYECTILES" : loading ? "CARGANDO…" : me.Rounds > 0 ? "LISTO PARA DISPARAR" : "CARGANDO…", Look.Heading, dry ? Look.Bad : loading || me.Rounds == 0 ? Look.PaperDim : Look.Gold);
            y += 32f;
            Look.Bar(new Rect(x, y, w, 6f), dry ? 0f : loading ? 1f - (me.ReloadUntil - tick) / me.Primary.ReloadTicks : me.Rounds > 0 ? 1f : 0f, Look.Gold);
            y += 14f;
            Look.Text(new Rect(x, y, w, 20f), "Proyectiles: " + (me.Rounds + me.Reserve), Look.Small, Look.Paper);
            y += 30f;
            Look.Fill(new Rect(x, y, w, 1f), Look.PaperDim);
            y += 10f;
            Look.Text(new Rect(x, y, w, 20f), "BLANCO", Look.Tiny, Look.Gold);
            y += 22f;
            List<string> facts = new List<string>();
            if (!over) facts.Add("Pasa el ratón por el mapa");
            else if (problem != "") facts.Add("No se puede: " + problem);
            else
            {
                facts.Add("Distancia: " + (int)distance + " m");
                facts.Add("Tarda en caer: " + (Simulation.MortarFlight(distance) / second).ToString("0.0") + " s");
                facts.Add("Puede desviarse: " + spread.ToString("0.0") + " m");
                facts.Add("Enemigos conocidos en la zona: " + enemies);
                if (world.Covered(tx, ty)) facts.Add("Bajo techo: hará mucho menos daño");
            }
            foreach (string f in facts)
            {
                Look.Text(new Rect(x, y, w, 20f), f, Look.Small, problem != "" ? Look.Bad : Look.Paper);
                y += 22f;
            }
            if (friends > 0)
            {
                Look.Text(new Rect(x, y, w, 24f), "¡PELIGRO: " + friends + " DE LOS TUYOS!", Look.Small, Look.Bad);
                y += 24f;
            }
            y += 8f;
            Look.Fill(new Rect(x, y, w, 1f), Look.PaperDim);
            y += 10f;
            string[] key = { "Círculo blanco: donde puede caer", "Naranja: alcance de la explosión", "Rojo: proyectil en el aire", "Marco de color: enemigo visto u oído", "Cuanto más lejos, menos preciso" };
            foreach (string line in key)
            {
                if (y > panel.yMax - 20f) break;
                Look.Text(new Rect(x, y, w, 18f), line, Look.Tiny, Look.PaperDim);
                y += 20f;
            }
            if (Look.Button(new Rect(50f, height - 40f, 220f, 32f), "Cerrar (Esc)", false, false, Look.Tiny)) input.OpenFireMap(false);
            if (Look.Button(new Rect(282f, height - 40f, 260f, 32f), "Desmontar (" + Keys.Name(Act.Mount) + ")", false, false, Look.Tiny)) input.ToggleMount();

            Event e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !input.FireMapListening || !over) return;
            if (problem == "" && !dry)
            {
                input.FireMortarAt(tx, ty);
                Look.PlayClick();
            }
            else session.Say(dry ? "No quedan proyectiles: busca una caja de munición" : "No se puede disparar ahí: " + problem);
            e.Use();
        }

        /// <summary>Circunferencia de puntos, recortada al mapa.</summary>
        private static void Ring(Rect clip, float x, float y, float radius, Color color, float size, float step)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(radius * 6.2832f / step), 12, 360);
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.2832f / n;
                Vector2 p = new Vector2(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius);
                if (clip.Contains(p)) Dot(p.x, p.y, size, color);
            }
        }
    }
}
