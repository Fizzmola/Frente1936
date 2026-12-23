using UnityEngine;

namespace Frente.Game
{
    /// <summary>
    /// Manos de primera persona que cierran sobre el arma: puño en la empuñadura o en la garganta de la culata y
    /// palma por debajo del guardamanos. Las medidas de cada dedo están en tablas para que el simulador de Blender
    /// (tools/blender/ver_agarre.py) dibuje exactamente las mismas manos. Solo es imagen.
    /// </summary>
    public static class ManoAgarre
    {
        // Mano derecha. Origen: centro de la empuñadura; y sube por ella, z hacia la boca, x a la derecha.
        // Cada fila: centro x, y, z; tamaño x, y, z (metros).
        public static readonly float[] Puno =
        {
            0.0290f, -0.0040f, -0.0060f, 0.0200f, 0.0820f, 0.0600f,
            0.0080f, 0.0020f, -0.0330f, 0.0440f, 0.0580f, 0.0200f,
            0.0040f, -0.0320f, 0.0300f, 0.0580f, 0.0200f, 0.0200f,
            0.0040f, -0.0100f, 0.0310f, 0.0580f, 0.0200f, 0.0200f,
            0.0040f, 0.0120f, 0.0300f, 0.0580f, 0.0200f, 0.0200f,
            -0.0260f, -0.0320f, 0.0120f, 0.0140f, 0.0190f, 0.0400f,
            -0.0260f, -0.0100f, 0.0130f, 0.0140f, 0.0190f, 0.0400f,
            -0.0260f, 0.0120f, 0.0120f, 0.0140f, 0.0190f, 0.0400f,
            -0.0240f, 0.0340f, 0.0020f, 0.0150f, 0.0190f, 0.0580f,
        };

        // Mano izquierda. Origen: cara de abajo del guardamanos.
        public static readonly float[] Palma =
        {
            0.0000f, -0.0110f, 0.0000f, 0.0700f, 0.0220f, 0.0860f,
            -0.0080f, -0.0140f, -0.0500f, 0.0500f, 0.0300f, 0.0300f,
            0.0330f, 0.0100f, -0.0330f, 0.0150f, 0.0480f, 0.0190f,
            0.0330f, 0.0110f, -0.0110f, 0.0150f, 0.0500f, 0.0190f,
            0.0330f, 0.0110f, 0.0110f, 0.0150f, 0.0500f, 0.0190f,
            0.0330f, 0.0100f, 0.0330f, 0.0150f, 0.0460f, 0.0190f,
            -0.0340f, 0.0110f, 0.0140f, 0.0160f, 0.0440f, 0.0220f,
        };

        public static readonly Vector3 MunecaPuno = new Vector3(0.018f, -0.040f, -0.044f);
        public static readonly Vector3 MunecaPalma = new Vector3(-0.012f, -0.022f, -0.062f);
        /// <summary>De dónde sale el índice en el puño y dónde está el gatillo en el arma.</summary>
        public static readonly Vector3 Nudillo = new Vector3(0.026f, 0.032f, 0.014f);
        public static readonly Vector3 Gatillo = new Vector3(0.010f, -0.024f, 0.004f);
        /// <summary>La mano de apoyo de la pistola envuelve a la otra: el puño, en espejo y algo mayor.</summary>
        public const float EscalaApoyo = 1.2f;
        /// <summary>Fila del talón de la mano en Puno: la de apoyo no lo lleva, ahí está la otra mano.</summary>
        public const int Talon = 1;
        public static readonly Vector3 ApoyoPistola = new Vector3(-0.006f, -0.014f, 0.004f);

        /// <summary>Inclinación de la mano derecha: mucho más tumbada en una culata de fusil que en un pistolete.</summary>
        public static float Inclinacion(string agarre) { return agarre == "fusil" ? 38f : agarre == "puños" ? 0f : 16f; }

        public static Transform Montar(string nombre, float[] tabla, bool espejo, float escala, Transform padre, Material piel)
        {
            GameObject g = new GameObject(nombre);
            g.transform.SetParent(padre, false);
            g.transform.localScale = Vector3.one * escala;
            float lado = espejo ? -1f : 1f;
            for (int i = 0; i + 5 < tabla.Length; i += 6)
                Cubo(g.transform, new Vector3(tabla[i] * lado, tabla[i + 1], tabla[i + 2]), new Vector3(tabla[i + 3], tabla[i + 4], tabla[i + 5]), piel);
            return g.transform;
        }

        public static Transform Cubo(Transform padre, Vector3 centro, Vector3 medida, Material piel)
        {
            GameObject g = new GameObject("Dedo");
            g.transform.SetParent(padre, false);
            g.transform.localPosition = centro;
            g.transform.localScale = medida;
            g.AddComponent<MeshFilter>().sharedMesh = Shapes.Redondo;
            MeshRenderer r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = piel;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// <summary>Estira el índice desde su nudillo hasta el gatillo. Todo en coordenadas del puño.</summary>
        public static void Indice(Transform dedo, Vector3 empunadura, Quaternion giro)
        {
            Vector3 punta = Quaternion.Inverse(giro) * (Gatillo - empunadura);
            Vector3 d = punta - Nudillo;
            // Si el gatillo queda lejos, el dedo apunta hacia él pero no se estira más que un dedo.
            float largo = Mathf.Clamp(d.magnitude, 0.03f, 0.085f);
            dedo.localPosition = Nudillo + d.normalized * (largo * 0.5f);
            dedo.localRotation = Quaternion.LookRotation(d, Vector3.up);
            dedo.localScale = new Vector3(0.016f, 0.017f, largo);
        }
    }
}
