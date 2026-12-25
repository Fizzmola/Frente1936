using UnityEngine;

namespace Frente.Game
{
    /// <summary>Acabado de la imagen: sombra de contacto, resplandor y color. Solo presentación; en calidad mínima no se usa.</summary>
    public sealed class Acabado : MonoBehaviour
    {
        private static Material material;
        private Camera cam;
        private RenderTexture ojo;
        private bool visto;

        /// <summary>0, el acabado común; 1, el de cine de Arén: más contraste, menos color, sombra fría, luz cálida y más nitidez.</summary>
        public static float Cine;
        /// <summary>Mapas v2: negros más hondos, halo en las luces, color según la luz y grano de película.</summary>
        public static float V2;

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
            material.SetFloat("_V2", V2);

            const int steps = 4;
            RenderTexture glow = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(source, glow, material, 2);
            for (int k = 1; k <= steps; k++) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            for (int k = steps - 1; k >= 1; k--) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            if (contact) Rayos(source, glow, w, h);
            material.SetTexture("_Resplandor", glow);
            if (ojo == null) ojo = new RenderTexture(1, 1, 0, RenderTextureFormat.ARGBHalf) { filterMode = FilterMode.Point };
            if (!ojo.IsCreated()) { ojo.Create(); visto = false; }
            // La primera vez, de golpe; después, algo menos de un segundo.
            material.SetFloat("_Rapidez", visto ? 1f - Mathf.Exp(-Time.unscaledDeltaTime * 2.2f) : 1f);
            Graphics.Blit(source, ojo, material, 6);
            visto = true;
            material.SetTexture("_Exposicion", ojo);
            Graphics.Blit(source, target, material, 4);
            RenderTexture.ReleaseTemporary(glow);
            if (shade != null) RenderTexture.ReleaseTemporary(shade);
        }

        private void OnDestroy()
        {
            if (ojo != null) { ojo.Release(); Destroy(ojo); }
        }

        /// <summary>Rayos de sol entre casas y ramas. Van sumados al resplandor, así que la mezcla final no cambia.</summary>
        private void Rayos(RenderTexture source, RenderTexture glow, int w, int h)
        {
            Light sun = RenderSettings.sun;
            if (sun == null || Cine <= 0f) return;
            Vector3 hacia = -sun.transform.forward;
            float frente = Vector3.Dot(cam.transform.forward, hacia);
            if (frente < 0.15f) return;
            Vector3 v = cam.WorldToViewportPoint(cam.transform.position + hacia * 500f);
            material.SetVector("_Sol", new Vector4(v.x, v.y, Mathf.Clamp01((frente - 0.15f) * 2.2f) * Cine, (float)w / h));
            material.SetVector("_SolColor", new Vector4(1.15f, 0.86f, 0.55f, 0f) * 0.9f);
            RenderTexture rays = RenderTexture.GetTemporary(w / 4, h / 4, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(source, rays, material, 5);
            rays = Paso(rays, w / 4, h / 4);
            Graphics.Blit(rays, glow, material, 7);
            RenderTexture.ReleaseTemporary(rays);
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
