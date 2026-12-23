using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Calcula el mundo a un tamaño algo menor que la pantalla y lo amplía siguiendo los bordes; la interfaz va siempre a tamaño
    /// real. En automático solo baja si la gráfica no llega a 60 imágenes por segundo, y vuelve a subir en cuanto le sobra.
    /// </summary>
    public sealed class Reescalado : MonoBehaviour
    {
        public static readonly float[] Pasos = { 1f, 0.9f, 0.8f, 0.7f, 0.6f };

        private Camera cam, salida;
        private RenderTexture imagen;
        private Material material;
        private readonly FrameTiming[] tiempo = new FrameTiming[1];
        private readonly float[] medidas = new float[24];
        private int paso, tomadas, espera = 60, holgados, sube = 3;

        /// <summary>Parte de la resolución que se usa ahora.</summary>
        public static float Actual { get; private set; }

        /// <summary>Las cámaras miden en su propia imagen; la interfaz, en la pantalla.</summary>
        public static Vector3 EnPantalla(Camera c, Vector3 mundo)
        {
            Vector3 p = c.WorldToScreenPoint(mundo);
            if (c.targetTexture == null) return p;
            return new Vector3(p.x * Screen.width / c.pixelWidth, p.y * Screen.height / c.pixelHeight, p.z);
        }

        public static void Poner(Camera camera)
        {
            Actual = 1f;
            if (camera == null || camera.GetComponent<Reescalado>() != null) return;
            camera.gameObject.AddComponent<Reescalado>().cam = camera;
        }

        private void Update()
        {
            if (cam == null) return;
            if (Prefs.Escala > 0) paso = Mathf.Min(Prefs.Escala - 1, Pasos.Length - 1);
            else Regula();
            Actual = Pasos[paso];
            int w = Mathf.RoundToInt(Screen.width * Actual), h = Mathf.RoundToInt(Screen.height * Actual);
            if (paso == 0 || w < 64 || h < 64)
            {
                Suelta();
                return;
            }
            int aa = Mathf.Max(1, QualitySettings.antiAliasing);
            if (imagen != null && imagen.width == w && imagen.height == h && imagen.antiAliasing == aa) return;
            Suelta();
            if (material == null)
            {
                Shader shader = Resources.Load<Shader>("Grafica/Reescala");
                if (shader == null || !shader.isSupported) return;
                material = new Material(shader);
            }
            imagen = new RenderTexture(w, h, 24) { antiAliasing = aa, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            cam.targetTexture = imagen;
            if (salida == null)
            {
                GameObject g = new GameObject("Pantalla");
                salida = g.AddComponent<Camera>();
                salida.cullingMask = 0;
                salida.clearFlags = CameraClearFlags.SolidColor;
                salida.backgroundColor = Color.black;
                salida.allowHDR = false;
                salida.allowMSAA = false;
                g.AddComponent<Salida>();
            }
            salida.depth = cam.depth + 1f;
            Salida s = salida.GetComponent<Salida>();
            s.Imagen = imagen;
            s.Material = material;
            salida.enabled = true;
        }

        private void Suelta()
        {
            if (imagen == null) return;
            if (cam != null) cam.targetTexture = null;
            if (salida != null) salida.enabled = false;
            imagen.Release();
            Destroy(imagen);
            imagen = null;
        }

        private void OnDestroy()
        {
            Suelta();
            if (salida != null) Destroy(salida.gameObject);
        }

        /// <summary>Cada 24 fotogramas mira lo que tarda la gráfica. Baja enseguida y sube con calma, para no ir y venir.</summary>
        private void Regula()
        {
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, tiempo) == 0 || tiempo[0].gpuFrameTime <= 0.0) return;
            if (espera > 0) { espera--; return; }
            medidas[tomadas++] = (float)tiempo[0].gpuFrameTime;
            if (tomadas < medidas.Length) return;
            tomadas = 0;
            System.Array.Sort(medidas);
            float ms = medidas[medidas.Length / 2];
            if (ms > 16.6f)
            {
                holgados = 0;
                if (paso == Pasos.Length - 1) return;
                // Si acababa de subir, estaba bien donde estaba: tardará más en volver a probar.
                sube = Mathf.Min(40, sube * 2);
                paso = Mathf.Min(Pasos.Length - 1, paso + (ms > 24f ? 2 : 1));
                espera = 30;
                return;
            }
            if (paso == 0) return;
            float mas = Pasos[paso - 1] / Pasos[paso];
            holgados = ms * mas * mas < 14f ? holgados + 1 : 0;
            if (holgados < sube) return;
            holgados = 0;
            paso--;
            espera = 30;
        }

        private sealed class Salida : MonoBehaviour
        {
            public RenderTexture Imagen;
            public Material Material;

            private void OnRenderImage(RenderTexture source, RenderTexture target)
            {
                if (Imagen != null) Graphics.Blit(Imagen, target, Material);
                else Graphics.Blit(source, target);
            }
        }
    }
}