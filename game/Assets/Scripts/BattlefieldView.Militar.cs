using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Cajas militares, latas de munición y radio de campaña (Poly Haven, CC0). Solo adorno: no cubren ni estorban.</summary>
    public sealed partial class BattlefieldView
    {
        /// <summary>
        /// Coloca un modelo de Resources/Militar con la base en ese punto; null si falta. De lejos no se dibuja, porque
        /// cada caja lleva miles de triángulos.
        /// </summary>
        private Transform Militar(string mesh, string texture, Transform parent, Vector3 at, Quaternion turn)
        {
            Mesh shape = Resources.Load<Mesh>("Militar/" + mesh);
            Material surface;
            if (!militares.TryGetValue(texture, out surface) || surface == null) militares[texture] = surface = ImportedSurface(texture, "Militar/" + texture, Color.white);
            if (shape == null || surface == null) return null;
            Transform t = Part(shape, parent, at, Vector3.one, surface);
            t.localRotation = turn;
            LODGroup far = t.gameObject.AddComponent<LODGroup>();
            far.SetLODs(new[] { new LOD(0.012f, new Renderer[] { t.GetComponent<MeshRenderer>() }) });
            far.RecalculateBounds();
            return t;
        }

        private readonly System.Collections.Generic.Dictionary<string, Material> militares = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>Encima de una pila del campamento: caja cerrada con una lata o, en las grandes, la radio.</summary>
        private void SobrePila(Mueble m, Vector3 top, Vector3 along)
        {
            Quaternion turn = Quaternion.LookRotation(Vector3.Cross(along, Vector3.up));
            if (m.Width >= 2.3)
            {
                Militar("Radio", "Radio", root.transform, top, turn);
                Militar("RadioAccesorios", "RadioAccesorios", root.transform, top, turn);
                return;
            }
            if (Militar("CajaCerrada", "CajaMilitar", root.transform, top, turn) == null) return;
            Militar("LataMunicion", "LataMunicion", root.transform, top + along * 0.12f + Vector3.up * 0.29f, turn * Quaternion.Euler(0f, 70f, 0f));
        }

        /// <summary>Caja del Apoyo: abierta y con dos latas al lado; false si faltan los modelos.</summary>
        private bool CajaDeMunicion(Transform crate)
        {
            if (Militar("CajaAbierta", "CajaMilitar", crate, Vector3.zero, Quaternion.identity) == null) return false;
            Militar("LataMunicion", "LataMunicion", crate, new Vector3(0.56f, 0f, 0.1f), Quaternion.Euler(0f, 12f, 0f));
            Militar("LataMunicion", "LataMunicion", crate, new Vector3(0.7f, 0f, -0.05f), Quaternion.Euler(0f, -24f, 0f));
            return true;
        }
    }
}
