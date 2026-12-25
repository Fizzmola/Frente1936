using System.Collections.Generic;
using UnityEngine;

using Frente.Core;

namespace Frente.Game
{
    /// <summary>
    /// Identidad visual de Frente 1936. Paneles de pizarra casi negra con filete fino y escuadras en las
    /// esquinas, blanco hueso para el texto y un solo color de acción (ámbar). Tipografía condensada del
    /// sistema (Bahnschrift en Windows) para rótulos y números, como en un parte o una placa militar.
    /// Sonidos de interfaz sintetizados al arrancar.
    /// </summary>
    public static class Look
    {
        // Superficies.
        public static readonly Color Ink = new Color(0.047f, 0.05f, 0.048f, 0.9f);
        public static readonly Color InkSoft = new Color(0.047f, 0.05f, 0.048f, 0.62f);
        public static readonly Color InkLight = new Color(0.13f, 0.135f, 0.13f, 0.92f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.09f);
        public static readonly Color LineStrong = new Color(1f, 1f, 1f, 0.22f);
        // Texto.
        public static readonly Color Paper = new Color(0.93f, 0.915f, 0.875f);
        public static readonly Color PaperDim = new Color(0.93f, 0.915f, 0.875f, 0.58f);
        public static readonly Color Pending = new Color(0.55f, 0.55f, 0.52f);
        // Acción y estado. Ámbar para lo que se puede pulsar o lo elegido; rojo solo para peligro.
        public static readonly Color Accent = new Color(0.96f, 0.63f, 0.2f);
        public static readonly Color Gold = new Color(0.98f, 0.77f, 0.42f);
        public static readonly Color Good = new Color(0.56f, 0.82f, 0.5f);
        public static readonly Color Bad = new Color(0.94f, 0.33f, 0.27f);
        /// <summary>Republicanos en morado de la tricolor; nacionales en gualda. Se distinguen también con daltonismo rojo-verde.</summary>
        public static readonly Color[] Side = { new Color(0.66f, 0.55f, 0.98f), new Color(0.97f, 0.73f, 0.28f) };
        public static readonly Color Neutral = new Color(0.9f, 0.89f, 0.85f);

        public static GUIStyle Huge;
        public static GUIStyle Title;
        public static GUIStyle Heading;
        public static GUIStyle Body;
        public static GUIStyle Small;
        public static GUIStyle Tiny;
        public static GUIStyle Center;
        public static GUIStyle Right;
        public static GUIStyle Big;
        public static GUIStyle Field;
        /// <summary>Rótulo pequeño en mayúsculas condensadas, para cabeceras de bloque ("ARMA PRINCIPAL").</summary>
        public static GUIStyle Label;
        /// <summary>Tecla en una placa ("Espacio", "R").</summary>
        public static GUIStyle KeyCap;

        private static Font display;
        private static Font text;
        private static Font light;
        private static Texture2D fadeRight;
        private static Texture2D fadeUp;
        private static Texture2D fadeCorner;
        private static AudioSource voice;
        private static AudioClip hover;
        private static AudioClip click;
        private static AudioClip back;
        private static string hovered = "";
        private static string hoveredNow = "";
        private static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        public static void Prepare(GameObject owner)
        {
            if (voice != null) return;
            fadeRight = Ramp(true);
            fadeUp = Ramp(false);
            voice = owner.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            hover = Synth.Tone("Interfaz: paso", 0.03f, 1700f, 1500f, 0.08f);
            click = Synth.Click("Interfaz: pulsar");
            back = Synth.Tone("Interfaz: volver", 0.08f, 480f, 360f, 0.22f);
        }

        /// <summary>
        /// Estilos de texto. Unity solo deja leer GUI.skin dentro de OnGUI:
        /// cada OnGUI lo llama al empezar y solo la primera vez hace algo.
        /// </summary>
        public static void Styles()
        {
            if (Body != null) return;
            // Letras del sistema: el juego no incluye ninguna fuente. Bahnschrift trae Windows 10 y 11.
            // Solo familias que Unity puede abrir por nombre. Las instancias con nombre de Bahnschrift («SemiBold
            // Condensed», «Light Condensed»…) figuran como instaladas, pero Unity no carga su cara, no pasa a la
            // siguiente de la lista y dibuja el texto vacío (visto en el registro del juego compilado).
            display = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI Semibold", "Arial" }, 32);
            text = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 16);
            // Titulares y números grandes en peso fino, como en los shooters actuales.
            // Tampoco valen pesos sueltos como «Segoe UI Light»: Unity busca por familia. Bahnschrift en peso normal.
            light = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 48);
            Huge = Style(light, 96, FontStyle.Normal, TextAnchor.UpperLeft);
            Title = Style(display, 46, FontStyle.Bold, TextAnchor.UpperLeft);
            Heading = Style(display, 26, FontStyle.Bold, TextAnchor.UpperLeft);
            Big = Style(light, 64, FontStyle.Normal, TextAnchor.MiddleRight);
            Label = Style(display, 15, FontStyle.Bold, TextAnchor.UpperLeft);
            Body = Style(text, 18, FontStyle.Normal, TextAnchor.UpperLeft);
            Body.wordWrap = true;
            Small = Style(text, 15, FontStyle.Normal, TextAnchor.UpperLeft);
            Small.wordWrap = true;
            Tiny = Style(text, 12, FontStyle.Normal, TextAnchor.UpperLeft);
            Center = Style(text, 16, FontStyle.Normal, TextAnchor.MiddleCenter);
            Right = Style(text, 16, FontStyle.Normal, TextAnchor.MiddleRight);
            KeyCap = Style(display, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            Field = new GUIStyle(GUI.skin.textField) { fontSize = 18, alignment = TextAnchor.MiddleLeft, font = text };
            Field.normal.background = Solid(new Color(0.09f, 0.095f, 0.09f, 0.95f));
            Field.focused.background = Solid(new Color(0.14f, 0.145f, 0.14f, 1f));
            Field.normal.textColor = Paper;
            Field.focused.textColor = Paper;
            Field.padding = new RectOffset(10, 10, 4, 4);
        }

