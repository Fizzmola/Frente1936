using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Edificios de la galería en un escenario de batalla ('edificio clave x y ancho fondo giro'). El núcleo los trata
    /// como un muro alto macizo sobre su huella; aquí se pone encima el modelo de Resources/Galeria/Edificios, girado
    /// y centrado en esa huella, apoyado en el suelo. Si falta el FBX se dibuja la casa procedural de siempre.
    /// 'decorado' pone el mismo tipo de modelo sin cuerpo en el núcleo: empedrados, acequias, puentes y arbolado.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private const string GaleriaPrefix = "edificio:";
        private const string DecoradoPrefix = "decorado:";
        private readonly Dictionary<string, GameObject> galeriaModels = new Dictionary<string, GameObject>();

        private GameObject GaleriaModel(string clave)
        {
            GameObject model;
            if (galeriaModels.TryGetValue(clave, out model)) return model;
            model = Resources.Load<GameObject>("Galeria/Edificios/" + clave);
            galeriaModels[clave] = model;
            return model;
        }

        /// <summary>El muro macizo de un edificio de la galería no se dibuja: lo cubre su modelo.</summary>
        private bool DrawnByGaleria(Obstacle o)
        {
            if (!o.Tall) return false;
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix)) continue;
                if (d.X0 != o.X0 || d.Y0 != o.Y0 || d.X1 != o.X1 || d.Y1 != o.Y1) continue;
                return GaleriaModel(d.Kind.Substring(GaleriaPrefix.Length)) != null;
            }
            return false;
        }

        private void GaleriaBuildings()
        {
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!d.Kind.StartsWith(GaleriaPrefix) && !d.Kind.StartsWith(DecoradoPrefix)) continue;
                string clave = d.Kind.Substring(GaleriaPrefix.Length);
                GameObject prefab = GaleriaModel(clave);
                if (prefab == null) continue;
                GameObject holder = new GameObject("Edificio (" + clave + ")");
                holder.transform.SetParent(root.transform, false);
                GameObject m = Instantiate(prefab, holder.transform);
                m.transform.localPosition = Vector3.zero;
                // El núcleo invierte y (ToWorld): un giro antihorario en el plano es horario en Unity.
                holder.transform.localRotation = Quaternion.Euler(0f, (float)d.Turn, 0f);
                Bounds b;
                if (!GaleriaBounds(holder, out b)) { Destroy(holder); continue; }
                double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
                // Se apoya en el punto más bajo de la huella para que no quede flotando en una pendiente.
                float suelo = Mathf.Min(Mathf.Min(session.ToWorld(d.X0, d.Y0).y, session.ToWorld(d.X1, d.Y1).y),
                    Mathf.Min(session.ToWorld(d.X0, d.Y1).y, session.ToWorld(d.X1, d.Y0).y));
                Vector3 centro = session.ToWorld(cx, cy);
                holder.transform.position += new Vector3(centro.x - b.center.x, suelo - b.min.y, centro.z - b.center.z);
                foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

        private static bool GaleriaBounds(GameObject g, out Bounds b)
        {
            b = new Bounds(g.transform.position, Vector3.zero);
            bool hay = false;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (!hay) { b = r.bounds; hay = true; }
                else b.Encapsulate(r.bounds);
            }
            return hay;
        }
    }
}
