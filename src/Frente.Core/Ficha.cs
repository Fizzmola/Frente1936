using System;

namespace Frente.Core
{
    /// <summary>
    /// Tipo de casa descrito con datos: 'ficha nombre estilo clave=valor ...' en el escenario. Después, 'casa', 'solar',
    /// 'pasadizo' o 'soportal' usan ese nombre en lugar del estilo. Solo cambia el dibujo: la huella, la puerta y la
    /// colisión siguen saliendo de la planta. Lo que no se escribe queda como en el estilo de partida.
    /// </summary>
    public sealed class Ficha
    {
        public string Name = "";
        public string Style = "";
        /// <summary>Metros de fachada por ventana.</summary>
        public double Spacing = 2.7;
        /// <summary>Ancho y alto de las ventanas de los pisos.</summary>
        public double WindowWidth = 0.9;
        public double WindowHeight = 1.2;
        /// <summary>Altura de la planta baja y de cada piso.</summary>
        public double GroundFloor = 3.3;
        public double Floor = 2.9;
        /// <summary>Parte de las ventanas con balcón y con contraventanas, de 0 a 1; -1: lo que toque en su estilo.</summary>
        public double Balconies = -1.0;
        public double Shutters = -1.0;
        /// <summary>Subida del tejado por metro.</summary>
        public double Pitch = 0.34;
        /// <summary>Color del muro y de los marcos (rojo, verde y azul, 1 es el de la textura); null: el de su estilo.</summary>
        public double[] Tone;
        public double[] Trim;

        public static Ficha Read(string[] w, out string error)
        {
            error = "se esperaba: ficha nombre " + string.Join("|", Planta.Styles) + " clave=valor ...";
            if (w.Length < 3 || Array.IndexOf(Planta.Styles, w[2]) < 0) return null;
            if (Array.IndexOf(Planta.Styles, w[1]) >= 0)
            {
                error = "una ficha no puede llamarse como un estilo: " + w[1];
                return null;
            }
            Ficha f = new Ficha { Name = w[1], Style = w[2] };
            for (int i = 3; i < w.Length; i++)
            {
                string[] pair = TextTools.Cut(w[i], "=");
                error = "ficha " + f.Name + ": no se entiende '" + w[i] + "'";
                if (pair.Length != 2) return null;
                bool ok;
                switch (pair[0])
                {
                    case "paso": ok = Value(pair[1], 1.6, 8.0, ref f.Spacing); break;
                    case "ancho": ok = Value(pair[1], 0.4, 1.6, ref f.WindowWidth); break;
                    case "alto": ok = Value(pair[1], 0.4, 2.0, ref f.WindowHeight); break;
                    case "bajo": ok = Value(pair[1], 2.4, 5.0, ref f.GroundFloor); break;
                    case "piso": ok = Value(pair[1], 2.4, 4.5, ref f.Floor); break;
                    case "balcones": ok = Value(pair[1], 0.0, 1.0, ref f.Balconies); break;
                    case "contraventanas": ok = Value(pair[1], 0.0, 1.0, ref f.Shutters); break;
                    case "tejado": ok = Value(pair[1], 0.1, 0.9, ref f.Pitch); break;
                    case "tono": ok = Color(pair[1], ref f.Tone); break;
                    case "marco": ok = Color(pair[1], ref f.Trim); break;
                    default: ok = false; break;
                }
                if (!ok) return null;
            }
            error = "";
            if (f.WindowWidth + 0.7 > f.Spacing) error = "ficha " + f.Name + ": las ventanas no caben con ese paso";
            else if (f.WindowHeight + 0.8 > f.Floor) error = "ficha " + f.Name + ": las ventanas no caben en el piso";
            return error.Length == 0 ? f : null;
        }

        private static bool Value(string text, double min, double max, ref double target)
        {
            double v = TextTools.Number(text);
            if (!(v >= min && v <= max)) return false;
            target = v;
            return true;
        }

        private static bool Color(string text, ref double[] target)
        {
            string[] part = TextTools.Cut(text, "@");
            if (part.Length != 3) return false;
            double[] c = new double[3];
            for (int i = 0; i < 3; i++) if (!Value(part[i], 0.0, 1.5, ref c[i])) return false;
            target = c;
            return true;
        }
    }
}
