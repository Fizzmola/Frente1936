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
            Niebla(contact);

            const int steps = 4;
            RenderTexture glow = RenderTexture.GetTemporary(w / 2, h / 2, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(source, glow, material, 2);
            for (int k = 1; k <= steps; k++) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            for (int k = steps - 1; k >= 1; k--) glow = Paso(glow, Mathf.Max(4, w >> (k + 1)), Mathf.Max(4, h >> (k + 1)));
            if (contact && Prefs.Air > 0) Rayos(source, glow, w, h);
            material.SetTexture("_Resplandor", glow);
            Graphics.Blit(source, target, material, 4);
            RenderTexture.ReleaseTemporary(glow);
            if (shade != null) RenderTexture.ReleaseTemporary(shade);
        }

        /// <summary>Altura del suelo bajo la cámara: desde ahí se mide la niebla baja. La pone la cámara del jugador.</summary>
        public static float Suelo;

        /// <summary>
        /// Niebla baja: se acumula cerca del suelo, clarea hacia arriba y se enciende mirando al sol. Es suave a las
        /// distancias de combate para no esconder a quien los bots sí ven.
        /// </summary>
        private void Niebla(bool depth)
        {
            float density = !depth || Prefs.Air == 0 ? 0f : Prefs.Air == 2 ? 0.0024f : 0.001f;
            Transform t = cam.transform;
            material.SetVector("_Niebla", new Vector4(density, 1f / 9f, t.position.y - Suelo, 0f));
            if (density <= 0f) return;
            Vector3 up = new Vector3(t.right.y, t.up.y, t.forward.y);
            material.SetVector("_Arriba", new Vector4(up.x, up.y, up.z, 0f));
            Color c = RenderSettings.fogColor;
            material.SetVector("_NieblaColor", new Vector4(c.r, c.g, c.b, 0f));
            Light sun = RenderSettings.sun;
            Vector3 to = sun == null ? Vector3.zero : Quaternion.Inverse(t.rotation) * -sun.transform.forward;
            material.SetVector("_HaciaSol", new Vector4(to.x, to.y, to.z, 0f));
        }

        /// <summary>Rayos de sol entre casas y ramas. Van sumados al resplandor, así que la mezcla final no cambia.</summary>
        private void Rayos(RenderTexture source, RenderTexture glow, int w, int h)
        {
            Light sun = RenderSettings.sun;
            // Fuera de Arén los rayos son más tenues, salvo que se pidan marcados.
            float strength = Mathf.Max(Cine, Prefs.Air == 2 ? 0.9f : 0.45f);
            if (sun == null) return;
            Vector3 hacia = -sun.transform.forward;
            float frente = Vector3.Dot(cam.transform.forward, hacia);
            if (frente < 0.15f) return;
            Vector3 v = cam.WorldToViewportPoint(cam.transform.position + hacia * 500f);
            material.SetVector("_Sol", new Vector4(v.x, v.y, Mathf.Clamp01((frente - 0.15f) * 2.2f) * strength, (float)w / h));
            material.SetVector("_SolColor", new Vector4(1.15f, 0.86f, 0.55f, 0f) * 0.9f);
            RenderTexture rays = RenderTexture.GetTemporary(w / 4, h / 4, 0, RenderTextureFormat.DefaultHDR);
            Graphics.Blit(source, rays, material, 5);
            rays = Paso(rays, w / 4, h / 4);
            Graphics.Blit(rays, glow, material, 6);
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
