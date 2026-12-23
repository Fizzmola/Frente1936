using System.Collections.Generic;
using Frente.Core;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// P3-01 a P3-05: casa aragonesa, pajar y fuente modelados en Blender (tools/blender/casa_aragonesa.py).
    /// P3-06: utilería (carro, barriles, sacos, abrevadero, leñera y tinajas) de tools/blender/utileria_aragonesa.py.
    /// P3-07: variantes 'casabaja' (una planta con corral tapiado) y 'esquina' (puertas a la calle y al callejón).
    /// El núcleo sigue mandando: cada pieza se coloca sobre la huella de su casa o de su pilón, que el escenario
    /// marca con 'dress aragonesa|pajar|fuente'. Si falta el FBX, se dibuja lo procedural de siempre.
    /// Sin comprobar en Unity: la orientación y la escala de importación del FBX se miran en Play.
    /// </summary>
    public sealed partial class BattlefieldView
    {
        private readonly Dictionary<string, GameObject> aragoneseModels = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Material> aragoneseMaterials = new Dictionary<string, Material>();

        /// <summary>P3-06: utilería de tools/blender/utileria_aragonesa.py, cada una sobre su 'cover' o su 'wall'.</summary>
        private static readonly string[] AragoneseProps = { "carro", "barriles", "sacos", "abrevadero", "lenera", "tinajas" };
        private static readonly string[] AragonesePropFiles = { "Carro", "Barriles", "Sacos", "Abrevadero", "Lenera", "Tinajas" };

        private static bool IsAragoneseKind(string kind)
        {
            return IsAragoneseBuilding(kind) || kind == "fuente" || System.Array.IndexOf(AragoneseProps, kind) >= 0;
        }

        /// <summary>Piezas que van sobre una casa del núcleo: se colocan en el bucle de casas, no con el ropaje.</summary>
        private static bool IsAragoneseBuilding(string kind)
        {
            return kind == "aragonesa" || kind == "pajar" || kind == "casabaja" || kind == "esquina";
        }

        /// <summary>
        /// P3-07: fondo del corral de la casa baja, por detrás de su borde y0 (art/casas/medidas.json). Sus tapias son
        /// 'wall' del escenario fuera de la huella de la casa y las dibuja la pieza.
        /// </summary>
        private const double AragoneseCorralDepth = 6.0;

        /// <summary>
        /// Rectángulo del núcleo que ocupa toda la pieza: su huella, el pilar de la fuente (1 m alrededor) o el corral
        /// de la casa baja. El corral se gira con la pieza: Unity gira el modelo y, en el núcleo, eso es un giro
        /// antihorario (ToWorld invierte y).
        /// </summary>
        private static void AragoneseReach(Dressing d, out double x0, out double y0, out double x1, out double y1)
        {
            double margin = d.Kind == "fuente" ? 1.0 : 0.0;
            x0 = d.X0 - margin;
            y0 = d.Y0 - margin;
            x1 = d.X1 + margin;
            y1 = d.Y1 + margin;
            if (d.Kind != "casabaja") return;
            double cx = (d.X0 + d.X1) / 2.0, cy = (d.Y0 + d.Y1) / 2.0;
            double hx = (d.X1 - d.X0) / 2.0, hy = (d.Y1 - d.Y0) / 2.0;
            double angle = d.Turn * System.Math.PI / 180.0;
            double cos = System.Math.Cos(angle), sin = System.Math.Sin(angle);
            double[] lx = { -hx, hx, -hx, hx };
            double[] ly = { -hy - AragoneseCorralDepth, -hy - AragoneseCorralDepth, hy, hy };
            x0 = y0 = double.MaxValue;
            x1 = y1 = double.MinValue;
            for (int i = 0; i < 4; i++)
            {
                double rx = cx + lx[i] * cos - ly[i] * sin, ry = cy + lx[i] * sin + ly[i] * cos;
                x0 = System.Math.Min(x0, rx);
                y0 = System.Math.Min(y0, ry);
                x1 = System.Math.Max(x1, rx);
                y1 = System.Math.Max(y1, ry);
            }
        }

        private static string AragoneseResource(string kind)
        {
            int prop = System.Array.IndexOf(AragoneseProps, kind);
            if (prop >= 0) return "UtileriaAragonesa/" + AragonesePropFiles[prop];
            if (kind == "casabaja") return "CasaAragonesa/CasaBajaAragonesa";
            if (kind == "esquina") return "CasaAragonesa/CasaEsquinaAragonesa";
            return kind == "aragonesa" ? "CasaAragonesa/CasaAragonesa"
                : kind == "pajar" ? "CasaAragonesa/PajarAragones" : "CasaAragonesa/FuenteAragonesa";
        }

        private GameObject AragoneseModel(string kind)
        {
            GameObject model;
            if (aragoneseModels.TryGetValue(kind, out model)) return model;
            model = Resources.Load<GameObject>(AragoneseResource(kind));
            aragoneseModels[kind] = model;
            return model;
        }

        private Dressing AragoneseDressingAt(double x0, double y0, double x1, double y1)
        {
            foreach (Dressing d in session.Scenario.Dresses)
                if (IsAragoneseKind(d.Kind) && d.X0 == x0 && d.Y0 == y0 && d.X1 == x1 && d.Y1 == y1) return d;
            return null;
        }

        /// <summary>Casa con pieza de Blender: se coloca la pieza y no se levanta la casa procedural.</summary>
        private bool AragoneseHouse(House h)
        {
            Dressing d = AragoneseDressingAt(h.X0, h.Y0, h.X1, h.Y1);
            return d != null && PlaceAragonese(d);
        }

        /// <summary>
        /// Cuerpos del núcleo que ya dibuja una pieza: la escalera y la cadiera dentro de la casa, el pilón y el
        /// pilar de la fuente (a menos de 1 m del pilón), la utilería sobre su huella y las tapias del corral de la casa
        /// baja. Solo si el FBX se ha cargado.
        /// </summary>
        private bool DrawnByAragonese(Obstacle o)
        {
            foreach (Dressing d in session.Scenario.Dresses)
            {
                if (!IsAragoneseKind(d.Kind) || AragoneseModel(d.Kind) == null) continue;
                double x0, y0, x1, y1;
                AragoneseReach(d, out x0, out y0, out x1, out y1);
                if (o.X0 >= x0 - 1e-6 && o.X1 <= x1 + 1e-6 && o.Y0 >= y0 - 1e-6 && o.Y1 <= y1 + 1e-6) return true;
            }
            return false;
        }

        /// <summary>
        /// Coloca la pieza con su origen en el centro de la huella, al nivel del suelo. Cada objeto del FBX lleva un
        /// solo material, que se elige por el sufijo de su nombre (_cal, _piedra, _teja...).
        /// </summary>
        private bool PlaceAragonese(Dressing d)
        {
            GameObject model = AragoneseModel(d.Kind);
            if (model == null) return false;
            MeshFilter[] filters = model.GetComponentsInChildren<MeshFilter>(true);
            if (filters == null || filters.Length == 0) return false;
            GameObject piece = new GameObject("Pieza aragonesa (" + d.Kind + ")");
            piece.transform.SetParent(root.transform, false);
            piece.transform.localPosition = session.ToWorld((d.X0 + d.X1) / 2.0, (d.Y0 + d.Y1) / 2.0);
            piece.transform.localRotation = Quaternion.Euler(0f, (float)d.Turn, 0f);
            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == null) continue;
                GameObject part = new GameObject(filter.name);
                part.transform.SetParent(piece.transform, false);
                part.transform.localPosition = filter.transform.localPosition;
                part.transform.localRotation = filter.transform.localRotation;
                part.transform.localScale = filter.transform.localScale;
                part.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = AragoneseMaterial(filter.name);
            }
            return true;
        }

        private Material AragoneseMaterial(string objectName)
        {
            int cut = objectName.LastIndexOf('_');
            string key = cut >= 0 ? objectName.Substring(cut + 1) : objectName;
            // Blender numera los nombres repetidos (_cal.001): el número no forma parte del material.
            int number = key.IndexOf('.');
            if (number > 0) key = key.Substring(0, number);
            Material m;
            if (aragoneseMaterials.TryGetValue(key, out m)) return m;
            // Los acabados de la galería (tools/blender/acabados.py; docs/ASSET_LICENSES.md, «acabados-modelos»).
            if (key == "cal") m = ImportedSurface("Cal aragonesa", "Acabados/cal_blanca", Color.white);
            else if (key == "caliza") m = ImportedSurface("Caliza labrada", "Acabados/caliza", Color.white);
            else if (key == "silleria") m = ImportedSurface("Sillería", "Acabados/silleria", Color.white);
            else if (key == "piedra") m = ImportedSurface("Mampostería aragonesa", "Acabados/mamposteria", Color.white);
            else if (key == "teja") m = ImportedSurface("Teja aragonesa", "Acabados/teja", Color.white);
            else if (key == "madera") m = ImportedSurface("Madera aragonesa", "Acabados/madera", Color.white);
            else if (key == "suelo") m = ImportedSurface("Losas del zaguán", "Acabados/empedrado", Color.white);
            if (m == null) m = Paint(AragoneseColor(key));
            aragoneseMaterials[key] = m;
            return m;
        }

        private static Color AragoneseColor(string key)
        {
            if (key == "hierro") return new Color(0.1f, 0.1f, 0.1f);
            // P3-06: colores planos de la utilería, sin textura (docs/evidence/p3-utileria/RECURSOS.md).
            if (key == "barro") return new Color(0.75f, 0.54f, 0.41f);
            if (key == "saco") return new Color(0.67f, 0.61f, 0.5f);
            if (key == "lena") return new Color(0.77f, 0.67f, 0.53f);
            if (key == "agua") return new Color(0.16f, 0.30f, 0.33f);
            if (key == "oscuro") return new Color(0.08f, 0.07f, 0.06f);
            if (key == "cal" || key == "sillar" || key == "caliza" || key == "silleria") return new Color(0.93f, 0.9f, 0.84f);
            if (key == "teja") return new Color(0.62f, 0.36f, 0.24f);
            if (key == "madera") return new Color(0.42f, 0.3f, 0.2f);
            return new Color(0.55f, 0.53f, 0.5f);
        }
    }
}