        private static GUIStyle Style(Font font, int size, FontStyle style, TextAnchor anchor)
        {
            GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style, alignment = anchor, wordWrap = false, richText = true };
            if (font != null) s.font = font;
            s.normal.textColor = Color.white;
            return s;
        }

        public static Texture2D Solid(Color color)
        {
            Texture2D t = new Texture2D(1, 1);
            t.SetPixel(0, 0, color);
            t.Apply();
            return t;
        }

        /// <summary>Degradado de opaco a transparente, hacia la derecha o hacia arriba.</summary>
        private static Texture2D Ramp(bool horizontal)
        {
            Texture2D t = new Texture2D(horizontal ? 64 : 1, horizontal ? 1 : 64);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int i = 0; i < 64; i++)
            {
                float a = 1f - i / 63f;
                Color c = new Color(0.03f, 0.033f, 0.032f, a * a * 0.96f);
                if (horizontal) t.SetPixel(i, 0, c);
                else t.SetPixel(0, i, c);
            }
            t.Apply();
            return t;
        }

        // ---- formas: esquinas redondeadas, chaflán, píldora y halo ---------------
        // Texturas pequeñas generadas al vuelo y dibujadas en nueve trozos (GUIStyle.border): la esquina no se deforma.

        private static readonly int[] Radii = { 2, 3, 4, 6, 8, 10, 12, 16 };
        private static readonly Dictionary<int, GUIStyle> shapes = new Dictionary<int, GUIStyle>();
        private static Texture2D glow;

        private static GUIStyle Shape(int kind, int radius)
        {
            int key = kind * 100 + radius;
            GUIStyle st;
            if (shapes.TryGetValue(key, out st) && st.normal.background != null) return st;
            int size = radius * 2 + 4;
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = x + 0.5f, cy = y + 0.5f;
                    float a;
                    if (kind == 2)
                    {
                        // Chaflán: esquina superior izquierda e inferior derecha cortadas en diagonal.
                        float yd = size - cy; // de arriba abajo
                        float d1 = (cx + yd) - (radius + 1f);
                        float d2 = ((size - cx) + cy) - (radius + 1f);
                        a = Mathf.Clamp01(Mathf.Min(d1, d2) / 1.4f + 0.5f);
                        a *= Mathf.Clamp01(Mathf.Min(Mathf.Min(cx, size - cx), Mathf.Min(cy, size - cy)) - 0.5f);
                    }
                    else
                    {
                        // Distancia al rectángulo redondeado (borde de 1 px fuera).
                        float qx = Mathf.Max(Mathf.Abs(cx - half) - (half - 1f - radius), 0f);
                        float qy = Mathf.Max(Mathf.Abs(cy - half) - (half - 1f - radius), 0f);
                        float d = Mathf.Sqrt(qx * qx + qy * qy) - radius;
                        a = Mathf.Clamp01(0.5f - d);
                        if (kind == 1) a *= Mathf.Clamp01(d + 1.7f); // solo el anillo
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            t.SetPixels(px);
            t.Apply();
            st = new GUIStyle();
            st.normal.background = t;
            int b = radius + 2;
            st.border = new RectOffset(b, b, b, b);
            shapes[key] = st;
            return st;
        }

        private static int Radius(Rect r, float wanted)
        {
            float max = Mathf.Min(r.width, r.height) / 2f;
            int best = Radii[0];
            foreach (int k in Radii)
            {
                if (k <= wanted + 0.01f && k <= max) best = k;
            }
            return best;
        }

        private static void DrawShape(Rect r, Color c, GUIStyle st)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color before = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * before.a);
            GUI.Label(r, "", st);
            GUI.color = before;
        }

        /// <summary>Rectángulo de esquinas redondeadas.</summary>
        public static void Round(Rect r, Color c, float radius = 8f)
        {
            DrawShape(r, c, Shape(0, Radius(r, radius)));
        }

        /// <summary>Contorno fino redondeado.</summary>
        public static void Outline(Rect r, Color c, float radius = 8f)
        {
            DrawShape(r, c, Shape(1, Radius(r, radius)));
        }

        /// <summary>Forma con dos esquinas cortadas en diagonal, para la acción principal.</summary>
        public static void Chamfer(Rect r, Color c, float cut = 12f)
        {
            DrawShape(r, c, Shape(2, Radius(r, cut)));
        }

        /// <summary>Píldora: tan redondeada como permita su alto.</summary>
        public static void Pill(Rect r, Color c)
        {
            Round(r, c, r.height / 2f);
        }

        /// <summary>Halo radial suave, para iluminar por detrás al soldado o un objetivo.</summary>
        public static void Glow(Rect r, Color c)
        {
            if (glow == null)
            {
                const int n = 96;
                glow = new Texture2D(n, n, TextureFormat.RGBA32, false);
                glow.wrapMode = TextureWrapMode.Clamp;
                glow.filterMode = FilterMode.Bilinear;
                Color[] px = new Color[n * n];
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        px[y * n + x] = new Color(1f, 1f, 1f, d * d * d);
                    }
                }
                glow.SetPixels(px);
                glow.Apply();
            }
            Color before = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * before.a);
            GUI.DrawTexture(r, glow);
            GUI.color = before;
        }

        /// <summary>Panel de cristal: oscuro translúcido, esquinas suaves, contorno claro y un brillo fino arriba.</summary>
        public static void Glass(Rect r, float radius = 12f, float alpha = 0.72f)
        {
            Round(r, new Color(0.055f, 0.06f, 0.065f, alpha), radius);
            Outline(r, new Color(1f, 1f, 1f, 0.1f), radius);
            Fill(new Rect(r.x + radius, r.y + 1f, r.width - radius * 2f, 1f), new Color(1f, 1f, 1f, 0.08f));
        }

        /// <summary>Degradado oscuro desde arriba, para despegar la barra superior sin una franja maciza.</summary>
        public static void FadeDown(Rect area, float alpha)
        {
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * before.a);
            if (fadeUp == null) fadeUp = Ramp(false);
            GUI.DrawTextureWithTexCoords(area, fadeUp, new Rect(0f, 1f, 1f, -1f));
            GUI.color = before;
        }

        /// <summary>Retrato de clase o silueta de arma renderizados en Blender (Resources/UI). Null si no hay.</summary>
        public static Texture2D Icon(string path)
        {
            Texture2D t;
            if (icons.TryGetValue(path, out t) && t != null) return t;
            t = Resources.Load<Texture2D>("UI/" + path);
            icons[path] = t;
            return t;
        }

        /// <summary>Silueta del arma por su nombre: «Fusil con visor» → UI/Armas/fusil_con_visor.</summary>
        public static Texture2D WeaponIcon(string weaponName)
        {
            if (string.IsNullOrEmpty(weaponName)) return null;
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            foreach (char c in weaponName.ToLowerInvariant())
            {
                switch (c)
                {
                    case 'á': b.Append('a'); break;
                    case 'é': b.Append('e'); break;
                    case 'í': b.Append('i'); break;
                    case 'ó': b.Append('o'); break;
                    case 'ú': b.Append('u'); break;
                    case 'ñ': b.Append('n'); break;
                    case ' ': b.Append('_'); break;
                    default: b.Append(c); break;
                }
            }
            return Icon("Armas/" + b);
        }

        /// <summary>Dibuja una imagen encajada en el rectángulo sin deformarla.</summary>
        public static void Image(Rect r, Texture2D t, Color tint)
        {
            if (t == null) return;
            Color before = GUI.color;
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * before.a);
            GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
            GUI.color = before;
        }

        // ---- sonido ---------------------------------------------------------

        public static void PlayClick()
        {
            if (voice != null) voice.PlayOneShot(click, Prefs.Interface);
        }

        public static void PlayBack()
        {
            if (voice != null) voice.PlayOneShot(back, Prefs.Interface);
        }

        /// <summary>Llamar al final de cada OnGUI: suena al pasar por encima de un control nuevo.</summary>
        public static void EndFrame()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (hoveredNow != hovered && hoveredNow != "" && voice != null) voice.PlayOneShot(hover, Prefs.Interface * 0.5f);
            hovered = hoveredNow;
            hoveredNow = "";
        }

        // ---- dibujo ---------------------------------------------------------

        public static void Fill(Rect area, Color color)
        {
            Color before = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * before.a);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = before;
        }

        public static void Disc(float x, float y, float radius, Color color)
        {
            Circulo(ref disc, 0, x, y, radius, color);
        }

        /// <summary>Circunferencia fina y limpia.</summary>
        public static void Ring(float x, float y, float radius, Color color) { Circulo(ref ring, 1, x, y, radius, color); }

        /// <summary>Punta de flecha que mira hacia arriba; 'degrees' la gira en el sentido del reloj.</summary>
        public static void Arrow(float x, float y, float radius, float degrees, Color color)
        {
            // Con la interfaz escalada, RotateAroundPivot gira sobre otro punto: se compone a mano.
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.TRS(new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.Translate(new Vector3(-x, -y, 0f));
            Circulo(ref arrow, 2, x, y, radius, color);
            GUI.matrix = before;
        }

        /// <summary>Abanico de lo que se tiene delante, que se apaga hacia fuera.</summary>
        public static void Cone(float x, float y, float radius, float degrees, Color color)
        {
            // Con la interfaz escalada, RotateAroundPivot gira sobre otro punto: se compone a mano.
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.TRS(new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.Translate(new Vector3(-x, -y, 0f));
            Circulo(ref cone, 3, x, y, radius, color);
            GUI.matrix = before;
        }

        private static Texture2D disc, ring, arrow, cone;

        private static void Circulo(ref Texture2D image, int kind, float x, float y, float radius, Color color)
        {
            if (image == null)
            {
                const int n = 128;
                image = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                Color32[] px = new Color32[n * n];
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float u = (i + 0.5f) / n * 2f - 1f, v = (j + 0.5f) / n * 2f - 1f, r = Mathf.Sqrt(u * u + v * v), a;
                        if (kind == 0) a = (0.97f - r) * n / 2f;
                        else if (kind == 1) a = (0.045f - Mathf.Abs(r - 0.93f)) * n / 2f;
                        else if (kind == 2) a = Mathf.Min((0.95f - v) * 0.42f - Mathf.Abs(u) * 0.95f + 0.02f, v + 0.75f - 0.32f * (1f - Mathf.Abs(u) * 1.6f)) * n / 2f;
                        else a = v <= 0f ? 0f : Mathf.Clamp01((0.62f - Mathf.Abs(Mathf.Atan2(u, v))) * 12f) * Mathf.Clamp01(1f - r);
                        px[j * n + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                    }
                image.SetPixels32(px);
                image.Apply();
            }
            Color before = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * before.a);
            GUI.DrawTexture(new Rect(x - radius, y - radius, radius * 2f, radius * 2f), image);
            GUI.color = before;
        }

        public static void PlanStreet(StreetSegment street, float mapX, float mapY, float scale)
        {
            float x = mapX + (float)street.Ax * scale;
            float y = mapY + (float)street.Ay * scale;
            float dx = (float)(street.Bx - street.Ax), dy = (float)(street.By - street.Ay);
            float width = Mathf.Max(1f, (float)street.Width * scale);
            Matrix4x4 original = GUI.matrix;
            // Componer en coordenadas del HUD conserva su escala y su origen.
            GUI.matrix = original * Matrix4x4.TRS(new Vector3(x, y, 0f),
                Quaternion.Euler(0f, 0f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg), Vector3.one);
            Color color = street.Kind == "road" ? new Color(0.78f, 0.68f, 0.48f, 0.85f)
                : new Color(0.75f, 0.66f, 0.48f, 0.5f);
            Fill(new Rect(0f, -width / 2f, (float)street.Length * scale, width), color);
            GUI.matrix = original;
        }

        public static void FadeRight(Rect area, float alpha)
        {
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * before.a);
            // Tras recargar los scripts en el editor la textura estática puede haberse destruido.
            if (fadeRight == null) fadeRight = Ramp(true);
            GUI.DrawTexture(area, fadeRight);
            GUI.color = before;
        }

        /// <summary>Degradado oscuro desde abajo. Los lados que no llegan al borde de la pantalla se desvanecen: si no, se ve el corte.</summary>
        public static void FadeUp(Rect area, float alpha, bool softLeft, bool softRight)
        {
            if (softLeft && softRight)
            {
                float half = area.width / 2f;
                FadeUp(new Rect(area.x, area.y, half, area.height), alpha, true, false);
                FadeUp(new Rect(area.x + half, area.y, half, area.height), alpha, false, true);
                return;
            }
            if (!softLeft && !softRight) { FadeUp(area, alpha); return; }
            if (fadeCorner == null) fadeCorner = CornerRamp();
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * before.a);
            GUI.DrawTextureWithTexCoords(area, fadeCorner, softRight ? new Rect(0f, 0f, 1f, 1f) : new Rect(1f, 0f, -1f, 1f));
            GUI.color = before;
        }

        /// <summary>Como Ramp(false), y además la mitad derecha se desvanece hacia su borde.</summary>
        private static Texture2D CornerRamp()
        {
            Texture2D t = new Texture2D(64, 64);
            t.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float a = 1f - y / 63f;
                    float side = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.4f, 1f, x / 63f));
                    t.SetPixel(x, y, new Color(0.03f, 0.033f, 0.032f, a * a * 0.96f * side));
                }
            t.Apply();
            return t;
        }

        public static void FadeUp(Rect area, float alpha)
        {
            Color before = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha * before.a);
            // Tras recargar los scripts en el editor la textura estática puede haberse destruido.
            if (fadeUp == null) fadeUp = Ramp(false);
            GUI.DrawTexture(area, fadeUp);
            GUI.color = before;
        }

        /// <summary>Marco fino.</summary>
        public static void Frame(Rect r, Color color, float width)
        {
            Fill(new Rect(r.x, r.y, r.width, width), color);
            Fill(new Rect(r.x, r.yMax - width, r.width, width), color);
            Fill(new Rect(r.x, r.y, width, r.height), color);
            Fill(new Rect(r.xMax - width, r.y, width, r.height), color);
        }

        /// <summary>Escuadras en las cuatro esquinas, como el encuadre de un visor o una placa.</summary>
        public static void Corners(Rect r, Color color, float size = 10f, float width = 2f)
        {
            Fill(new Rect(r.x, r.y, size, width), color);
            Fill(new Rect(r.x, r.y, width, size), color);
            Fill(new Rect(r.xMax - size, r.y, size, width), color);
            Fill(new Rect(r.xMax - width, r.y, width, size), color);
            Fill(new Rect(r.x, r.yMax - width, size, width), color);
            Fill(new Rect(r.x, r.yMax - size, width, size), color);
            Fill(new Rect(r.xMax - size, r.yMax - width, size, width), color);
            Fill(new Rect(r.xMax - width, r.yMax - size, width, size), color);
        }

        public static void Panel(Rect r)
        {
            Glass(r, 12f, 0.8f);
        }

        /// <summary>Cabecera de bloque: rótulo en mayúsculas condensadas con una raya fina que llega al borde.</summary>
        public static void Section(Rect r, string label, Color? color = null)
        {
            Color c = color ?? PaperDim;
            Text(new Rect(r.x, r.y, r.width, 20f), label.ToUpperInvariant(), Label, c);
            Vector2 size = Label.CalcSize(new GUIContent(label.ToUpperInvariant()));
            float x = r.x + size.x + 10f;
            if (x < r.xMax) Fill(new Rect(x, r.y + 10f, r.xMax - x, 1f), Line);
        }

        /// <summary>Placa de tecla, para las ayudas de control. Devuelve el ancho ocupado.</summary>
        public static float Key(float x, float y, string key, float height = 22f)
        {
            string k = key.ToUpperInvariant();
            float w = Mathf.Max(height, KeyCap.CalcSize(new GUIContent(k)).x + 12f);
            Rect r = new Rect(x, y, w, height);
            Round(r, new Color(1f, 1f, 1f, 0.12f), 4f);
            Outline(r, new Color(1f, 1f, 1f, 0.32f), 4f);
            Text(r, k, KeyCap, Paper);
            return w;
        }

        /// <summary>Tecla y lo que hace, en línea: «[Espacio] Desplegar». Devuelve el ancho ocupado.</summary>
        public static float Hint(float x, float y, string key, string action)
        {
            float w = Key(x, y, key);
            Vector2 size = Small.CalcSize(new GUIContent(action));
            Text(new Rect(x + w + 8f, y + 1f, size.x + 4f, 22f), action, Mid(Small), PaperDim);
            return w + 8f + size.x + 22f;
        }

        /// <summary>Texto con una sombra leve, legible sobre el campo de batalla.</summary>
        public static void Text(Rect r, string content, GUIStyle style, Color color)
        {
            Color before = GUI.color;
            Color shadow = new Color(0f, 0f, 0f, 0.55f * color.a * before.a);
            GUI.color = shadow;
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), Plain(content), style);
            GUI.color = new Color(color.r, color.g, color.b, color.a * before.a);
            GUI.Label(r, content, style);
            GUI.color = before;
        }

        private static string Plain(string content)
        {
            // La sombra no lleva colores de texto enriquecido.
            if (content.IndexOf('<') < 0) return content;
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            bool tag = false;
            foreach (char c in content)
            {
                if (c == '<') tag = true;
                else if (c == '>') tag = false;
                else if (!tag) b.Append(c);
            }
            return b.ToString();
        }

        public static string Hex(Color c)
        {
            return "#" + ((int)(Mathf.Clamp01(c.r) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.g) * 255f)).ToString("X2") + ((int)(Mathf.Clamp01(c.b) * 255f)).ToString("X2");
        }

        /// <summary>
        /// Botón propio: oscuro y discreto; al pasar por encima se aclara y asoma una raya ámbar; elegido, en
        /// blanco hueso con letra oscura. Las opciones aún no hechas se ven atenuadas y dicen «pendiente».
        /// </summary>
        public static bool Button(Rect r, string label, bool selected = false, bool pending = false, GUIStyle style = null)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (over) hoveredNow = label + r.y;
            Color back = selected ? Paper : over ? new Color(1f, 1f, 1f, 0.14f) : new Color(0.07f, 0.075f, 0.08f, 0.7f);
            Round(r, back, 8f);
            if (!selected) Outline(r, over ? new Color(1f, 1f, 1f, 0.3f) : new Color(1f, 1f, 1f, 0.09f), 8f);
            GUIStyle s = style ?? Body;
            Color ink = pending ? Pending : selected ? new Color(0.06f, 0.06f, 0.058f) : over ? Color.white : Paper;
            if (!GUI.enabled) ink = new Color(ink.r, ink.g, ink.b, 0.4f);
            if (selected) Plain(new Rect(r.x + 16f, r.y, r.width - 20f, r.height), label, Mid(s), ink);
            else Text(new Rect(r.x + 16f, r.y, r.width - 20f, r.height), label, Mid(s), ink);
            if (pending) Text(new Rect(r.x, r.y, r.width - 12f, r.height), "PENDIENTE", RightMid(Tiny), Pending);
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed)
            {
                if (pending) PlayBack();
                else PlayClick();
            }
            return pressed && !pending;
        }

        /// <summary>Botón de acción principal (Desplegar, Jugar): ámbar macizo, letra negra y la tecla a la derecha.</summary>
        private static readonly Dictionary<string, GUIStyle> fitted = new Dictionary<string, GUIStyle>();

        /// <summary>
        /// El estilo, con la letra reducida lo justo para que el texto quepa en el ancho dado. La letra del sistema
        /// varía de un equipo a otro (y Bahnschrift no siempre se carga estrecha): así nada queda cortado.
        /// </summary>
        public static GUIStyle Fit(GUIStyle style, string text, float width)
        {
            float w = style.CalcSize(new GUIContent(text)).x;
            if (w <= width || w <= 0f) return style;
            int size = Mathf.Max(9, Mathf.FloorToInt(style.fontSize * width / w));
            // Clave por propiedades: Mid() rehace su estilo a menudo y una clave por referencia crecería sin fin.
            string key = (style.font != null ? style.font.name : "-") + "|" + style.fontStyle + "|" + style.alignment + "|" + style.wordWrap + "|" + size;
            GUIStyle s;
            if (!fitted.TryGetValue(key, out s))
            {
                s = new GUIStyle(style) { fontSize = size };
                fitted[key] = s;
            }
            return s;
        }

        public static bool Primary(Rect r, string label, string key = null)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (over) hoveredNow = label + r.y;
            Color fill = !GUI.enabled ? new Color(0.4f, 0.38f, 0.34f, 0.8f) : over ? new Color(1f, 0.72f, 0.3f) : Accent;
            if (over && GUI.enabled) Glow(new Rect(r.x - 30f, r.y - 30f, r.width + 60f, r.height + 60f), new Color(1f, 0.65f, 0.2f, 0.35f));
            Chamfer(r, fill, 14f);
            Color ink = new Color(0.05f, 0.045f, 0.04f);
            float kwidth = string.IsNullOrEmpty(key) ? 0f : Mathf.Max(26f, KeyCap.CalcSize(new GUIContent(key.ToUpperInvariant())).x + 14f) + 18f;
            string text = label.ToUpperInvariant();
            float room = r.width - 40f - kwidth;
            Plain(new Rect(r.x + 20f, r.y, room, r.height), text, Fit(Mid(Heading), text, room), ink);
            if (!string.IsNullOrEmpty(key))
            {
                string k = key.ToUpperInvariant();
                float w = Mathf.Max(26f, KeyCap.CalcSize(new GUIContent(k)).x + 14f);
                Rect kr = new Rect(r.xMax - w - 14f, r.y + r.height / 2f - 12f, w, 24f);
                Outline(kr, new Color(0f, 0f, 0f, 0.6f), 4f);
                Plain(kr, k, KeyCap, ink);
            }
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed) PlayClick();
            return pressed;
        }

        /// <summary>Pestaña de la barra superior: texto en mayúsculas y raya ámbar debajo si está elegida.</summary>
        public static bool Tab(Rect r, string label, bool selected)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (over) hoveredNow = label + r.x;
            Color ink = selected ? Color.white : over ? Paper : PaperDim;
            Rect pill = new Rect(r.x + 2f, r.y + r.height / 2f - 18f, r.width - 4f, 36f);
            if (selected) Pill(pill, new Color(1f, 1f, 1f, 0.13f));
            else if (over) Pill(pill, new Color(1f, 1f, 1f, 0.06f));
            Text(r, label.ToUpperInvariant(), Mid(CenterLabel()), ink);
            if (selected) Pill(new Rect(r.center.x - 9f, pill.yMax + 5f, 18f, 4f), Accent);
            bool pressed = GUI.Button(r, "", GUIStyle.none);
            if (pressed && !selected) PlayClick();
            return pressed;
        }

        private static GUIStyle centerLabel;

        private static GUIStyle CenterLabel()
        {
            if (centerLabel == null) centerLabel = new GUIStyle(Heading) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            return centerLabel;
        }

        /// <summary>Texto sin sombra, para letra oscura sobre fondo claro.</summary>
        private static void Plain(Rect r, string content, GUIStyle style, Color color)
        {
            Color before = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * before.a);
            GUI.Label(r, content, style);
            GUI.color = before;
        }

        /// <summary>Selector de «‹ valor ›»: devuelve -1, 0 o +1.</summary>
        public static int Stepper(Rect r, string label, string value, string help = null)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (over) hoveredNow = label + r.y;
            Round(r, over ? new Color(1f, 1f, 1f, 0.1f) : new Color(0.07f, 0.075f, 0.08f, 0.66f), 8f);
            Outline(r, over ? new Color(1f, 1f, 1f, 0.22f) : new Color(1f, 1f, 1f, 0.07f), 8f);
            Color ink = GUI.enabled ? PaperDim : new Color(PaperDim.r, PaperDim.g, PaperDim.b, 0.3f);
            Text(new Rect(r.x + 14f, r.y, r.width * 0.45f, r.height), label, Mid(Small), ink);
            float vx = r.x + r.width * 0.45f;
            float vw = r.width * 0.55f;
            Text(new Rect(vx + 30f, r.y, vw - 60f, r.height), value, Mid(Center), GUI.enabled ? Paper : ink);
            int change = 0;
            if (Arrow(new Rect(vx, r.y + 4f, 28f, r.height - 8f), "‹")) change = -1;
            if (Arrow(new Rect(r.xMax - 32f, r.y + 4f, 28f, r.height - 8f), "›")) change = 1;
            if (change == 0 && over && Event.current.type == EventType.ScrollWheel)
            {
                change = Event.current.delta.y > 0 ? 1 : -1;
                Event.current.Use();
            }
            if (change != 0) PlayClick();
            return change;
        }

        private static bool Arrow(Rect r, string glyph)
        {
            bool over = r.Contains(Event.current.mousePosition) && GUI.enabled;
            if (over) Round(r, new Color(1f, 1f, 1f, 0.14f), 6f);
            Text(r, glyph, Mid(CenterLabel()), over ? Accent : Paper);
            return GUI.Button(r, "", GUIStyle.none);
        }

        public static float Slider(Rect r, string label, float value, float min, float max, string shown)
        {
            Round(r, new Color(0.07f, 0.075f, 0.08f, 0.66f), 8f);
            Outline(r, new Color(1f, 1f, 1f, 0.07f), 8f);
            Text(new Rect(r.x + 14f, r.y, r.width * 0.45f, r.height), label, Mid(Small), PaperDim);
            Rect bar = new Rect(r.x + r.width * 0.45f, r.y + r.height / 2f - 2f, r.width * 0.42f, 4f);
            Pill(bar, new Color(1f, 1f, 1f, 0.14f));
            float t = Mathf.InverseLerp(min, max, value);
            if (t > 0.01f) Pill(new Rect(bar.x, bar.y, Mathf.Max(4f, bar.width * t), bar.height), Accent);
            Round(new Rect(bar.x + bar.width * t - 8f, bar.y - 6f, 16f, 16f), Paper, 8f);
            Text(new Rect(bar.xMax + 8f, r.y, r.xMax - bar.xMax - 14f, r.height), shown, RightMid(Small), Paper);
            Rect hit = new Rect(bar.x - 6f, r.y, bar.width + 12f, r.height);
            Event e = Event.current;
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && hit.Contains(e.mousePosition))
            {
                value = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - bar.x) / bar.width));
                e.Use();
            }
            return value;
        }

        public static bool Toggle(Rect r, string label, bool value)
        {
            return Stepper(r, label, value ? "Sí" : "No") != 0 ? !value : value;
        }

        private static GUIStyle midCache;
        private static GUIStyle midSource;
        private static GUIStyle rightCache;
        private static GUIStyle rightSource;

        /// <summary>El mismo estilo, centrado en vertical.</summary>
        public static GUIStyle Mid(GUIStyle s)
        {
            if (midSource != s)
            {
                midCache = new GUIStyle(s) { alignment = s.alignment == TextAnchor.MiddleCenter ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, wordWrap = false };
                midSource = s;
            }
            return midCache;
        }

        public static GUIStyle RightMid(GUIStyle s)
        {
            if (rightSource != s)
            {
                rightCache = new GUIStyle(s) { alignment = TextAnchor.MiddleRight, wordWrap = false };
                rightSource = s;
            }
            return rightCache;
        }

        /// <summary>Barra fina, para salud, aliento o progreso.</summary>
        public static void Bar(Rect r, float value, Color color)
        {
            Pill(r, new Color(1f, 1f, 1f, 0.13f));
            float w = r.width * Mathf.Clamp01(value);
            if (w >= 1f) Pill(new Rect(r.x, r.y, Mathf.Max(w, r.height), r.height), color);
        }

        /// <summary>Barra en tramos (cargadores, refuerzos): n celdas, las llenas en color.</summary>
        public static void Pips(Rect r, int filled, int total, Color color)
        {
            if (total <= 0) return;
            float gap = 3f;
            float w = (r.width - gap * (total - 1)) / total;
            for (int i = 0; i < total; i++)
                Pill(new Rect(r.x + i * (w + gap), r.y, w, r.height), i < filled ? color : new Color(1f, 1f, 1f, 0.14f));
        }
    }

    /// <summary>Sonidos generados por código. Ningún archivo externo.</summary>
    public static class Synth
    {
        public const int Rate = 44100;

        public static AudioClip Tone(string label, float seconds, float from, float to, float volume)
        {
            float[] data = new float[(int)(seconds * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += Mathf.Lerp(from, to, t) / Rate * Mathf.PI * 2f;
                float envelope = Mathf.Min(1f, t * 20f) * (1f - t);
                data[i] = Mathf.Sin(phase) * envelope * volume;
            }
            return Clip(label, data);
        }

        /// <summary>Golpe seco de máquina de escribir para pulsar botones.</summary>
        public static AudioClip Click(string label)
        {
            float[] data = new float[(int)(0.06f * Rate)];
            System.Random random = new System.Random(19);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                data[i] = (noise * 0.5f + Mathf.Sin(t * 2f * Mathf.PI * 180f)) * Mathf.Exp(-t * 90f) * 0.45f;
            }
            return Clip(label, data);
        }

        /// <summary>Ruido filtrado que se apaga, con un golpe grave al principio.</summary>
        public static AudioClip Noise(string label, float seconds, float decay, float brightness, float thump, int seed)
        {
            float[] data = new float[(int)(seconds * Rate)];
            System.Random random = new System.Random(seed);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)random.NextDouble() * 2f - 1f - low) * brightness;
                float body = Mathf.Sin(t * thump * Mathf.PI * 2f) * Mathf.Exp(-t * decay * 1.6f) * 0.5f;
                data[i] = Mathf.Clamp((low * 1.4f + body) * Mathf.Exp(-t * decay), -1f, 1f);
            }
            return Clip(label, data);
        }

        /// <summary>Fuego en bucle: soplido de ruido grave y, si se pide, chasquidos de brasa. El final se funde con el principio.</summary>
        public static AudioClip Fire(string label, float seconds, float brightness, float crackle)
        {
            int n = (int)(seconds * Rate), seam = Rate / 4;
            float[] raw = new float[n + seam];
            System.Random random = new System.Random(77);
            float low = 0f, spark = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                low += (noise - low) * brightness;
                if (random.NextDouble() < crackle * 14.0 / Rate) spark = 0.3f + 0.7f * (float)random.NextDouble();
                spark *= 0.994f;
                raw[i] = Mathf.Clamp(low * 1.7f * (0.8f + 0.2f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 7.3f)) + noise * spark * 0.5f, -1f, 1f);
            }
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float mix = i < seam ? i / (float)seam : 1f;
                data[i] = raw[i] * mix + (i < seam ? raw[n + i] * (1f - mix) : 0f);
            }
            return Clip(label, data);
        }

        /// <summary>Bucle de n muestras sin salto: el sobrante del final se funde sobre el principio.</summary>
        private static float[] Seamless(float[] raw, int n, int seam)
        {
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float mix = i < seam ? i / (float)seam : 1f;
                data[i] = raw[i] * mix + (i < seam ? raw[n + i] * (1f - mix) : 0f);
            }
            return data;
        }

        /// <summary>Agua que corre: siseo suave con borboteos graves, en bucle.</summary>
        public static AudioClip Water(string label, float seconds)
        {
            int n = (int)(seconds * Rate), seam = Rate / 2;
            float[] raw = new float[n + seam];
            System.Random random = new System.Random(91);
            float low = 0f, body = 0f, phase = 0f, pitch = 500f, bubble = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.16f;
                body += (low - body) * 0.3f;
                if (random.NextDouble() < 26.0 / Rate) { bubble = 0.1f + 0.2f * (float)random.NextDouble(); pitch = 380f + 700f * (float)random.NextDouble(); }
                bubble *= 0.9988f;
                pitch *= 1.00002f;
                phase += pitch / Rate * Mathf.PI * 2f;
                raw[i] = body * 0.5f + Mathf.Sin(phase) * bubble * 0.35f;
            }
            return Clip(label, Seamless(raw, n, seam));
        }

        /// <summary>Bala que pasa: siseo corto que cae de tono, con el chasquido delante.</summary>
        public static AudioClip Whizz(string label)
        {
            int n = (int)(0.26f * Rate);
            float[] data = new float[n];
            System.Random random = new System.Random(137);
            float phase = 0f, low = 0f, band = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, noise = (float)random.NextDouble() * 2f - 1f;
                float pitch = Mathf.Lerp(3100f, 1150f, Mathf.SmoothStep(0f, 1f, t)), f = 2f * Mathf.Sin(Mathf.PI * pitch / Rate);
                // Filtro de banda que baja con el tono: el aire que arrastra la bala.
                low += f * band;
                band += f * (noise - low - 0.22f * band);
                phase += pitch / Rate * Mathf.PI * 2f;
                float shape = Mathf.Clamp01(t * 14f) * Mathf.Pow(1f - t, 1.7f), crack = noise * Mathf.Exp(-t * 90f) * 0.7f;
                data[i] = Mathf.Clamp((band * 0.34f + Mathf.Sin(phase) * 0.05f) * shape + crack, -1f, 1f);
            }
            return Clip(label, data);
        }

        /// <summary>Lluvia sobre campo y tejados: siseo continuo con gotas sueltas, en bucle sin cortes.</summary>
        public static AudioClip Rain(string label, float seconds)
        {
            int n = (int)(seconds * Rate), seam = Rate / 2;
            float[] raw = new float[n + seam];
            System.Random random = new System.Random(1937);
            float low = 0f, high = 0f, drop = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                low += (noise - low) * 0.32f;
                high += (low - high) * 0.03f;
                if (random.NextDouble() < 90.0 / Rate) drop = 0.12f + 0.25f * (float)random.NextDouble();
                drop *= 0.991f;
                raw[i] = (low - high) * 0.30f + noise * drop * 0.35f;
            }
            return Clip(label, Seamless(raw, n, seam));
        }

        /// <summary>Viento: ruido muy grave que sube y baja, en bucle sin cortes.</summary>
        public static AudioClip Wind(string label, float seconds)
        {
            // Se genera un trozo de más y se funde sobre el principio: la última muestra enlaza con la primera. La
            // versión anterior acababa en la muestra 11 025 y saltaba a la 0: un chasquido en cada vuelta del bucle.
            int n = (int)(seconds * Rate), seam = Rate / 2;
            float[] raw = new float[n + seam];
            System.Random random = new System.Random(5);
            float low = 0f;
            float lower = 0f;
            for (int i = -Rate / 10; i < 0; i++)
            {
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.02f;
                lower += (low - lower) * 0.05f;
            }
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)n;
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.02f;
                lower += (low - lower) * 0.05f;
                float gust = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2f * 3f) * Mathf.Sin(t * Mathf.PI * 2f * 2f);
                raw[i] = lower * 3.2f * gust;
            }
            return Clip(label, Seamless(raw, n, seam));
        }

        /// <summary>
        /// Motor de cuatro tiempos de los años 30: un segundo en bucle sin cortes (todas las frecuencias son
        /// ciclos enteros por segundo). Zumbido grave con armónicos y un latido de combustión a 22 Hz; el tono
        /// se sube con AudioSource.pitch según la velocidad.
        /// </summary>
        public static AudioClip Engine(string label)
        {
            float[] data = new float[Rate];
            float twoPi = Mathf.PI * 2f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                float tone = Mathf.Sin(twoPi * 44f * t) * 0.5f + Mathf.Sin(twoPi * 88f * t) * 0.28f
                    + Mathf.Sin(twoPi * 132f * t + 0.8f) * 0.16f + Mathf.Sin(twoPi * 220f * t + 1.9f) * 0.07f;
                float beat = 0.7f + 0.3f * Mathf.Sin(twoPi * 22f * t);
                data[i] = tone * beat * 0.55f;
            }
            return Clip(label, data);
        }

        public static AudioClip Clip(string label, float[] data)
        {
            AudioClip clip = AudioClip.Create(label, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
