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
            if (SettingsPanel.Capturing || GUIUtility.keyboardControl != 0) return;
            if (Input.GetKeyDown(KeyCode.Escape) && page != Page.Home)
            {
                Look.PlayBack();
                Open(Page.Home);
            }
            // Como en Battlefield: Q y E recorren las pestañas de arriba.
            int tab = System.Array.IndexOf(Tabs, page);
            if (Input.GetKeyDown(KeyCode.Q) && tab > 0) { Look.PlayClick(); Open(Tabs[tab - 1]); }
            if (Input.GetKeyDown(KeyCode.E) && tab >= 0 && tab < Tabs.Length - 1) { Look.PlayClick(); Open(Tabs[tab + 1]); }
            if (Input.GetKeyDown(KeyCode.Return) && page == Page.Home) QuickBattle();
        }

        private static readonly Page[] Tabs = { Page.Home, Page.Custom, Page.Maps, Page.Training, Page.Profile, Page.Stats, Page.History, Page.Settings, Page.Credits };
        private static readonly string[] TabNames = { "Jugar", "Personalizada", "Mapas", "Entrenamiento", "Soldado", "Estadísticas", "Historial", "Ajustes", "Créditos" };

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

            // La batalla de bots sigue detrás: velo a la izquierda y abajo para que se lea todo sin taparla.
            Look.Fill(new Rect(0f, 0f, width, height), new Color(0.02f, 0.022f, 0.02f, page == Page.Home ? 0.22f : 0.5f));
            Look.FadeRight(new Rect(0f, 0f, Mathf.Min(1100f, width * 0.8f), height), page == Page.Home ? 0.9f : 1f);
            Look.FadeUp(new Rect(0f, height - 300f, width, 300f), 0.9f);

            TopBar(width);
            BottomBar(width, height);
            float t = Mathf.Clamp01((Time.unscaledTime - opened) / 0.22f);
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, t);
            Rect content = new Rect(60f + (1f - t) * 24f, 124f, Mathf.Min(1140f, width - 120f), 690f);
            switch (page)
            {
                case Page.Home: Home(width, height); break;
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

        /// <summary>Barra superior: marca, pestañas con Q y E a los lados y la placa del soldado a la derecha.</summary>
        private void TopBar(float width)
        {
            Look.FadeDown(new Rect(0f, 0f, width, 150f), 0.95f);
            float logo = Look.Title.CalcSize(new GUIContent("FRENTE 1936")).x + 8f;
            Look.Text(new Rect(48f, 18f, logo, 50f), "FRENTE <color=#F5A133>1936</color>", Look.Title, Look.Paper);
            float x = Mathf.Max(320f, 48f + logo + 16f);
            Look.Key(x, 31f, "Q");
            x += 34f;
            // Las pestañas se aprietan si la pantalla es estrecha (4:3) para que quepan antes de la placa.
            float[] text = new float[Tabs.Length];
            float sum = 0f;
            for (int i = 0; i < Tabs.Length; i++) { text[i] = Look.Heading.CalcSize(new GUIContent(TabNames[i].ToUpperInvariant())).x * 0.77f; sum += text[i]; }
            float room = width - x - 40f - (width > 1500f ? 300f : 0f);
            float pad = Mathf.Clamp((room - sum) / Tabs.Length, 12f, 34f);
            for (int i = 0; i < Tabs.Length; i++)
            {
                float w = text[i] + pad;
                if (Look.Tab(new Rect(x, 16f, w, 56f), TabNames[i], page == Tabs[i])) Open(Tabs[i]);
                x += w;
            }
            Look.Key(x + 4f, 31f, "E");

            // Placa del soldado: nombre, rango y lo que falta para el siguiente.
            Rect card = new Rect(width - 300f, 14f, 260f, 56f);
            if (card.x > x + 60f)
            {
                Look.Text(new Rect(card.x, card.y + 2f, card.width, 26f), Records.Name.ToUpperInvariant(), Look.RightMid(Look.Heading), Look.Paper);
                Look.Text(new Rect(card.x, card.y + 28f, card.width, 18f), Records.Rank() + " · " + Records.Experience + " exp.", Look.RightMid(Look.Tiny), Look.Gold);
                Look.Bar(new Rect(card.xMax - 160f, card.y + 50f, 160f, 3f), Records.RankProgress(), Look.Accent);
            }
        }

        /// <summary>Barra inferior: teclas de la pantalla y, a la derecha, versión y lo que se jugará.</summary>
        private void BottomBar(float width, float height)
        {
            float y = height - 40f;
            float x = 48f;
            if (page != Page.Home) x += Look.Hint(x, y, "Esc", "Atrás");
            else x += Look.Hint(x, y, "Intro", "Partida rápida");
            x += Look.Hint(x, y, "Q E", "Pestañas");
            // Etiqueta del bloque instalado: permite saber a simple vista qué versión se está jugando.
            // P1 · menú: antes decía siempre «Pueblo Mediterráneo · Conquista», también al elegir otro mapa.
            string footer = "ALFA " + Application.version + Playing();
            if (!string.IsNullOrEmpty(session.Message)) footer += " · " + session.Message;
            Look.Text(new Rect(x, y, width - x - 48f, 22f), footer, Look.RightMid(Look.Tiny), Look.Pending);
        }

        // ---- inicio ----------------------------------------------------------

        private static readonly string[] ClassLine =
        {
            "Ocupa y sostiene el terreno",
            "Fuego de cobertura y munición",
            "Abre paso en patios y casas",
            "Cura y reanima a la escuadra",
            "Fortifica con sacos terreros",
            "Precisión a distancia",
            "Manda la escuadra",
            "Ametralladora, mortero o lanzallamas",
        };

        /// <summary>Con qué bando empieza la portada.</summary>
        private static readonly int portadaBando = System.DateTime.Now.Second % 2;

        /// <summary>
        /// Portada: partida rápida grande a la izquierda, accesos a los otros modos debajo, el parte a la
        /// derecha y, abajo, la escuadra formada con un soldado de cada clase.
        /// </summary>
        private void Home(float width, float height)
        {
            LoadScenarios();
            Scenario quick = scenarios == null ? null : scenarios.Find(s => GameSession.MediterraneanVillage(s) && GameSession.ModeName(s) == "Conquista");
            if (quick == null && scenarios != null && scenarios.Count > 0) quick = scenarios.Find(s => !s.Config.Training);

            // El soldado, a toda altura a la derecha, como el personaje de portada de un Battlefield. Pasar el ratón por
            // los iconos de clase lo cambia; si no, se queda el de la clase más jugada.
            int shown = previewClass >= 0 ? previewClass : Mathf.Max(0, Records.FavouriteClass());
            // Los dos bandos, por turnos: al abrir el juego toca uno y cambia cada ocho segundos.
            int bando = (portadaBando + (int)(Time.unscaledTime / 8f)) % 2;
            float heroH = height - 150f;
            float heroW = heroH * 0.64f;
            Rect figure = new Rect(width - heroW - 40f, 92f, heroW, heroH);
            if (figure.x > 740f)
            {
                Look.Glow(new Rect(figure.x - figure.width * 0.4f, figure.y + figure.height * 0.02f, figure.width * 1.8f, figure.height * 0.95f), new Color(1f, 0.72f, 0.42f, 0.22f));
                Look.Image(figure, Look.Icon(Records.Portrait(shown, bando)), Color.white);
                Look.FadeUp(new Rect(figure.x - 120f, height - 330f, width - figure.x + 120f, 330f), 1f, true, false);
                float nx = figure.x - 140f;
                Look.Text(new Rect(nx, height - 214f, width - nx - 60f, 20f), "CLASE", Look.Label, Look.Gold);
                Look.Text(new Rect(nx, height - 200f, width - nx - 60f, 70f), Records.ClassNames[shown].ToUpperInvariant(), Look.Mid(Look.Fit(Look.Huge, Records.ClassNames[shown].ToUpperInvariant(), width - nx - 60f)), Look.Paper);
                Look.Text(new Rect(nx, height - 134f, width - nx - 60f, 22f), ClassLine[shown], Look.Small, Look.PaperDim);
                int over = -1;
                for (int i = 0; i < Records.ClassNames.Length; i++)
                {
                    Rect ic = new Rect(nx + i * 52f, height - 100f, 46f, 46f);
                    bool on = ic.Contains(Event.current.mousePosition);
                    if (on) over = i;
                    Look.Round(ic, i == shown ? new Color(1f, 1f, 1f, 0.16f) : new Color(0f, 0f, 0f, 0.4f), 23f);
                    Look.Outline(ic, i == shown ? Look.Accent : new Color(1f, 1f, 1f, 0.12f), 23f);
                    Look.Image(new Rect(ic.x + 5f, ic.y + 5f, 36f, 36f), Look.Icon("Iconos/" + Records.ClassNames[i]), i == shown ? Color.white : new Color(1f, 1f, 1f, 0.6f));
                }
                if (Event.current.type == EventType.Repaint) previewClass = over;
            }

            // Partida rápida.
            Rect hero = new Rect(60f, 130f, 640f, 300f);
            Look.Glow(new Rect(hero.x - 160f, hero.y - 160f, 520f, 420f), new Color(1f, 0.6f, 0.2f, 0.14f));
            Look.Glass(hero, 16f, 0.74f);
            Look.Pill(new Rect(hero.x + 30f, hero.y + 22f, 132f, 26f), new Color(0.96f, 0.63f, 0.2f, 0.16f));
            Look.Text(new Rect(hero.x + 30f, hero.y + 22f, 132f, 26f), "PARTIDA RÁPIDA", Look.Mid(CenterLabelM()), Look.Gold);
            string mapName = quick == null ? "Sin escenarios" : GameSession.MapName(quick);
            // El nombre va en una sola línea: si no cabe a tamaño completo, se reduce lo justo.
            string bigName = mapName.ToUpperInvariant();
            if (heroStyle == null || heroText != bigName)
            {
                heroText = bigName;
                heroStyle = new GUIStyle(Look.Huge) { wordWrap = false };
                float measured = heroStyle.CalcSize(new GUIContent(bigName)).x;
                float room = hero.width - 64f;
                if (measured > room) heroStyle.fontSize = Mathf.Max(40, Mathf.FloorToInt(heroStyle.fontSize * room / measured));
            }
            Look.Text(new Rect(hero.x + 30f, hero.y + 46f, hero.width - 60f, 100f), bigName, Look.Mid(heroStyle), Look.Paper);
            if (quick != null)
            {
                MatchConfig c = quick.Config;
                float fx = hero.x + 32f;
                fx += Fact(fx, hero.y + 160f, "MODO", GameSession.ModeName(quick));
                fx += Fact(fx, hero.y + 160f, "COMBATIENTES", c.Size0 + " contra " + c.Size1);
                fx += Fact(fx, hero.y + 160f, "DURACIÓN", c.MaxMinutes + " min");
                Fact(fx, hero.y + 160f, "IA", DifficultyNames[1]);
            }
            Look.Text(new Rect(hero.x + 32f, hero.y + 214f, 360f, 44f), "Entras con una escuadra de bots en el bando republicano. Puedes cambiar de clase al desplegar.", Look.Small, Look.PaperDim);
            GUI.enabled = quick != null;
            if (Look.Primary(new Rect(hero.xMax - 250f, hero.yMax - 76f, 222f, 52f), "Al frente", "Intro")) QuickBattle();
            GUI.enabled = true;

            // Accesos.
            string[] titles = { "Personalizada", "Entrenamiento", "Espectador", "Galería" };
            string[] lines = { "Mapa, modo, bando y clase", "Campo de tiro y pista de medidas", "Solo bots, cámara libre", "Modelos y animaciones nuevos" };
            float tw = (hero.width - 3f * 12f) / 4f;
            for (int i = 0; i < titles.Length; i++)
            {
                Rect tile = new Rect(hero.x + i * (tw + 12f), hero.yMax + 14f, tw, 104f);
                if (Tile(tile, titles[i], lines[i]))
                {
                    if (i == 0) Open(Page.Custom);
                    else if (i == 1) Open(Page.Training);
                    else if (i == 2) { Preset(3); Open(Page.Custom); }
                    else
                    {
                        string error = Galeria.Abrir(session);
                        if (error != null) session.Say(error);
                    }
                }
            }

            // Parte de guerra y, debajo, guardado y salida.
            Rect news = new Rect(hero.x, hero.yMax + 132f, hero.width, 150f);
            Look.Panel(news);
            Look.Section(new Rect(news.x + 22f, news.y + 16f, news.width - 44f, 20f), "Parte de guerra", Look.Gold);
            Look.Text(new Rect(news.x + 22f, news.y + 44f, news.width - 44f, 100f),
                "Los mapas históricos son aproximaciones provisionales. En «Mapas» están ordenados por categorías, con su plano, su desnivel y los modos de cada uno. Detrás de este menú combaten bots de verdad.",
                Look.Small, Look.PaperDim);
            float bw = (hero.width - 12f) / 2f;
            float by = news.yMax + 12f;
            if (GameSession.HasSave())
            {
                if (Look.Button(new Rect(hero.x, by, bw, 44f), "Cargar batalla guardada", false, false, Look.Small)) session.LoadBattle();
            }
            if (Look.Button(new Rect(hero.x + bw + 12f, by, bw, 44f), "Salir del juego", false, false, Look.Small)) Application.Quit();
        }

        private int previewClass = -1;
        private GUIStyle centerLabelM;

        private GUIStyle CenterLabelM()
        {
            if (centerLabelM == null) centerLabelM = new GUIStyle(Look.Label) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            return centerLabelM;
        }

        private GUIStyle heroStyle;
        private string heroText;

        /// <summary>Dato pequeño de la tarjeta: rótulo arriba, valor debajo. Devuelve el ancho usado.</summary>
        private static float Fact(float x, float y, string label, string value)
        {
            float w = Mathf.Max(Look.Label.CalcSize(new GUIContent(label)).x, Look.Body.CalcSize(new GUIContent(value)).x) + 30f;
            Look.Text(new Rect(x, y, w, 18f), label, Look.Label, Look.PaperDim);
            Look.Text(new Rect(x, y + 18f, w, 26f), value, Look.Mid(Look.Body), Look.Paper);
            return w;
        }

        private static bool Tile(Rect r, string title, string line)
        {
            bool over = r.Contains(Event.current.mousePosition);
            if (over) Look.Glow(new Rect(r.x - 40f, r.y - 40f, r.width + 80f, r.height + 80f), new Color(1f, 0.65f, 0.25f, 0.12f));
            Look.Glass(r, 14f, over ? 0.86f : 0.7f);
            if (over) Look.Outline(r, new Color(0.96f, 0.63f, 0.2f, 0.7f), 14f);
            string head = title.ToUpperInvariant();
            Look.Text(new Rect(r.x + 16f, r.y + 14f, r.width - 50f, 30f), head, Look.Fit(Look.Heading, head, r.width - 50f), over ? Color.white : Look.Paper);
            Look.Text(new Rect(r.x + 16f, r.y + 50f, r.width - 28f, 44f), line, Look.Small, Look.PaperDim);
            Look.Text(new Rect(r.xMax - 30f, r.y + 12f, 20f, 30f), "›", Look.Heading, over ? Look.Accent : Look.PaperDim);
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed) Look.PlayClick();
            return pressed;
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
            if (which > 0 && !mediterranean && modes.IndexOf(GameSession.SectorAssault) >= 0)
            {
                int conquest = mode;
                mode = modes.IndexOf(GameSession.SectorAssault);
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

        /// <summary>Tiempo elegido para los mapas v2; -1, el del mapa.</summary>
        private int climate = -1;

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
            step = Look.Stepper(new Rect(x, y, col, h), "Mapa", GameSession.MapName(chosen) + (GameSession.PurposeRank(chosen) == 0 ? "" : " · " + GameSession.PurposeNames[GameSession.PurposeRank(chosen)].ToLower()));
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
            if (config.HasHeavy(size == 0 ? config.Size0 : size)) classes.Add(Arsenal.Heavy + 1);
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
            bool heavySquad = config.HasHeavy(people);
            int squads = config.SquadCount(people);
            step = Look.Stepper(new Rect(x2, y, col, h), "Escuadras por bando", heavySquad ? squads - 1 + " de " + squadSize + " y la de armas pesadas" : squads + " de hasta " + squadSize);
            if (step != 0) size = Mathf.Clamp(((people + squadSize - 1) / squadSize + step) * squadSize, squadSize, 96);
            y += h + gap;
            int[] durations = config.Offensive ? PhaseMinutes : ConquestMinutes;
            int durationIndex = Mathf.Max(0, System.Array.IndexOf(durations, minutes));
            string duration = minutes == 0 ? "La del mapa (" + config.MaxMinutes + " min)" : minutes + " min";
            step = Look.Stepper(new Rect(x2, y, col, h), config.Offensive ? "Tiempo por fase" : "Duración máxima", duration);
            if (step != 0) minutes = durations[Wrap(durationIndex + step, durations.Length)];
            y += h + gap;
            if (config.Modern)
            {
                int now = climate < 0 ? config.Climate : climate;
                step = Look.Stepper(new Rect(x2, y, col, h), "Tiempo", Weather.Names[now]);
                if (step != 0) climate = Wrap(now + step, Weather.Names.Length);
                y += h + gap;
            }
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
            if (Look.Primary(new Rect(area.xMax - 340f, area.yMax - 70f, 316f, 52f), go, "Intro") || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return && GUIUtility.keyboardControl == 0)) Begin();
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
            if (preview.Plantas.Length > 0)
                GUI.DrawTexture(new Rect(ox, oy, (float)preview.Width * k, (float)preview.Height * k), BattlefieldView.PuebloPlan(preview));
            foreach (Obstacle o in preview.Obstacles)
            {
                if (o.Points != null) continue;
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
            if (c.Modern && climate >= 0) c.Climate = climate;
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
        private int mapGroup;
        private List<Scenario> drills;
        private float slope;
        private World slopeOf;
        private static readonly int[] GroupOrder = { 0, 1, 3, 2, 4, 5, 6 };
        private static readonly string[] GroupAbout =
        {
            "Los mapas cuidados: batallas completas con todos los modos disponibles.",
            "Lugares y fechas reales, todavía como aproximación provisional; no son reconstrucciones exactas.",
            "Campos abstractos para probar la IA y las reglas.",
            "Sin historial ni experiencia: practica a tu ritmo.",
            "Muestras de edificios y utilería montadas en un mapa jugable.",
            "Versiones anteriores que se conservan para comparar.",
            "Escenarios sin clase declarada."
        };

        /// <summary>
        /// Ficha de cada mapa por categorías: imagen del juego, plano, medidas, desnivel, modos y combatientes, todo leído
        /// del escenario. Un mapa nuevo solo necesita sus archivos .scenario con 'clase', 'map', 'about' y 'feature'.
        /// </summary>
        private void Maps(Rect area)
        {
            LoadScenarios();
            Look.Panel(area);
            if (drills == null)
            {
                drills = new List<Scenario>();
                foreach (Scenario d in new[] { session.TrainingScenario(), session.TrainingScenario(GameSession.FlatRangeFile) }) if (d != null) drills.Add(d);
            }
            List<Scenario> all = new List<Scenario>(scenarios);
            all.AddRange(drills);
            float x = area.x + 24f;
            float y = area.y + 18f;
            // Categorías con algún mapa.
            List<int> groups = new List<int>();
            foreach (int g in GroupOrder) if (all.Exists(s => GameSession.PurposeRank(s) == g)) groups.Add(g);
            if (groups.Count == 0)
            {
                Look.Text(Inset(area, 24f), "No hay escenarios válidos. " + session.Message, Look.Body, Look.Bad);
                return;
            }
            if (!groups.Contains(mapGroup)) mapGroup = groups[0];
            float gw = (area.width - 48f - (groups.Count - 1) * 6f) / groups.Count;
            for (int i = 0; i < groups.Count; i++)
            {
                if (!Look.Button(new Rect(x + i * (gw + 6f), y, gw, 36f), GameSession.PurposeNames[groups[i]], groups[i] == mapGroup, false, Look.Small)) continue;
                mapGroup = groups[i];
                mapCard = 0;
            }
            y += 44f;
            Look.Text(new Rect(x, y, area.width - 48f, 22f), GroupAbout[mapGroup], Look.Small, Look.PaperDim);
            y += 32f;
            List<string> names = new List<string>();
            foreach (Scenario s in all)
            {
                string n = GameSession.MapName(s);
                if (GameSession.PurposeRank(s) == mapGroup && !names.Contains(n)) names.Add(n);
            }
            mapCard = Mathf.Clamp(mapCard, 0, names.Count - 1);
            const float listWidth = 250f;
            float row = Mathf.Clamp((area.yMax - 20f - y) / names.Count, 28f, 48f);
            for (int i = 0; i < names.Count; i++)
                if (Look.Button(new Rect(x, y + i * row, listWidth, row - 6f), names[i], i == mapCard, false, Look.Small)) mapCard = i;
            string name = names[mapCard];
            List<Scenario> family = all.FindAll(s => GameSession.PurposeRank(s) == mapGroup && GameSession.MapName(s) == name);
            Scenario chosen = family.Find(s => GameSession.ModeName(s) == "Conquista") ?? family[0];
            float cx = x + listWidth + 20f;
            float cw = area.xMax - 24f - cx;
            Look.Text(new Rect(cx, y - 4f, cw, 30f), name.ToUpper(), Look.Heading, Look.Gold);

            // Imagen y plano, lado con lado.
            float half = (cw - 14f) / 2f, top = y + 32f;
            float tall = Mathf.Min(half * 0.5625f, 236f);
            Rect photo = new Rect(cx, top, half, tall);
            Texture2D image = MapPhotos.Of(name);
            Look.Fill(photo, new Color(0.1f, 0.095f, 0.085f, 0.9f));
            if (image != null) GUI.DrawTexture(photo, image, ScaleMode.ScaleAndCrop);
            else Look.Text(new Rect(photo.x + 20f, photo.y, photo.width - 40f, photo.height), "La imagen se toma del propio juego la primera vez que abres este mapa.", Look.Mid(Look.Center), Look.Pending);
            Look.Frame(photo, new Color(0f, 0f, 0f, 0.6f), 2f);
            MapPreview(new Rect(cx + half + 14f, top, half, tall), chosen);
            if (slopeOf != preview)
            {
                slopeOf = preview;
                slope = Slope(preview);
            }

            // Datos en fila.
            float ty = top + tall + 14f, fx = cx;
            fx += Fact(fx, ty, "DIMENSIONES", Mathf.RoundToInt((float)chosen.Width) + " × " + Mathf.RoundToInt((float)chosen.Height) + " m");
            fx += Fact(fx, ty, "DESNIVEL", slope < 1f ? "Llano" : Mathf.RoundToInt(slope) + " m");
            fx += Fact(fx, ty, "RECOMENDADO", chosen.Config.Size0 + " contra " + chosen.Config.Size1);
            List<string> modesHere = new List<string>();
            foreach (Scenario s in family)
            {
                string m = GameSession.ModeName(s);
                if (!modesHere.Contains(m)) modesHere.Add(m);
            }
            fx += Fact(fx, ty, modesHere.Count > 1 ? "MODOS" : "MODO", string.Join(" · ", modesHere.ToArray()));
            Fact(fx, ty, "SECTORES", chosen.Sectors.Count.ToString());
            ty += 56f;
            if (!string.IsNullOrEmpty(chosen.About))
            {
                Look.Text(new Rect(cx, ty, cw, 62f), chosen.About, Look.Small, Look.Paper);
                ty += 66f;
            }
            // Los rasgos llegan hasta donde empieza el botón; los que no caben no se cortan a media línea.
            string features = "";
            int room = Mathf.Max(0, Mathf.FloorToInt((area.yMax - 84f - ty) / 20f));
            for (int i = 0; i < chosen.Features.Count && i < room; i++) features += "· " + chosen.Features[i] + "\n";
            if (features.Length > 0) Look.Text(new Rect(cx, ty, cw, room * 20f + 4f), features, Look.Small, Look.PaperDim);
            if (!Look.Primary(new Rect(area.xMax - 340f, area.yMax - 70f, 316f, 52f), chosen.Config.Training ? "Entrenar aquí" : "Jugar en este mapa")) return;
            if (chosen.Config.Training)
            {
                drills = null;
                StartDrill(chosen);
                return;
            }
            Preset(1);
            mode = Mathf.Max(0, modes.IndexOf(GameSession.ModeName(chosen)));
            map = Mathf.Max(0, MapsOfMode().IndexOf(scenarios.IndexOf(chosen)));
            Open(Page.Custom);
        }

        /// <summary>Metros entre el punto más bajo y el más alto del mapa, en una rejilla de 48 por 48.</summary>
        private static float Slope(World w)
        {
            double low = double.MaxValue, high = double.MinValue;
            for (int i = 0; i <= 48; i++)
                for (int j = 0; j <= 48; j++)
                {
                    double g = w.Ground(w.Width * i / 48.0, w.Height * j / 48.0);
                    low = System.Math.Min(low, g);
                    high = System.Math.Max(high, g);
                }
            return (float)(high - low);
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
            if (Look.Primary(new Rect(r.x, r.y + 260f, 380f, 50f), "Campo de tiro")) StartDrill(session.TrainingScenario());
            if (Look.Button(new Rect(r.x, r.y + 322f, 380f, 44f), "Escaramuza de práctica (Recluta)"))
            {
                Preset(0);
                difficulty = 0;
                Begin();
            }
            // L0-01: campo llano con blancos a 50-200 m y una pista de medidas fijas; cámaras F6, F7, F8 y F10.
            if (Look.Button(new Rect(r.x, r.y + 378f, 380f, 44f), "Campo de pruebas plano (L0)")) StartDrill(session.TrainingScenario(GameSession.FlatRangeFile));
            Look.Text(new Rect(r.x + 396f, r.y + 378f, r.width - 396f, 44f),
                "Muro, parapeto, escalón, ventana, puerta y rampa de medidas fijas detrás de la línea de tiro. " + Keys.Name(Act.Spectate) + " para observar y 6, 7, 8 o 9 para las cámaras.",
                Look.Tiny, Look.PaperDim);
            // Galería: llano sin enemigos con los edificios, soldados, armas y animaciones exportados de Blender.
            if (Look.Button(new Rect(r.x, r.y + 434f, 380f, 44f), "Galería de modelos (sin enemigos)"))
            {
                string error = Galeria.Abrir(session);
                if (error != null) session.Say(error);
            }
            Look.Text(new Rect(r.x + 396f, r.y + 434f, r.width - 396f, 44f),
                "Todas las armas, soldados, edificios y animaciones en un llano. H muestra los controles y Esc vuelve aquí.",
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
