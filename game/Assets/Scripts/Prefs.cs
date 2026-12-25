using System.Collections.Generic;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Acciones del jugador que se pueden reasignar.</summary>
    public enum Act
    {
        Forward, Back, Left, Right, Run, Crouch, Prone, Reload, NextSoldier, Deploy, View, Spectate,
        OrderSector, OrderFollow, OrderPlan, Interface, Up, Down, Bandage, Grenade, Use, TacticalMap, SwitchWeapon, Binoculars,
        // Esquema de Battlefield 6 (revisión 4). Se añaden al final: las teclas guardadas van por nombre.
        CrouchHold, Jump, Primary, Sidearm, Gadget1, Gadget2, FireMode, Mark, Scoreboard, VehicleCamera,
        // F03-040: al final, como el resto de añadidos.
        OrderHold,
        // Tercera ranura de equipo (caja de curas del Sanitario), al final como el resto.
        Gadget3,
        // Montar y desmontar la ametralladora con trípode y el mortero.
        Mount,
        // Mapas v2: arrastrar a un caído y mandar construir el punto de reunión.
        Drag, Rally
    }

    /// <summary>
    /// Preferencias del jugador. Se guardan con PlayerPrefs y se aplican al arrancar.
    /// </summary>
    public static class Prefs
    {
        public static readonly string[] WindowNames = { "Pantalla completa (sin bordes)", "Pantalla completa exclusiva", "Ventana" };
        public static readonly string[] QualityNames = { "Baja", "Media", "Alta", "Ultra" };
        public static readonly string[] ShadowNames = { "Desactivadas", "Duras", "Suaves" };
        public static readonly int[] FpsOptions = { 0, 30, 60, 90, 120, 144, 165, 240 };
        public static readonly string[] HudNames = { "Completa", "Reducida", "Inmersiva" };
        public static readonly string[] CrosshairNames = { "Dinámica", "Punto", "Ninguna" };
        public static readonly string[] Languages = { "Castellano" };

        public static int Width;
        public static int Height;
        public static int Window;
        public static int Quality = 2;
        public static int Shadows = 2;
        /// <summary>Solo para medir cuánto cuesta la penumbra propia.</summary>
        public static bool SinPenumbra;
        public static float DrawDistance = 650f;
        /// <summary>Del 0 al 3, como la calidad, que los fija a la vez; después se puede cambiar cada uno.</summary>
        public static int Vegetation = 2;
        public static int Detail = 2;
        public static int Particles = 2;
        /// <summary>0, automática; después, los pasos de Reescalado: 100, 90, 80, 70 y 60 %.</summary>
        public static int Escala;
        public static readonly string[] EscalaNames = { "Automática", "100 %", "90 %", "80 %", "70 %", "60 %" };
        public static int Fps;
        public static bool VSync = true;
        /// <summary>Soldados con los modelos y animaciones de Blender; si no, los muñecos de cubos de siempre.</summary>
        public static bool NewSoldiers = true;
        public static float Fov = 75f;
        public static float Sensitivity = 1f;
        // Revisión 4: 1,0 por defecto. El giro ya se reduce en proporción al aumento (campo de visión), como el
        // «apuntado uniforme» de Battlefield; con 0,75 encima, el visor quedaba demasiado lento.
        public static float AimSensitivity = 1f;
        public static bool InvertY;
        public static float Master = 0.85f;
        public static float Music = 0.5f;
        public static float Effects = 1f;
        public static float Interface = 0.6f;
        /// <summary>Volumen aparte de armas y explosiones, vehículos y pasos y herramientas; todos bajo «Efectos».</summary>
        public static float Weapons = 1f;
        public static float Vehicles = 0.8f;
        public static float Actions = 1f;
        /// <summary>Accesibilidad: cuánto se mueve la vista al andar y cuánto tiembla con las explosiones.</summary>
        public static float HeadBob = 1f;
        public static float CameraShake = 1f;
        /// <summary>Apuntar con una pulsación y dejar de apuntar con otra, en vez de mantener el botón.</summary>
        public static bool AimToggle;
        public static float HudScale = 1f;
        public static int Hud;
        public static int Crosshair;
        public static bool Hints = true;
        public static int Language;

        public static readonly string[] ActionNames =
        {
            "Avanzar", "Retroceder", "Izquierda", "Derecha", "Correr", "Agacharse", "Cuerpo a tierra", "Recargar",
            "Siguiente soldado", "Despliegue", "Primera o tercera persona", "Observar la batalla",
            "Orden: al sector que miras", "Orden: conmigo", "Orden: plan general", "Cambiar la interfaz",
            "Cámara libre: subir", "Cámara libre: bajar", "Usar herramienta (alternativa)", "Lanzar granada", "Usar · subir o bajar del camión", "Mapa táctico", "Alternar arma", "Prismáticos (alternativa)",
            "Agacharse (mantener)", "Saltar o franquear", "Arma principal", "Pistola", "Equipo de clase 1", "Equipo de clase 2", "Modo de disparo", "Marcar · mantener: órdenes", "Marcador (mantener)", "Cámara del vehículo",
            "Orden: cubríos aquí", "Equipo de clase 3", "Montar o desmontar el arma", "Arrastrar a un caído (mantener)", "Construir punto de reunión"
        };

        /// <summary>
        /// Esquema predeterminado: el de Battlefield 6 en PC para las acciones que comparten ambos juegos.
        /// C alterna agacharse a pie y cambia la cámara en el camión; E y Q solo mueven la cámara libre al
        /// observar. Ninguna otra tecla se repite en un mismo contexto.
        /// </summary>
        private static readonly KeyCode[] Defaults =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.C, KeyCode.Z, KeyCode.R,
            KeyCode.N, KeyCode.None, KeyCode.V, KeyCode.F, KeyCode.T, KeyCode.Y, KeyCode.H, KeyCode.I,
            KeyCode.E, KeyCode.Q, KeyCode.None, KeyCode.G, KeyCode.E, KeyCode.M, KeyCode.None, KeyCode.None,
            KeyCode.LeftControl, KeyCode.Space, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.B, KeyCode.Q, KeyCode.Tab, KeyCode.C,
            KeyCode.U, KeyCode.Alpha5, KeyCode.X, KeyCode.LeftAlt, KeyCode.J
        };

        /// <summary>Esquema anterior (hasta la revisión 3). Una tecla guardada igual que esta no la eligió el jugador.</summary>
        private static readonly KeyCode[] OldDefaults =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.C, KeyCode.Z, KeyCode.R,
            KeyCode.Tab, KeyCode.M, KeyCode.V, KeyCode.F, KeyCode.T, KeyCode.Y, KeyCode.H, KeyCode.F2,
            KeyCode.E, KeyCode.Q, KeyCode.N, KeyCode.G, KeyCode.E, KeyCode.J, KeyCode.X, KeyCode.B
        };

        public const int Scheme = 2;
        public const string SchemeName = "Battlefield 6";

        public static readonly KeyCode[] Keys = (KeyCode[])Defaults.Clone();

        public static void Load()
        {
            Width = PlayerPrefs.GetInt("ancho", 0);
            Height = PlayerPrefs.GetInt("alto", 0);
            Window = PlayerPrefs.GetInt("ventana", 0);
            Quality = PlayerPrefs.GetInt("calidad", 2);
            Shadows = PlayerPrefs.GetInt("sombras", 2);
            DrawDistance = PlayerPrefs.GetFloat("distancia", 650f);
            // Quien no los tenga guardados sigue viendo lo mismo que le daba su nivel de calidad.
            Vegetation = PlayerPrefs.GetInt("vegetacion", Quality);
            Detail = PlayerPrefs.GetInt("detalle", 2);
            Particles = PlayerPrefs.GetInt("particulas", 2);
            Escala = PlayerPrefs.GetInt("escala_imagen", 0);
            Fps = PlayerPrefs.GetInt("fps", 0);
            VSync = PlayerPrefs.GetInt("vsync", 1) == 1;
            NewSoldiers = PlayerPrefs.GetInt("soldados_nuevos", 1) == 1;
            Fov = PlayerPrefs.GetFloat("campo_vision", 75f);
            Sensitivity = PlayerPrefs.GetFloat("sensibilidad", 1f);
            AimSensitivity = PlayerPrefs.GetFloat("sensibilidad_apuntando", 1f);
            InvertY = PlayerPrefs.GetInt("invertir_y", 0) == 1;
            Master = PlayerPrefs.GetFloat("volumen", 0.85f);
            Music = PlayerPrefs.GetFloat("volumen_musica", 0.5f);
            Effects = PlayerPrefs.GetFloat("volumen_efectos", 1f);
            Interface = PlayerPrefs.GetFloat("volumen_interfaz", 0.6f);
            Weapons = PlayerPrefs.GetFloat("volumen_armas", 1f);
            Vehicles = PlayerPrefs.GetFloat("volumen_vehiculos", 0.8f);
            Actions = PlayerPrefs.GetFloat("volumen_acciones", 1f);
            HeadBob = PlayerPrefs.GetFloat("balanceo", 1f);
            CameraShake = PlayerPrefs.GetFloat("sacudida", 1f);
            AimToggle = PlayerPrefs.GetInt("apuntar_alternar", 0) == 1;
            HudScale = PlayerPrefs.GetFloat("escala_interfaz", 1f);
            Hud = PlayerPrefs.GetInt("interfaz", 0);
            Crosshair = PlayerPrefs.GetInt("mira", 0);
            Hints = PlayerPrefs.GetInt("consejos", 1) == 1;
            Language = 0;
            // Instalaciones anteriores: las teclas que seguían en el esquema viejo pasan al nuevo; las que
            // el jugador cambió a mano se conservan.
            bool migrate = PlayerPrefs.GetInt("esquema_teclas", 1) < Scheme;
            for (int i = 0; i < Keys.Length; i++)
            {
                int stored = PlayerPrefs.GetInt("tecla_" + (Act)i, (int)Defaults[i]);
                if (migrate && i < OldDefaults.Length && stored == (int)OldDefaults[i]) stored = (int)Defaults[i];
                // Sin teclas de función: muchos teclados compactos no las tienen. Una guardada vuelve a la de serie.
                if (stored >= (int)KeyCode.F1 && stored <= (int)KeyCode.F15) stored = (int)Defaults[i];
                Keys[i] = (KeyCode)stored;
            }
            if (migrate) PlayerPrefs.SetInt("esquema_teclas", Scheme);
            Clamp();
        }

        private static void Clamp()
        {
            Window = Mathf.Clamp(Window, 0, WindowNames.Length - 1);
            Quality = Mathf.Clamp(Quality, 0, QualityNames.Length - 1);
            Shadows = Mathf.Clamp(Shadows, 0, ShadowNames.Length - 1);
            Vegetation = Mathf.Clamp(Vegetation, 0, QualityNames.Length - 1);
            Detail = Mathf.Clamp(Detail, 0, QualityNames.Length - 1);
            Particles = Mathf.Clamp(Particles, 0, QualityNames.Length - 1);
            Escala = Mathf.Clamp(Escala, 0, EscalaNames.Length - 1);
            DrawDistance = Mathf.Clamp(DrawDistance, 250f, 1500f);
            Fov = Mathf.Clamp(Fov, 60f, 100f);
            Sensitivity = Mathf.Clamp(Sensitivity, 0.1f, 4f);
            AimSensitivity = Mathf.Clamp(AimSensitivity, 0.2f, 1.5f);
            HeadBob = Mathf.Clamp01(HeadBob);
            CameraShake = Mathf.Clamp01(CameraShake);
            HudScale = Mathf.Clamp(HudScale, 0.8f, 1.25f);
            Hud = Mathf.Clamp(Hud, 0, HudNames.Length - 1);
            Crosshair = Mathf.Clamp(Crosshair, 0, CrosshairNames.Length - 1);
        }

        /// <summary>Nivel gráfico completo: 0 baja, 1 media, 2 alta, 3 muy alta.</summary>
        public static void Preset(int level)
        {
            Quality = Mathf.Clamp(level, 0, QualityNames.Length - 1);
            Vegetation = Detail = Particles = Quality;
            Shadows = Quality <= 1 ? 1 : 2;
            DrawDistance = Quality == 0 ? 400f : Quality == 1 ? 520f : Quality == 2 ? 650f : 900f;
        }

        /// <summary>Hasta dónde se dibujan canes, barrotes y tejas sueltas de los pueblos.</summary>
        public static float DetailDistance { get { return Detail <= 0 ? 55f : Detail == 1 ? 75f : Detail == 2 ? 95f : 130f; } }

        /// <summary>Parte de las partículas de polvo y fuego que se sueltan.</summary>
        public static float ParticleShare { get { return Particles <= 0 ? 0.45f : Particles == 1 ? 0.7f : 1f; } }

        public static void Save()
        {
            Clamp();
            PlayerPrefs.SetInt("ancho", Width);
            PlayerPrefs.SetInt("alto", Height);
            PlayerPrefs.SetInt("ventana", Window);
            PlayerPrefs.SetInt("calidad", Quality);
            PlayerPrefs.SetInt("sombras", Shadows);
            PlayerPrefs.SetFloat("distancia", DrawDistance);
            PlayerPrefs.SetInt("vegetacion", Vegetation);
            PlayerPrefs.SetInt("detalle", Detail);
            PlayerPrefs.SetInt("particulas", Particles);
            PlayerPrefs.SetInt("escala_imagen", Escala);
            PlayerPrefs.SetInt("fps", Fps);
            PlayerPrefs.SetInt("vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("soldados_nuevos", NewSoldiers ? 1 : 0);
            PlayerPrefs.SetFloat("campo_vision", Fov);
            PlayerPrefs.SetFloat("sensibilidad", Sensitivity);
            PlayerPrefs.SetFloat("sensibilidad_apuntando", AimSensitivity);
            PlayerPrefs.SetInt("invertir_y", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat("volumen", Master);
            PlayerPrefs.SetFloat("volumen_musica", Music);
            PlayerPrefs.SetFloat("volumen_efectos", Effects);
            PlayerPrefs.SetFloat("volumen_interfaz", Interface);
            PlayerPrefs.SetFloat("volumen_armas", Weapons);
            PlayerPrefs.SetFloat("volumen_vehiculos", Vehicles);
            PlayerPrefs.SetFloat("volumen_acciones", Actions);
            PlayerPrefs.SetFloat("balanceo", HeadBob);
            PlayerPrefs.SetFloat("sacudida", CameraShake);
            PlayerPrefs.SetInt("apuntar_alternar", AimToggle ? 1 : 0);
            PlayerPrefs.SetFloat("escala_interfaz", HudScale);
            PlayerPrefs.SetInt("interfaz", Hud);
            PlayerPrefs.SetInt("mira", Crosshair);
            PlayerPrefs.SetInt("consejos", Hints ? 1 : 0);
            for (int i = 0; i < Keys.Length; i++) PlayerPrefs.SetInt("tecla_" + (Act)i, (int)Keys[i]);
            PlayerPrefs.Save();
        }

        public static void ResetKeys()
        {
            for (int i = 0; i < Keys.Length; i++) Keys[i] = Defaults[i];
        }

        /// <summary>Resoluciones distintas que admite el monitor, de menor a mayor.</summary>
        public static List<Vector2Int> Resolutions()
        {
            List<Vector2Int> list = new List<Vector2Int>();
            foreach (Resolution r in Screen.resolutions)
            {
                Vector2Int size = new Vector2Int(r.width, r.height);
                if (!list.Contains(size)) list.Add(size);
            }
            if (list.Count == 0) list.Add(new Vector2Int(Screen.width, Screen.height));
            return list;
        }

        /// <summary>Aplica pantalla, calidad, fotogramas y volumen. La cámara y las luces leen el resto.</summary>
        public static void Apply(bool applyDisplay = true)
        {
            Clamp();
            if (applyDisplay && !Application.isEditor)
            {
                FullScreenMode mode = Window == 0 ? FullScreenMode.FullScreenWindow : Window == 1 ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed;
                int w = Width > 0 ? Width : Screen.currentResolution.width;
                int h = Height > 0 ? Height : Screen.currentResolution.height;
                if (Screen.width != w || Screen.height != h || Screen.fullScreenMode != mode) Screen.SetResolution(w, h, mode);
            }
            ApplyRate();
            QualitySettings.antiAliasing = Quality == 0 ? 0 : Quality == 1 ? 2 : Quality == 2 ? 4 : 8;
            if (Quality >= 2) QualitySettings.skinWeights = SkinWeights.FourBones;
            QualitySettings.anisotropicFiltering = Quality == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            QualitySettings.shadows = Shadows == 0 ? ShadowQuality.Disable : Shadows == 1 ? ShadowQuality.HardOnly : ShadowQuality.All;
            QualitySettings.shadowResolution = Quality <= 0 ? ShadowResolution.Low : Quality == 1 ? ShadowResolution.Medium : Quality == 2 ? ShadowResolution.High : ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = Quality <= 0 ? 45f : Quality == 1 ? 80f : Quality == 2 ? 130f : 200f;
            // En Alta y Ultra, sombra con penumbra: nítida al pie de las cosas y blanda lejos. Por debajo, el filtro normal de Unity.
            Shader sombra = Quality >= 2 && Shadows >= 2 && !SinPenumbra ? Resources.Load<Shader>("Grafica/SombraSol") : null;
            bool propia = sombra != null && sombra.isSupported;
            if (propia) UnityEngine.Rendering.GraphicsSettings.SetCustomShader(UnityEngine.Rendering.BuiltinShaderType.ScreenSpaceShadows, sombra);
            UnityEngine.Rendering.GraphicsSettings.SetShaderMode(UnityEngine.Rendering.BuiltinShaderType.ScreenSpaceShadows, propia ? UnityEngine.Rendering.BuiltinShaderMode.UseCustom : UnityEngine.Rendering.BuiltinShaderMode.UseBuiltin);
            QualitySettings.shadowCascades = Quality <= 1 ? 2 : 4;
            // Más sombra donde se mira: los primeros metros se llevan un mapa entero.
            QualitySettings.shadowCascade4Split = new Vector3(0.055f, 0.16f, 0.42f);
            QualitySettings.lodBias = Quality <= 0 ? 0.7f : Quality == 1 ? 1f : 1.5f;
            AudioListener.volume = Master;
        }

        /// <summary>Hasta dónde proyectan sombra los soldados.</summary>
        /// <summary>Metros (con la mira descontada) hasta los que un soldado lleva la malla fina.</summary>
        public static float DetalleSoldados { get { return Quality <= 0 ? 14f : Quality == 1 ? 22f : Quality == 2 ? 35f : 60f; } }
        public static float SombraSoldados { get { return Quality <= 0 ? 25f : Quality == 1 ? 40f : Quality == 2 ? 60f : 90f; } }

        private static bool relaxed;

        /// <summary>En el menú basta con 60 imágenes por segundo: sin tope, la gráfica trabajaba a fondo para nada.</summary>
        public static void Relax(bool menu)
        {
            relaxed = menu;
            ApplyRate();
        }

        private static void ApplyRate()
        {
            QualitySettings.vSyncCount = VSync && !relaxed ? 1 : 0;
            if (relaxed) Application.targetFrameRate = Fps > 0 && !VSync ? Mathf.Min(Fps, 60) : 60;
            else Application.targetFrameRate = VSync || Fps <= 0 ? -1 : Fps;
        }

        public static string KeyName(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftShift: return "Mayús izq.";
                case KeyCode.RightShift: return "Mayús der.";
                case KeyCode.LeftControl: return "Ctrl izq.";
                case KeyCode.RightControl: return "Ctrl der.";
                case KeyCode.LeftAlt: return "Alt izq.";
                case KeyCode.Space: return "Espacio";
                case KeyCode.Tab: return "Tabulador";
                case KeyCode.Return: return "Intro";
                case KeyCode.Backspace: return "Retroceso";
                case KeyCode.Mouse2: return "Botón central";
                case KeyCode.Mouse3: return "Botón lateral 1";
                case KeyCode.Mouse4: return "Botón lateral 2";
                case KeyCode.None: return "—";
                default:
                    string name = key.ToString();
                    if (name.StartsWith("Alpha")) return name.Substring(5);
                    if (name.StartsWith("Keypad")) return "Núm. " + name.Substring(6);
                    return name;
            }
        }
    }

    /// <summary>Lectura de las teclas asignadas.</summary>
    public static class Keys
    {
        public static bool Down(Act a)
        {
            return Input.GetKeyDown(Prefs.Keys[(int)a]);
        }

        public static bool Held(Act a)
        {
            return Input.GetKey(Prefs.Keys[(int)a]);
        }

        public static float Strafe()
        {
            return (Held(Act.Right) ? 1f : 0f) - (Held(Act.Left) ? 1f : 0f);
        }

        public static float Walk()
        {
            return (Held(Act.Forward) ? 1f : 0f) - (Held(Act.Back) ? 1f : 0f);
        }

        public static string Name(Act a)
        {
            return Prefs.KeyName(Prefs.Keys[(int)a]);
        }
    }
}
