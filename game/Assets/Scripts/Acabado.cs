using UnityEngine;

namespace Frente.Game
{
    /// <summary>Acabado de la imagen: sombra de contacto, resplandor y color. Solo presentación; en calidad mínima no se usa.</summary>
    public sealed class Acabado : MonoBehaviour
    {
        private static Material material;
        private Camera cam;

        /// <summary>0, el acabado común; 1, el de cine de Arén: más contraste, menos color, sombra fría, luz cálida y más nitidez.</summary>
        public static float Cine;

        public static void Poner(Camera camera)
        {
            if (camera == null || camera.GetComponent<Acabado>() != null) return;
            camera.gameObject.AddComponent<Acabado>().cam = camera;
            camera.allowHDR = true;
        }

        private void Update()
        {
            if (cam != null) cam.depthTextureMode = Prefs.Quality >= 2 ? DepthTextureMode.Depth : DepthTextureMode.None;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (material == null)
            {
                Shader shader = Resources.Load<Shader>("Grafica/Camara");
                if (shader != null && shader.isSupported) material = new Material(shader);
            }
            if (material == null || cam == null || Prefs.Quality < 1)
            {
                Graphics.Blit(source, target);
                return;
            }
            int w = Mathf.Max(8, source.width), h = Mathf.Max(8, source.height);
            float tall = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f);
            material.SetVector("_Lente", new Vector4(tall * w / h, tall, 0f, 0f));

            bool contact = Prefs.Quality >= 2 && (cam.depthTextureMode & DepthTextureMode.Depth) != 0;
            RenderTexture shade = null;
            if (contact)
            {
                RenderTexture raw = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.RGHalf);
                shade = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.RGHalf);
                Graphics.Blit(source, raw, material, 0);
                Graphics.Blit(raw, shade, material, 1);
                RenderTexture.ReleaseTemporary(raw);
                material.SetTexture("_Contacto", shade);
            }
            material.SetFloat("_ConContacto", contact ? 1f : 0f);
            material.SetFloat("_Cine", Cine);

            const int steps = 4;
            RenderTexture glow = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(source, glow, material, 2);
            for (int k = 1; k <= steps; k++) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            for (int k = steps - 1; k >= 1; k--) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            material.SetTexture("_Resplandor", glow);
            Graphics.Blit(source, target, material, 4);
            RenderTexture.ReleaseTemporary(glow);
            if (shade != null) RenderTexture.ReleaseTemporary(shade);
        }

        private static RenderTexture Paso(RenderTexture from, int w, int h)
        {
            RenderTexture to = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(from, to, material, 3);
            RenderTexture.ReleaseTemporary(from);
            return to;
        }
    }
}
