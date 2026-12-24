using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Ajustes del juego. Lo comparten el menú principal y el menú de pausa.</summary>
    public static class SettingsPanel
    {
        private static readonly string[] Tabs = { "Pantalla", "Gráficos", "Controles", "Sonido", "Interfaz", "Accesibilidad", "Idioma" };
        private static int tab;
        private static int capturing = -1;
        private static Vector2 scroll;
        private static List<Vector2Int> resolutions;

        public static void Draw(Rect area)
        {
            float x = area.x;
            float w = area.width;
            float tabWidth = (w - (Tabs.Length - 1) * 6f) / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (Look.Button(new Rect(x + i * (tabWidth + 6f), area.y, tabWidth, 38f), Tabs[i], tab == i, false, Look.Small))
                {
                    tab = i;
                    capturing = -1;
                }
            }
            float y = area.y + 54f;
            bool changed = false;
            const float h = 40f;
            const float gap = 6f;
            if (tab == 0)
            {
                if (resolutions == null) resolutions = Prefs.Resolutions();
                int current = resolutions.IndexOf(new Vector2Int(Prefs.Width > 0 ? Prefs.Width : Screen.width, Prefs.Height > 0 ? Prefs.Height : Screen.height));
                if (current < 0) current = resolutions.Count - 1;
                string shown = resolutions[current].x + " × " + resolutions[current].y;
                int step = Look.Stepper(new Rect(x, y, w, h), "Resolución", shown);
                if (step != 0)
                {
                    current = Mathf.Clamp(current + step, 0, resolutions.Count - 1);
                    Prefs.Width = resolutions[current].x;
                    Prefs.Height = resolutions[current].y;
                    changed = true;
                }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Modo de pantalla", Prefs.WindowNames[Prefs.Window]);
                if (step != 0) { Prefs.Window = Wrap(Prefs.Window + step, Prefs.WindowNames.Length); changed = true; }
                y += h + gap;
                bool vsync = Look.Toggle(new Rect(x, y, w, h), "Sincronización vertical", Prefs.VSync);
                if (vsync != Prefs.VSync) { Prefs.VSync = vsync; changed = true; }
                y += h + gap;
                int fps = System.Array.IndexOf(Prefs.FpsOptions, Prefs.Fps);
                if (fps < 0) fps = 0;
                GUI.enabled = !Prefs.VSync;
                step = Look.Stepper(new Rect(x, y, w, h), "Límite de fotogramas", Prefs.VSync ? "el del monitor" : Prefs.Fps <= 0 ? "Sin límite" : Prefs.Fps + " FPS");
                GUI.enabled = true;
                if (step != 0 && !Prefs.VSync) { Prefs.Fps = Prefs.FpsOptions[Wrap(fps + step, Prefs.FpsOptions.Length)]; changed = true; }
                y += h + gap;
                float fov = Look.Slider(new Rect(x, y, w, h), "Campo de visión", Prefs.Fov, 60f, 100f, (int)Prefs.Fov + "°");
                if (Mathf.Abs(fov - Prefs.Fov) > 0.01f) { Prefs.Fov = Mathf.Round(fov); changed = true; }
                y += h + gap;
                if (Application.isEditor) Look.Text(new Rect(x, y + 6f, w, 40f), "En el editor de Unity la resolución y el modo de pantalla no cambian; sí en el ejecutable.", Look.Small, Look.Pending);
            }
            else if (tab == 1)
            {
                int step = Look.Stepper(new Rect(x, y, w, h), "Calidad gráfica", Prefs.QualityNames[Prefs.Quality]);
                if (step != 0) { Prefs.Preset(Prefs.Quality + step); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Sombras", Prefs.ShadowNames[Prefs.Shadows]);
                if (step != 0) { Prefs.Shadows = Mathf.Clamp(Prefs.Shadows + step, 0, Prefs.ShadowNames.Length - 1); changed = true; }
                y += h + gap;
                float far = Look.Slider(new Rect(x, y, w, h), "Distancia de dibujado", Prefs.DrawDistance, 250f, 1500f, (int)Prefs.DrawDistance + " m");
                if (Mathf.Abs(far - Prefs.DrawDistance) > 1f) { Prefs.DrawDistance = Mathf.Round(far / 10f) * 10f; changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Vegetación", Prefs.QualityNames[Prefs.Vegetation]);
                if (step != 0) { Prefs.Vegetation = Mathf.Clamp(Prefs.Vegetation + step, 0, Prefs.QualityNames.Length - 1); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Detalle de los edificios", Prefs.QualityNames[Prefs.Detail]);
                if (step != 0) { Prefs.Detail = Mathf.Clamp(Prefs.Detail + step, 0, Prefs.QualityNames.Length - 1); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Polvo, humo y fuego", Prefs.QualityNames[Prefs.Particles]);
                if (step != 0) { Prefs.Particles = Mathf.Clamp(Prefs.Particles + step, 0, Prefs.QualityNames.Length - 1); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Niebla baja y rayos de sol", Prefs.Quality < 2 ? "Con calidad Alta" : Prefs.AirNames[Prefs.Air]);
                if (step != 0) { Prefs.Air = Mathf.Clamp(Prefs.Air + step, 0, Prefs.AirNames.Length - 1); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Resolución interna", Prefs.EscalaNames[Prefs.Escala]);
                if (step != 0) { Prefs.Escala = Wrap(Prefs.Escala + step, Prefs.EscalaNames.Length); changed = true; }
                y += h + gap;
                bool animated = Look.Toggle(new Rect(x, y, w, h), "Soldados animados (modelos nuevos)", Prefs.NewSoldiers);
                if (animated != Prefs.NewSoldiers) { Prefs.NewSoldiers = animated; changed = true; }
                y += h + gap + 8f;
                Look.Text(new Rect(x, y, w, 80f), "La calidad fija de una vez todos los de abajo, el suavizado de bordes y el filtrado de texturas. Después puedes cambiar cada uno por separado. La resolución interna automática solo baja si la gráfica no llega a 60 FPS.", Look.Small, Look.PaperDim);
            }
            else if (tab == 2)
            {
                float s = Look.Slider(new Rect(x, y, w, h), "Sensibilidad del ratón", Prefs.Sensitivity, 0.1f, 4f, Prefs.Sensitivity.ToString("0.00"));
                if (Mathf.Abs(s - Prefs.Sensitivity) > 0.001f) { Prefs.Sensitivity = s; changed = true; }
                y += h + gap;
                float a = Look.Slider(new Rect(x, y, w, h), "Sensibilidad apuntando", Prefs.AimSensitivity, 0.2f, 1.5f, Prefs.AimSensitivity.ToString("0.00"));
                if (Mathf.Abs(a - Prefs.AimSensitivity) > 0.001f) { Prefs.AimSensitivity = a; changed = true; }
                y += h + gap;
                bool invert = Look.Toggle(new Rect(x, y, w, h), "Invertir el eje vertical", Prefs.InvertY);
                if (invert != Prefs.InvertY) { Prefs.InvertY = invert; changed = true; }
                y += h + gap + 6f;
                Look.Text(new Rect(x, y, w, 24f), "Teclas (pulsa una acción y después la tecla nueva; Esc cancela)", Look.Small, Look.PaperDim);
                y += 28f;
                Rect view = new Rect(x, y, w, area.yMax - y - 50f);
                float rows = Prefs.Keys.Length * 36f;
                scroll = GUI.BeginScrollView(view, scroll, new Rect(0f, 0f, w - 20f, rows));
                for (int i = 0; i < Prefs.Keys.Length; i++)
                {
                    Rect r = new Rect(0f, i * 36f, w - 20f, 32f);
                    string value = capturing == i ? "pulsa una tecla…" : Prefs.KeyName(Prefs.Keys[i]);
                    if (Look.Button(r, Prefs.ActionNames[i] + "   <color=" + Look.Hex(Look.Gold) + ">" + value + "</color>", capturing == i, false, Look.Small)) capturing = i;
                }
                GUI.EndScrollView();
                if (Look.Button(new Rect(x, area.yMax - 42f, 380f, 38f), "Restablecer el esquema " + Prefs.SchemeName, false, false, Look.Small))
                {
                    Prefs.ResetKeys();
                    changed = true;
                }
                Event e = Event.current;
                if (capturing >= 0 && e.type == EventType.KeyDown && e.keyCode != KeyCode.None)
                {
                    if (e.keyCode != KeyCode.Escape)
                    {
                        Prefs.Keys[capturing] = e.keyCode;
                        changed = true;
                    }
                    capturing = -1;
                    e.Use();
                }
            }
            else if (tab == 3)
            {
                Prefs.Master = Volume(x, ref y, w, "Volumen general", Prefs.Master, ref changed);
                Prefs.Effects = Volume(x, ref y, w, "Efectos (los tres siguientes)", Prefs.Effects, ref changed);
                Prefs.Weapons = Volume(x, ref y, w, "   Armas y explosiones", Prefs.Weapons, ref changed);
                Prefs.Vehicles = Volume(x, ref y, w, "   Vehículos", Prefs.Vehicles, ref changed);
                Prefs.Actions = Volume(x, ref y, w, "   Pasos, voces y herramientas", Prefs.Actions, ref changed);
                Prefs.Music = Volume(x, ref y, w, "Ambiente", Prefs.Music, ref changed);
                Prefs.Interface = Volume(x, ref y, w, "Interfaz", Prefs.Interface, ref changed);
                Look.Text(new Rect(x, y + 8f, w, 60f), "Ambiente: viento, pájaros, agua y combate lejano. Aún no hay música compuesta.", Look.Small, Look.Pending);
            }
            else if (tab == 4)
            {
                int step = Look.Stepper(new Rect(x, y, w, h), "Interfaz en combate", Prefs.HudNames[Prefs.Hud]);
                if (step != 0) { Prefs.Hud = Wrap(Prefs.Hud + step, Prefs.HudNames.Length); changed = true; }
                y += h + gap;
                step = Look.Stepper(new Rect(x, y, w, h), "Mira", Prefs.CrosshairNames[Prefs.Crosshair]);
                if (step != 0) { Prefs.Crosshair = Wrap(Prefs.Crosshair + step, Prefs.CrosshairNames.Length); changed = true; }
                y += h + gap;
                bool hints = Look.Toggle(new Rect(x, y, w, h), "Consejos en pantalla", Prefs.Hints);
                if (hints != Prefs.Hints) { Prefs.Hints = hints; changed = true; }
                y += h + gap + 8f;
                Look.Text(new Rect(x, y, w, 90f), "Completa: todo. Reducida: sin minimapa ni escuadra. Inmersiva: solo lo imprescindible, y el marcador al pulsar la tecla de interfaz (" + Keys.Name(Act.Interface) + ").", Look.Small, Look.PaperDim);
            }
            else if (tab == 5)
            {
                float bob = Look.Slider(new Rect(x, y, w, h), "Balanceo de la vista al andar", Prefs.HeadBob, 0f, 1f, Percent(Prefs.HeadBob));
                if (Mathf.Abs(bob - Prefs.HeadBob) > 0.001f) { Prefs.HeadBob = bob; changed = true; }
                y += h + gap;
                float shake = Look.Slider(new Rect(x, y, w, h), "Temblor por explosiones", Prefs.CameraShake, 0f, 1f, Percent(Prefs.CameraShake));
                if (Mathf.Abs(shake - Prefs.CameraShake) > 0.001f) { Prefs.CameraShake = shake; changed = true; }
                y += h + gap;
                float size = Look.Slider(new Rect(x, y, w, h), "Tamaño de la interfaz en combate", Prefs.HudScale, 0.8f, 1.25f, Percent(Prefs.HudScale));
                if (Mathf.Abs(size - Prefs.HudScale) > 0.001f) { Prefs.HudScale = Mathf.Round(size * 20f) / 20f; changed = true; }
                y += h + gap;
                bool toggle = Look.Toggle(new Rect(x, y, w, h), "Apuntar sin mantener el botón", Prefs.AimToggle);
                if (toggle != Prefs.AimToggle) { Prefs.AimToggle = toggle; changed = true; }
                y += h + gap + 8f;
                Look.Text(new Rect(x, y, w, 90f), "Los bandos van en violeta y ámbar, que se distinguen con las formas habituales de daltonismo. La sensibilidad, el campo de visión y todas las teclas se cambian en Pantalla y Controles.", Look.Small, Look.PaperDim);
            }
            else
            {
                Look.Stepper(new Rect(x, y, w, h), "Idioma", Prefs.Languages[0]);
                Look.Text(new Rect(x, y + h + 14f, w, 60f), "Por ahora el juego está solo en castellano. Otros idiomas: pendiente.", Look.Small, Look.Pending);
            }
            if (changed)
            {
                Prefs.Save();
                Prefs.Apply();
            }
        }

        private static string Percent(float v) { return (int)(v * 100f + 0.5f) + " %"; }

        private static float Volume(float x, ref float y, float w, string label, float value, ref bool changed)
        {
            float v = Look.Slider(new Rect(x, y, w, 40f), label, value, 0f, 1f, (int)(value * 100f + 0.5f) + " %");
            y += 46f;
            if (Mathf.Abs(v - value) > 0.001f) changed = true;
            return v;
        }

        private static int Wrap(int value, int count)
        {
            return (value % count + count) % count;
        }

        /// <summary>Hay una tecla esperando a ser asignada: Esc no debe cerrar el panel.</summary>
        public static bool Capturing { get { return capturing >= 0; } }
    }
}
