using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Menú principal sobre una batalla real de bots. Navegación a la izquierda y contenido a la derecha.
    /// Lo que aún no existe se muestra como pendiente y no hace nada.
    /// </summary>
    public sealed class MainMenu : MonoBehaviour
    {
        private enum Page { Home, Custom, Maps, Training, Profile, Stats, History, Settings, Credits }

        private static readonly string[] ClassBriefs =
        {
            "Despliega en un puesto disponible.",
            "Fusil de cerrojo para avanzar y defender sectores.",
            "Ametralladora para dar cobertura. Puede reconstruir barricadas.",
            "Subfusil y granadas para abrir paso a corta distancia.",
            "Mosquetón y vendajes para atender a compañeros.",
            "Mosquetón. Levanta sacos donde haya un punto de obra.",
            "Fusil de cerrojo con visor y prismáticos.",
            "Carabina y prismáticos. Da órdenes a su escuadra desde el mapa."
        };
        private static readonly string[] RoleNames = { "Soldado de fila", "Jefe de escuadra" };
        private static readonly string[] DifficultyNames = { "Recluta", "Veterano", "Élite" };
        private static readonly string[] PresetNames = { "Escaramuza", "Batalla", "Gran batalla", "Solo bots" };
        private static readonly int[] Sizes = { 0, 10, 16, 20, 24, 32, 40, 50, 64 };
        private static readonly int[] ConquestMinutes = { 0, 10, 15, 20, 30, 45 };
        private static readonly int[] PhaseMinutes = { 0, 3, 5, 8, 12 };
        private static readonly int[] Supplies = { 25, 50, 75, 100, 150, 200, 300 };

        private GameSession session;
        private Page page = Page.Home;
        private float opened;
        private List<Scenario> scenarios;
        private readonly List<string> modes = new List<string>();
        private int mode;
        private int map;
        private int side;
        private bool spectator;
        private int kind;
        private int role;
        private int difficulty = 1;
        private int size;
        private int minutes;
        private int supply = 3;
        private string seed = "1936";
        private Vector2 historyScroll;
        private World preview;
        private Scenario previewOf;

        public void Setup(GameSession owner, CameraRig rig)
        {
            session = owner;
        }

        private void Open(Page next)
        {
            if (next == page) return;
            page = next;
            opened = Time.unscaledTime;
        }

        private void Update()
        {
            if (!session.InMenu || Galeria.Activa) return;
            if (Input.GetKeyDown(KeyCode.Escape) && page != Page.Home && !SettingsPanel.Capturing)
            {
                Look.PlayBack();
                Open(Page.Home);
            }
        }

        private void OnGUI()
        {
            if (!session.InMenu && session.Sim != null) return;
            if (Galeria.Activa) return;
            Look.Styles();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            float scale = Screen.height / 900f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            const float height = 900f;

            // Velo oscuro a la izquierda y abajo: el campo de batalla se ve, pero no distrae.
            Look.FadeRight(new Rect(0f, 0f, Mathf.Min(980f, width * 0.75f), height), 1f);
            Look.FadeUp(new Rect(0f, height - 260f, width, 260f), 0.8f);
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.1f, 0.07f, 0.04f, 0.18f));

            Header();
            Navigation();
            float t = Mathf.Clamp01((Time.unscaledTime - opened) / 0.25f);
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, t);
            Rect content = new Rect(500f + (1f - t) * 30f, 170f, Mathf.Min(920f, width - 560f), 650f);
            switch (page)
            {
                case Page.Home: Home(width); break;
                case Page.Custom: Custom(content); break;
                case Page.Maps: Maps(content); break;
                case Page.Training: Training(content); break;
                case Page.Profile: Profile(content); break;
                case Page.Stats: Stats(content); break;
                case Page.History: History(content); break;
                case Page.Settings: Look.Panel(content); SettingsPanel.Draw(Inset(content, 24f)); break;
                case Page.Credits: Credits(content); break;
            }
            GUI.color = before;
            // Etiqueta del bloque instalado: permite saber a simple vista qué versión se está jugando.
            // P1 · menú: antes decía siempre «Pueblo Mediterráneo · Conquista», también al elegir otro mapa.
            string footer = "Alfa " + Application.version + Playing();
            if (!string.IsNullOrEmpty(session.Message)) footer += " · " + session.Message;
            Look.Text(new Rect(40f, height - 34f, 900f, 24f), footer, Look.Tiny, Look.Pending);
            Look.EndFrame();
        }

        /// <summary>Lo que se jugará: en Partida personalizada, el mapa y el modo elegidos; si no, lo que abre JUGAR.</summary>
        private string Playing()
        {
            LoadScenarios();
            if (scenarios == null || scenarios.Count == 0) return "";
            if (page == Page.Custom)
            {
                int index = Chosen();
                return index < 0 ? "" : " · " + GameSession.MapName(scenarios[index]) + " · " + GameSession.ModeName(scenarios[index]);
            }
            Scenario quick = scenarios.Find(s => GameSession.MediterraneanVillage(s) && GameSession.ModeName(s) == "Conquista");
            return quick == null ? "" : " · JUGAR: " + GameSession.MapName(quick) + " · " + GameSession.ModeName(quick);
        }

        private static Rect Inset(Rect r, float by)
        {
            return new Rect(r.x + by, r.y + by, r.width - by * 2f, r.height - by * 2f);
        }

        private void Header()
        {
            Look.Fill(new Rect(60f, 58f, 6f, 92f), Look.Accent);
            Look.Text(new Rect(80f, 40f, 800f, 100f), "FRENTE 1936", Look.Huge, Look.Paper);
            Look.Text(new Rect(84f, 128f, 800f, 30f), "GUERRA CIVIL ESPAÑOLA  ·  COMBATE DE INFANTERÍA", Look.Small, Look.Gold);
        }

        private void Navigation()
        {
            float x = 60f;
            float y = 200f;
            const float w = 390f;
            const float h = 44f;
            const float gap = 7f;
            if (Look.Button(new Rect(x, y, w, h + 8f), "JUGAR", false, false, Look.Heading)) QuickBattle();
            y += h + 8f + gap;
            if (Look.Button(new Rect(x, y, w, h), "Partida personalizada", page == Page.Custom)) Open(Page.Custom);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Mapas", page == Page.Maps)) Open(Page.Maps);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Campo de entrenamiento", page == Page.Training)) Open(Page.Training);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Modo espectador", false))
            {
                Preset(3);
                Open(Page.Custom);
            }
            y += h + gap + 10f;
            if (Look.Button(new Rect(x, y, w, h), "Perfil del jugador", page == Page.Profile)) Open(Page.Profile);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Estadísticas", page == Page.Stats)) Open(Page.Stats);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Historial de batallas", page == Page.History)) Open(Page.History);
            y += h + gap + 10f;
            if (Look.Button(new Rect(x, y, w, h), "Configuración", page == Page.Settings)) Open(Page.Settings);
            y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Créditos", page == Page.Credits)) Open(Page.Credits);
            y += h + gap;
            if (GameSession.HasSave() && Look.Button(new Rect(x, y, w, h), "Cargar batalla guardada")) session.LoadBattle();
            if (GameSession.HasSave()) y += h + gap;
            if (Look.Button(new Rect(x, y, w, h), "Salir")) Application.Quit();
        }

        // ---- inicio ----------------------------------------------------------

        private void Home(float width)
        {
            // Ficha del jugador, abajo a la derecha.
            Rect card = new Rect(width - 440f, 680f, 400f, 150f);
            Look.Panel(card);
            Look.Text(new Rect(card.x + 20f, card.y + 14f, 360f, 30f), Records.Name, Look.Heading, Look.Paper);
            Look.Text(new Rect(card.x + 20f, card.y + 48f, 360f, 24f), Records.Rank() + " · " + Records.Experience + " de experiencia", Look.Small, Look.Gold);
            Look.Bar(new Rect(card.x + 20f, card.y + 78f, 360f, 10f), Records.RankProgress(), Look.Accent);
            Look.Text(new Rect(card.x + 20f, card.y + 96f, 360f, 44f), Records.Battles + " batallas · " + Records.Wins + " victorias · " + Records.Kills + " enemigos abatidos", Look.Small, Look.PaperDim);

            Rect news = new Rect(width - 440f, 200f, 400f, 180f);
            Look.Panel(news);
            Look.Text(new Rect(news.x + 20f, news.y + 14f, 360f, 30f), "PARTE DE GUERRA", Look.Small, Look.Gold);
            Look.Text(new Rect(news.x + 20f, news.y + 42f, 360f, 130f),
                "Mapas y uniformes todavía son provisionales. El primer escenario histórico será Belchite (agosto-septiembre de 1937); está en fase de documentación.\n\nDetrás de este menú combaten bots de verdad.",
                Look.Small, Look.PaperDim);
        }

        private void QuickBattle()
        {
            Preset(1);
            Begin();
        }

        // ---- partida personalizada --------------------------------------------

        private void LoadScenarios()
        {
            if (scenarios != null) return;
            scenarios = session.ListScenarios();
            modes.Clear();
            foreach (Scenario s in scenarios)
            {
                string m = GameSession.ModeName(s);
                if (!modes.Contains(m)) modes.Add(m);
            }
            if (mode >= modes.Count) mode = 0;
        }

        private List<int> MapsOfMode()
        {
            List<int> list = new List<int>();
            if (modes.Count == 0) return list;
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (GameSession.ModeName(scenarios[i]) == modes[mode]) list.Add(i);
            }
            return list;
        }

        private int Chosen()
        {
            List<int> maps = MapsOfMode();
            if (maps.Count == 0) return -1;
            map = Mathf.Clamp(map, 0, maps.Count - 1);
            return maps[map];
        }

        private void Preset(int which)
        {
            LoadScenarios();
            spectator = which == 3;
            kind = 0;
            role = 0;
            difficulty = 1;
            supply = 3;
            minutes = 0;
            mode = Mathf.Max(0, modes.IndexOf("Conquista"));
            bool mediterranean = scenarios.Exists(GameSession.MediterraneanVillage);
            if (which > 0 && !mediterranean && modes.IndexOf("Ofensiva") >= 0)
            {
                int conquest = mode;
                mode = modes.IndexOf("Ofensiva");
                bool vega = false;
                foreach (int i in MapsOfMode()) vega |= GameSession.MainVillage(scenarios[i]);
                if (!vega) mode = conquest;
            }
            map = 0;
            List<int> maps = MapsOfMode();
            for (int i = 0; i < maps.Count; i++)
            {
                string name = scenarios[maps[i]].Name;
                if (which == 0 && name.Contains("10")) map = i;
                if (which > 0 && (mediterranean ? GameSession.MediterraneanVillage(scenarios[maps[i]])
                    : GameSession.MainVillage(scenarios[maps[i]]))) map = i;
            }
            size = which == 0 ? 10 : which == 2 ? 50 : 0;
        }

        private void Custom(Rect area)
        {
            LoadScenarios();
            Look.Panel(area);
            if (scenarios.Count == 0)
            {
                Look.Text(Inset(area, 24f), "No hay escenarios válidos. " + session.Message, Look.Body, Look.Bad);
                return;
            }
            float x = area.x + 24f;
            float y = area.y + 20f;
            float col = (area.width - 72f) / 2f;
            Look.Text(new Rect(x, y, 400f, 30f), "PARTIDA PERSONALIZADA", Look.Heading, Look.Paper);
            y += 42f;
            float pw = (area.width - 48f - 18f) / 4f;
            for (int i = 0; i < PresetNames.Length; i++)
            {
                if (Look.Button(new Rect(x + i * (pw + 6f), y, pw, 34f), PresetNames[i], false, false, Look.Small)) Preset(i);
            }
            y += 48f;
            float top = y;
            const float h = 38f;
            const float gap = 5f;

            int index = Chosen();
            Scenario chosen = scenarios[index];
            MatchConfig config = chosen.Config;
            int step = Look.Stepper(new Rect(x, y, col, h), "Modo", modes[mode]);
            if (step != 0) { mode = Wrap(mode + step, modes.Count); map = 0; minutes = 0; }
            y += h + gap;
            List<int> maps = MapsOfMode();
            step = Look.Stepper(new Rect(x, y, col, h), "Mapa", GameSession.MapName(chosen));
            if (step != 0) map = Wrap(map + step, maps.Count);
            index = Chosen();
            chosen = scenarios[index];
            config = chosen.Config;
            y += h + gap;
            step = Look.Stepper(new Rect(x, y, col, h), "Participación", spectator ? "Espectador (solo bots)" : "Soldado");
            if (step != 0) spectator = !spectator;
            y += h + gap;
            GUI.enabled = !spectator;
            step = Look.Stepper(new Rect(x, y, col, h), "Bando", config.SideNames[side] + Duty(config, side));
            if (step != 0) side = 1 - side;
            y += h + gap;
            List<int> classes = new List<int> { 0 };
            for (int pattern = 0; pattern <= config.SquadVariants.Count; pattern++)
            {
                foreach (int candidate in config.SquadComposition(pattern))
                    if (!classes.Contains(candidate + 1)) classes.Add(candidate + 1);
            }
            int currentClass = classes.IndexOf(kind);
            if (currentClass < 0) { currentClass = 0; kind = 0; }
            step = Look.Stepper(new Rect(x, y, col, h), "Clase", kind == 0 ? "Cualquiera" : Records.ClassNames[kind - 1]);
            if (step != 0)
            {
                kind = classes[Wrap(currentClass + step, classes.Count)];
                if (kind > 1) role = kind == Arsenal.Officer + 1 ? 1 : 0;
            }
            y += h + gap;
            GUI.enabled = !spectator && kind <= 1;
            step = Look.Stepper(new Rect(x, y, col, h), "Función", RoleNames[role]);
            if (step != 0) role = 1 - role;
            GUI.enabled = !spectator;
            y += h + gap;
            step = Look.Stepper(new Rect(x, y, col, h), "Dificultad de la IA", DifficultyNames[difficulty]);
            if (step != 0) difficulty = Mathf.Clamp(difficulty + step, 0, 2);
            GUI.enabled = true;

            float x2 = x + col + 24f;
            y = top;
            int people = size == 0 ? config.Size0 : size;
            int sizeIndex = System.Array.IndexOf(Sizes, size);
            step = Look.Stepper(new Rect(x2, y, col, h), "Soldados por bando", (size == 0 ? "Los del mapa (" + people + ")" : people.ToString()) + (people > 32 ? " · experimental" : ""));
            if (step != 0) size = Sizes[Wrap(Mathf.Max(0, sizeIndex) + step, Sizes.Length)];
            y += h + gap;
            int squadSize = config.SquadSize;
            int squads = (people + squadSize - 1) / squadSize;
            step = Look.Stepper(new Rect(x2, y, col, h), "Escuadras por bando", squads + " de hasta " + squadSize);
            if (step != 0) size = Mathf.Clamp((squads + step) * squadSize, squadSize, 96);
            y += h + gap;
            int[] durations = config.Offensive ? PhaseMinutes : ConquestMinutes;
            int durationIndex = Mathf.Max(0, System.Array.IndexOf(durations, minutes));
            string duration = minutes == 0 ? "La del mapa (" + config.MaxMinutes + " min)" : minutes + " min";
            step = Look.Stepper(new Rect(x2, y, col, h), config.Offensive ? "Tiempo por fase" : "Duración máxima", duration);
            if (step != 0) minutes = durations[Wrap(durationIndex + step, durations.Length)];
            y += h + gap;
            step = Look.Stepper(new Rect(x2, y, col, h), "Refuerzos", Supplies[supply] + " %");
            if (step != 0) supply = Mathf.Clamp(supply + step, 0, Supplies.Length - 1);
            y += h + gap;
            Look.Fill(new Rect(x2, y, col, h), new Color(0.12f, 0.11f, 0.095f, 0.8f));
            Look.Text(new Rect(x2 + 14f, y, 140f, h), "Semilla", Look.Mid(Look.Body), Look.PaperDim);
            seed = GUI.TextField(new Rect(x2 + col * 0.45f, y + 4f, col * 0.55f - 110f, h - 8f), seed, 9, Look.Field);
            if (Look.Button(new Rect(x2 + col - 100f, y + 4f, 96f, h - 8f), "Al azar", false, false, Look.Small)) seed = new System.Random().Next(1, 999999).ToString();
            y += h + gap + 4f;
            MapPreview(new Rect(x2, y, col, area.yMax - y - 84f), chosen);

            string go = spectator ? "OBSERVAR LA BATALLA" : "AL FRENTE";
            if (Look.Button(new Rect(area.xMax - 340f, area.yMax - 70f, 316f, 50f), go, true, false, Look.Heading)) Begin();
            string summary = Summary(chosen, people);
            if (!spectator) summary += "\n" + ClassBriefs[kind];
            Look.Text(new Rect(x, area.yMax - 76f, area.width - 400f, 60f), summary, Look.Small, Look.PaperDim);
        }

        private static string Duty(MatchConfig config, int who)
        {
            return !config.Offensive ? "" : config.Attacker == who ? " (ataca)" : " (defiende)";
        }

        private string Summary(Scenario chosen, int people)
        {
            string who = spectator ? "Observas" : "Combates con los " + chosen.Config.SideNames[side].ToLower();
            return who + " en " + GameSession.MapName(chosen) + " (" + GameSession.ModeName(chosen).ToLower() + "), " + people + " contra " + people + ". Mapa provisional.";
        }

        /// <summary>Plano del mapa: edificios, parapetos y sectores, con el lado de cada bando.</summary>
        private void MapPreview(Rect r, Scenario s)
        {
            if (previewOf != s)
            {
                preview = s.CreateWorld();
                previewOf = s;
            }
            Look.Fill(r, new Color(0.55f, 0.47f, 0.33f, 0.9f));
            float k = Mathf.Min((r.width - 16f) / (float)preview.Width, (r.height - 16f) / (float)preview.Height);
            float ox = r.x + (r.width - (float)preview.Width * k) / 2f;
            float oy = r.y + (r.height - (float)preview.Height * k) / 2f;
            Look.Fill(new Rect(ox, oy, 6f, (float)preview.Height * k), Look.Side[0]);
            Look.Fill(new Rect(ox + (float)preview.Width * k - 6f, oy, 6f, (float)preview.Height * k), Look.Side[1]);
            // Revisión 6: lomas como manchas más claras, de la base a lo llano.
            foreach (Mesa m in preview.Mesas)
            {
                foreach (double radius in new[] { m.Base, (m.Base + m.Top) / 2.0, m.Top })
                {
                    float rad = (float)radius * k;
                    Look.Fill(new Rect(ox + (float)m.X * k - rad, oy + (float)m.Y * k - rad, rad * 2f, rad * 2f), new Color(0.75f, 0.68f, 0.5f, 0.12f));
                }
            }
            if (GameSession.MediterraneanVillage(s))
                foreach (StreetSegment street in preview.Streets)
                    if (street.Area == "exterior") Look.PlanStreet(street, ox, oy, k);
            foreach (Obstacle o in preview.Obstacles)
            {
                Color tone = o.Water ? new Color(0.24f, 0.38f, 0.48f) : o.Tall ? new Color(0.25f, 0.2f, 0.15f) : new Color(0.4f, 0.34f, 0.24f);
                Look.Fill(new Rect(ox + (float)o.X0 * k, oy + (float)o.Y0 * k, Mathf.Max(1.5f, (float)(o.X1 - o.X0) * k), Mathf.Max(1.5f, (float)(o.Y1 - o.Y0) * k)), tone);
            }
            foreach (Sector sec in preview.Sectors)
            {
                float cx = ox + (float)sec.X * k;
                float cy = oy + (float)sec.Y * k;
                float rad = (float)sec.Radius * k;
                Look.Disc(cx, cy, rad, new Color(1f, 1f, 1f, 0.18f));
                Look.Text(new Rect(cx - 30f, cy - 12f, 60f, 24f), sec.Name, Look.Center, Color.white);
            }
            Look.Frame(r, new Color(0f, 0f, 0f, 0.6f), 2f);
        }

        private void Begin()
        {
            long value;
            if (!long.TryParse(seed, out value)) value = 1;
            // Se lee otra vez: los ajustes de una partida no deben quedarse en la siguiente.
            int index = Chosen();
            scenarios = null;
            LoadScenarios();
            if (index < 0 || index >= scenarios.Count) return;
            Scenario scenario = scenarios[index];
            MatchConfig c = scenario.Config;
            if (size > 0) scenario.Resize(size);
            c.Reinforcements0 = c.Reinforcements0 * Supplies[supply] / 100;
            c.Reinforcements1 = c.Reinforcements1 * Supplies[supply] / 100;
            if (minutes > 0) c.MaxMinutes = minutes;
            c.Seed = value;
            c.Difficulty = difficulty;
            c.HumanSide = spectator ? -1 : side;
            session.WantedKind = kind - 1;
            session.WantedSquad = -1;
            session.WantLeader = role == 1;
            session.TimeScale = 1f;
            scenarios = null;
            page = Page.Home;
            session.StartBattle(scenario, spectator ? -1 : side);
        }

        // ---- mapas ---------------------------------------------------------------

        private int mapCard;

        /// <summary>
        /// Revisión 6: ficha de cada mapa (plano, tamaño, modos, combatientes y rasgos), leída de los escenarios.
        /// Un mapa nuevo solo necesita sus archivos .scenario con 'map', 'about' y 'feature'.
        /// </summary>
        private void Maps(Rect area)
        {
            LoadScenarios();
            Look.Panel(area);
            List<string> names = new List<string>();
            foreach (Scenario s in scenarios)
            {
                if (s.Config.Training) continue;
                string n = GameSession.MapName(s);
                if (!names.Contains(n)) names.Add(n);
            }
            if (names.Count == 0)
            {
                Look.Text(Inset(area, 24f), "No hay escenarios válidos. " + session.Message, Look.Body, Look.Bad);
                return;
            }
            mapCard = Mathf.Clamp(mapCard, 0, names.Count - 1);
            float x = area.x + 24f;
            float y = area.y + 20f;
            Look.Text(new Rect(x, y, 400f, 30f), "MAPAS", Look.Heading, Look.Paper);
            const float listWidth = 250f;
            for (int i = 0; i < names.Count; i++)
            {
                if (Look.Button(new Rect(x, y + 44f + i * 40f, listWidth, 34f), names[i], i == mapCard, false, Look.Small)) mapCard = i;
            }
            string name = names[mapCard];
            List<int> family = new List<int>();
            for (int i = 0; i < scenarios.Count; i++)
            {
                if (!scenarios[i].Config.Training && GameSession.MapName(scenarios[i]) == name) family.Add(i);
            }
            int main = family[0];
            foreach (int i in family) if (GameSession.ModeName(scenarios[i]) == "Conquista") { main = i; break; }
            Scenario chosen = scenarios[main];
            float cx = x + listWidth + 20f;
            float cw = area.xMax - 24f - cx;
            Look.Text(new Rect(cx, y, cw, 30f), name.ToUpper(), Look.Heading, Look.Gold);
            MapPreview(new Rect(cx, y + 40f, cw, 250f), chosen);
            float ty = y + 300f;
            List<string> modesHere = new List<string>();
            foreach (int i in family)
            {
                Scenario s = scenarios[i];
                string m = GameSession.ModeName(s) + " (" + s.Sectors.Count + " sectores)";
                if (!modesHere.Contains(m)) modesHere.Add(m);
            }
            string facts = "Tamaño: " + Mathf.RoundToInt((float)chosen.Width) + " × " + Mathf.RoundToInt((float)chosen.Height) + " m"
                + "\nModos: " + string.Join(" · ", modesHere.ToArray())
                + "\nCombatientes recomendados: " + chosen.Config.Size0 + " contra " + chosen.Config.Size1
                + (chosen.Mesas.Count > 0 ? " · relieve con " + chosen.Mesas.Count + " lomas" : " · terreno llano");
            Look.Text(new Rect(cx, ty, cw, 66f), facts, Look.Small, Look.Paper);
            ty += 70f;
            if (!string.IsNullOrEmpty(chosen.About))
            {
                Look.Text(new Rect(cx, ty, cw, 66f), chosen.About, Look.Small, Look.PaperDim);
                ty += 70f;
            }
            string features = "";
            foreach (string f in chosen.Features) features += "· " + f + "\n";
            if (features.Length > 0) Look.Text(new Rect(cx, ty, cw, area.yMax - ty - 70f), features, Look.Small, Look.PaperDim);
            if (Look.Button(new Rect(area.xMax - 340f, area.yMax - 70f, 316f, 50f), "JUGAR EN ESTE MAPA", true, false, Look.Heading))
            {
                Preset(1);
                mode = Mathf.Max(0, modes.IndexOf(GameSession.ModeName(chosen)));
                map = Mathf.Max(0, MapsOfMode().IndexOf(main));
                Open(Page.Custom);
            }
        }

        // ---- otras páginas -----------------------------------------------------

        private void Training(Rect area)
        {
            Look.Panel(area);
            Rect r = Inset(area, 24f);
            Look.Text(new Rect(r.x, r.y, r.width, 34f), "CAMPO DE ENTRENAMIENTO", Look.Heading, Look.Paper);
            Look.Text(new Rect(r.x, r.y + 50f, r.width, 200f),
                "Practica con tu escuadra entre dianas a 50, 100, 150 y 200 metros. Las dianas abatidas reaparecen por tandas.\n\nCompleta doce ejercicios de movimiento, puntería y mando. Empiezas herido para practicar el vendaje. El campo de tiro queda fuera del historial, las medallas y la experiencia.",
                Look.Body, Look.Paper);
            if (Look.Button(new Rect(r.x, r.y + 260f, 380f, 48f), "Entrar al campo de tiro", true)) StartDrill(session.TrainingScenario());
            if (Look.Button(new Rect(r.x, r.y + 322f, 380f, 44f), "Escaramuza de práctica (Recluta)"))
            {
                Preset(0);
                difficulty = 0;
                Begin();
            }
            // L0-01: campo llano con blancos a 50-200 m y una pista de medidas fijas; cámaras F6, F7, F8 y F10.
            if (Look.Button(new Rect(r.x, r.y + 378f, 380f, 44f), "Campo de pruebas plano (L0)")) StartDrill(session.TrainingScenario(GameSession.FlatRangeFile));
            Look.Text(new Rect(r.x + 396f, r.y + 378f, r.width - 396f, 44f),
                "Muro, parapeto, escalón, ventana, puerta y rampa de medidas fijas detrás de la línea de tiro. " + Keys.Name(Act.Spectate) + " para observar y F6, F7, F8 o F10 para las cámaras.",
                Look.Tiny, Look.PaperDim);
            // Galería: llano sin enemigos con los edificios, soldados, armas y animaciones exportados de Blender.
            if (Look.Button(new Rect(r.x, r.y + 434f, 380f, 44f), "Galería de modelos (sin enemigos)"))
            {
                string error = Galeria.Abrir(session);
                if (error != null) session.Say(error);
            }
            Look.Text(new Rect(r.x + 396f, r.y + 434f, r.width - 396f, 44f),
                "Todas las armas, soldados, edificios y animaciones en un llano. F1 muestra los controles y Esc vuelve aquí.",
                Look.Tiny, Look.PaperDim);
        }

        private void StartDrill(Scenario drill)
        {
            if (drill == null) return;
            session.WantedSquad = 0;
            session.WantedKind = -1;
            session.WantLeader = true;
            session.TimeScale = 1f;
            page = Page.Home;
            session.StartBattle(drill, 0);
        }

        private void Profile(Rect area)
        {
            Look.Panel(area);
            Rect r = Inset(area, 24f);
            Look.Text(new Rect(r.x, r.y, r.width, 34f), "PERFIL DEL JUGADOR", Look.Heading, Look.Paper);
            Look.Text(new Rect(r.x, r.y + 56f, 200f, 36f), "Nombre", Look.Mid(Look.Body), Look.PaperDim);
            string name = GUI.TextField(new Rect(r.x + 160f, r.y + 56f, 360f, 36f), Records.Name, 24, Look.Field);
            if (name != Records.Name)
            {
                Records.Name = name;
                Records.Save();
            }
            Look.Text(new Rect(r.x, r.y + 108f, r.width, 40f), Records.Rank().ToUpper(), Look.Title, Look.Gold);
            Look.Bar(new Rect(r.x, r.y + 156f, 520f, 14f), Records.RankProgress(), Look.Accent);
            Look.Text(new Rect(r.x, r.y + 176f, r.width, 24f), Records.Experience + " / " + Records.NextRankAt() + " de experiencia hasta el siguiente rango", Look.Small, Look.PaperDim);
            int favourite = Records.FavouriteClass();
            string service = Records.Battles + " batallas (" + Records.Wins + " victorias, " + Records.Losses + " derrotas, " + Records.Draws + " empates) · " + Records.Duration(Records.Seconds) + " en el frente";
            if (favourite >= 0) service += " · clase preferida: " + Records.ClassNames[favourite].ToLower();
            Look.Text(new Rect(r.x, r.y + 204f, r.width, 24f), service, Look.Small, Look.Paper);
            Look.Text(new Rect(r.x, r.y + 236f, r.width, 50f),
                "Experiencia: 25 por batalla, 10 por enemigo abatido, hasta 60 por tiempo en el frente y 100 por victoria (40 por empate). Rangos, especialidades y medallas son distinciones: no dan ninguna ventaja en combate.",
                Look.Tiny, Look.PaperDim);
            Look.Text(new Rect(r.x, r.y + 292f, r.width, 24f), "MEDALLAS · " + Records.Earned.Count + " de " + Records.Medals.Length, Look.Small, Look.Gold);
            float cw = (r.width - 16f) / 2f;
            for (int i = 0; i < Records.Medals.Length; i++)
            {
                Medal m = Records.Medals[i];
                string when;
                bool earned = Records.Earned.TryGetValue(m.Id, out when);
                float cx = r.x + (i % 2) * (cw + 16f);
                float cy = r.y + 322f + (i / 2) * 44f;
                Look.Fill(new Rect(cx, cy, cw, 40f), earned ? new Color(0.25f, 0.2f, 0.1f, 0.85f) : new Color(0.12f, 0.11f, 0.095f, 0.6f));
                Look.Fill(new Rect(cx + 8f, cy + 8f, 24f, 24f), earned ? Look.Gold : new Color(0.3f, 0.28f, 0.25f, 0.8f));
                Look.Text(new Rect(cx + 42f, cy + 1f, cw - 50f, 20f), m.Name + (earned ? "  ·  " + when : ""), Look.Tiny, earned ? Look.Gold : Look.PaperDim);
                Look.Text(new Rect(cx + 42f, cy + 19f, cw - 50f, 20f), m.Rule, Look.Tiny, earned ? Look.Paper : Look.Pending);
            }
            Look.Text(new Rect(r.x, r.yMax - 22f, r.width, 22f), "El perfil es local: se guarda solo en este equipo.", Look.Tiny, Look.Pending);
        }

        private void Stats(Rect area)
        {
            Look.Panel(area);
            Rect r = Inset(area, 24f);
            Look.Text(new Rect(r.x, r.y, r.width, 34f), "ESTADÍSTICAS", Look.Heading, Look.Paper);
            float accuracy = Records.Shots > 0 ? Records.Hits * 100f / Records.Shots : 0f;
            float ratio = Records.Deaths > 0 ? Records.Kills / (float)Records.Deaths : Records.Kills;
            float winRate = Records.Battles > 0 ? Records.Wins * 100f / Records.Battles : 0f;
            string[,] cells =
            {
                { "Batallas", Records.Battles.ToString() },
                { "Victorias", Records.Wins + "  (" + winRate.ToString("0") + " %)" },
                { "Derrotas / empates", Records.Losses + " / " + Records.Draws },
                { "Enemigos abatidos", Records.Kills.ToString() },
                { "Caídas · proporción", Records.Deaths + " · " + ratio.ToString("0.00") },
                { "Precisión", accuracy.ToString("0") + " %  (" + Records.Shots + " disparos)" },
                { "Tiempo en el frente", Records.Duration(Records.Seconds) },
                { "Medallas", Records.Earned.Count + " de " + Records.Medals.Length }
            };
            float cw = (r.width - 30f) / 4f;
            for (int i = 0; i < cells.GetLength(0); i++)
            {
                float cx = r.x + (i % 4) * (cw + 10f);
                float cy = r.y + 50f + (i / 4) * 76f;
                Look.Fill(new Rect(cx, cy, cw, 68f), new Color(0.12f, 0.11f, 0.095f, 0.8f));
                Look.Text(new Rect(cx + 12f, cy + 6f, cw, 22f), cells[i, 0], Look.Tiny, Look.PaperDim);
                Look.Text(new Rect(cx + 12f, cy + 26f, cw - 14f, 40f), cells[i, 1], Look.Body, Look.Paper);
            }
            float y = r.y + 214f;
            Look.Text(new Rect(r.x, y, r.width, 24f), "POR CLASE", Look.Small, Look.Gold);
            y += 30f;
            string[] heads = { "Clase", "Especialidad", "Tiempo", "Abatidos", "Caídas", "Precisión" };
            float[] cols = { 0f, 150f, 300f, 450f, 560f, 670f };
            for (int i = 0; i < heads.Length; i++) Look.Text(new Rect(r.x + cols[i], y, 150f, 22f), heads[i], Look.Tiny, Look.Gold);
            y += 26f;
            for (int k = 0; k < Records.ClassNames.Length; k++)
            {
                ClassTally c = Records.Classes;
                float classAccuracy = c.Shots[k] > 0 ? c.Hits[k] * 100f / c.Shots[k] : 0f;
                string[] row = { Records.ClassNames[k], Records.Specialty(k), Records.Duration(c.Seconds[k]), c.Kills[k].ToString(), c.Deaths[k].ToString(), classAccuracy.ToString("0") + " %" };
                Look.Fill(new Rect(r.x, y, r.width, 34f), new Color(1f, 1f, 1f, k % 2 == 0 ? 0.05f : 0.02f));
                for (int i = 0; i < row.Length; i++) Look.Text(new Rect(r.x + cols[i] + 6f, y + 6f, 150f, 22f), row[i], Look.Small, i == 1 ? Look.Gold : Look.Paper);
                y += 38f;
            }
            Look.Text(new Rect(r.x, y + 10f, r.width, 44f), "La especialidad sube con el tiempo y las bajas de cada clase: Novato, Instruido, Experto, Veterano y Maestro. Es un título; no cambia el arma ni la puntería.", Look.Tiny, Look.PaperDim);
        }

        private void History(Rect area)
        {
            Look.Panel(area);
            Rect r = Inset(area, 24f);
            Look.Text(new Rect(r.x, r.y, r.width, 34f), "HOJA DE SERVICIOS", Look.Heading, Look.Paper);
            if (Records.History.Count == 0)
            {
                Look.Text(new Rect(r.x, r.y + 56f, r.width, 60f), "Aún no has terminado ninguna batalla. Las batallas como espectador y el campo de entrenamiento no se anotan.", Look.Body, Look.PaperDim);
                return;
            }
            string[] heads = { "Fecha", "Mapa", "Modo", "Bando", "Clase", "Resultado", "Bajas", "Caídas", "Precisión", "Duración", "Exp." };
            float[] cols = { 0f, 130f, 290f, 380f, 490f, 570f, 660f, 710f, 765f, 840f, 940f };
            float y = r.y + 50f;
            for (int i = 0; i < heads.Length; i++) Look.Text(new Rect(r.x + cols[i], y, 160f, 22f), heads[i], Look.Tiny, Look.Gold);
            y += 26f;
            Rect view = new Rect(r.x, y, r.width, r.yMax - y);
            float row = 46f;
            historyScroll = GUI.BeginScrollView(view, historyScroll, new Rect(0f, 0f, r.width - 20f, Records.History.Count * row));
            for (int i = 0; i < Records.History.Count; i++)
            {
                BattleRecord b = Records.History[i];
                float ry = i * row;
                if (i % 2 == 0) Look.Fill(new Rect(0f, ry, r.width - 20f, row - 2f), new Color(1f, 1f, 1f, 0.04f));
                Color result = b.Result == "Victoria" ? Look.Good : b.Result == "Derrota" ? Look.Bad : Look.Paper;
                string precision = b.Shots > 0 ? (b.Hits * 100 / b.Shots) + " %" : "—";
                string[] cells = { b.When, b.Map, b.Mode, b.Side, b.Class == "" ? "—" : b.Class, b.Result, b.Kills.ToString(), b.Deaths.ToString(), precision, Records.Duration(b.Seconds), "+" + b.Experience };
                for (int c = 0; c < cells.Length; c++) Look.Text(new Rect(cols[c], ry + 3f, 160f, 22f), cells[c], Look.Tiny, c == 5 ? result : Look.Paper);
                if (b.Medals != "") Look.Text(new Rect(cols[1], ry + 22f, 800f, 20f), "Condecoración: " + b.Medals, Look.Tiny, Look.Gold);
            }
            GUI.EndScrollView();
        }

        private void Credits(Rect area)
        {
            Look.Panel(area);
            Rect r = Inset(area, 24f);
            Look.Text(new Rect(r.x, r.y, r.width, 34f), "CRÉDITOS", Look.Heading, Look.Paper);
            Look.Text(new Rect(r.x, r.y + 56f, r.width, 520f),
                "FRENTE 1936 — videojuego de combate de infantería ambientado en la Guerra Civil española.\n\n" +
                "Dirección del proyecto: Fizzmola.\n" +
                "Programación: Claude Code (Anthropic) y Codex (OpenAI), bajo la dirección del autor.\n" +
                "Motor: Unity 6.3 LTS con licencia Unity Personal. La simulación es un núcleo propio en C#.\n\n" +
                "Modelos, mapas, uniformes y sonidos: provisionales, generados por código para este proyecto. No hay recursos de otros juegos ni de terceros.\n" +
                "Letras: las del sistema operativo (Bahnschrift o Segoe UI); el juego no incluye ninguna fuente.\n\n" +
                "Investigación histórica: pendiente. Belchite (1937) será el primer escenario histórico.\n\n" +
                "En memoria de quienes combatieron y de la población civil que sufrió la guerra.",
                Look.Body, Look.Paper);
        }

        private static int Wrap(int value, int count)
        {
            return count <= 0 ? 0 : (value % count + count) % count;
        }
    }
}
