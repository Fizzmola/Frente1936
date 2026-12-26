using UnityEngine;
using UnityEngine.Rendering;

namespace Frente.Game
{
    /// <summary>
    /// Árboles lejanos como retratos: al entrar en un pueblo se fotografía cada árbol desde ocho lados en un atlas y, a partir de
    /// cierta distancia, cada uno es un rectángulo con su foto y la dirección de sus hojas, para que el sol le dé igual que al bueno.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const int RetratoLados = 8, RetratoColumnas = 16, RetratoAncho = 128, RetratoAlto = 192;
        /// <summary>Nivel de más: árboles ya retratados que aún están cerca para dar sombra.</summary>
        private const int SoloSombra = 3;
        private static RenderTexture retratoColor, retratoNormal;
        /// <summary>Con qué hojas se retrataron: las de los v2 o las de siempre.</summary>
        private static bool retratoModerno;
        private static Vector4[] retratoCaja;
        private static Mesh retratoMalla;
        private Material retratoInstancia;
        private MaterialPropertyBlock[] retratoDatos;
        /// <summary>Para medir: los lejanos como antes, con hojas sueltas.</summary>
        internal static bool SinRetratos;

        private bool HayRetratos { get { return !SinRetratos && retratoInstancia != null && retratoDatos != null; } }

        private void RetrataArboles()
        {
            int types = Especies * Variantes, rows = (types + 1) / 2;
            Shader oven = Resources.Load<Shader>("Grafica/Horno"), far = Resources.Load<Shader>("Grafica/Lejano");
            if (oven == null || far == null || !oven.isSupported || !far.isSupported || SystemInfo.supportedRenderTargetCount < 2) return;
            if (retratoColor != null && retratoModerno != moderno)
            {
                retratoColor.Release();
                retratoNormal.Release();
                retratoColor = null;
            }
            if (retratoColor == null || !retratoColor.IsCreated()) Hornea(oven, types, rows);
            retratoModerno = moderno;
            if (retratoInstancia == null) retratoInstancia = new Material(far) { name = "Pueblo árbol lejano", enableInstancing = true };
            retratoInstancia.mainTexture = retratoColor;
            retratoInstancia.SetTexture("_Direccion", retratoNormal);
            retratoInstancia.SetTexture("_Ruido", Resources.Load<Texture2D>("Acabados/ruido"));
            retratoInstancia.SetFloat("_Aren", arenTono);
            retratoInstancia.SetVector("_Granate", Ciruelos());
            retratoDatos = new MaterialPropertyBlock[types];
            for (int t = 0; t < types; t++)
            {
                retratoDatos[t] = new MaterialPropertyBlock();
                retratoDatos[t].SetVector("_Celda", new Vector4(t % 2 * RetratoLados, t / 2, 1f / RetratoColumnas, 1f / rows));
                retratoDatos[t].SetVector("_Caja", retratoCaja[t]);
            }
        }

        private void Hornea(Shader oven, int types, int rows)
        {
            // Al doble y reducido después: bordes suaves.
            int w = RetratoColumnas * RetratoAncho, h = rows * RetratoAlto;
            RenderTexture color = RenderTexture.GetTemporary(w * 2, h * 2, 24, RenderTextureFormat.ARGB32), normal = RenderTexture.GetTemporary(w * 2, h * 2, 0, RenderTextureFormat.ARGB32);
            Material leaf = new Material(oven), bark = new Material(oven);
            leaf.mainTexture = hojasInstancia.mainTexture;
            leaf.SetFloat("_Corte", 0.42f);
            bark.mainTexture = troncoInstancia.mainTexture;
            bark.SetFloat("_Corte", -1f);
            CommandBuffer order = new CommandBuffer { name = "Retratos de árboles" };
            order.SetRenderTarget(new RenderTargetIdentifier[] { color.colorBuffer, normal.colorBuffer }, color.depthBuffer);
            order.ClearRenderTarget(true, true, new Color(0f, 0f, 0f, 0f));
            retratoCaja = new Vector4[types];
            for (int t = 0; t < types; t++)
            {
                Bounds b = hojasMallas[t, 0].bounds;
                float half = Mathf.Max(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z)) * 1.12f;
                retratoCaja[t] = new Vector4(half, -0.06f, b.max.y + 0.03f, 0f);
                for (int k = 0; k < RetratoLados; k++)
                {
                    MaterialPropertyBlock data = new MaterialPropertyBlock();
                    data.SetVector("_Celda", new Vector4(t % 2 * RetratoLados + k, t / 2, 1f / RetratoColumnas, 1f / rows));
                    data.SetVector("_Caja", retratoCaja[t]);
                    data.SetFloat("_Giro", k * Mathf.PI * 2f / RetratoLados);
                    order.DrawMesh(hojasMallas[t, 0], Matrix4x4.identity, leaf, 0, 0, data);
                    if (troncoMallas[t, 0] != null) order.DrawMesh(troncoMallas[t, 0], Matrix4x4.identity, bark, 0, 0, data);
                }
            }
            Graphics.ExecuteCommandBuffer(order);
            order.Release();
            retratoColor = Reduce(color, w, h);
            retratoNormal = Reduce(normal, w, h);
            RenderTexture.ReleaseTemporary(color);
            RenderTexture.ReleaseTemporary(normal);
            Destroy(leaf);
            Destroy(bark);
            retratoMalla = new Mesh { name = "Retrato" };
            retratoMalla.vertices = new[] { new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f) };
            retratoMalla.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            retratoMalla.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            // El sombreador coloca las esquinas: aquí, lo más que puede ocupar.
            retratoMalla.bounds = new Bounds(new Vector3(0f, 2.8f, 0f), new Vector3(9f, 6.4f, 9f));
        }

        private static RenderTexture Reduce(RenderTexture big, int w, int h)
        {
            RenderTexture r = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Retratos" };
            Graphics.Blit(big, r);
            r.GenerateMips();
            return r;
        }
    }
}
