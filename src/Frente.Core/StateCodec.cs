using System;
using System.Text;

namespace Frente.Core
{
    /// <summary>
    /// Escribe o lee el estado con el mismo recorrido, así no pueden desajustarse.
    /// Los decimales se guardan bit a bit: una batalla cargada continúa igual.
    /// </summary>
    public sealed class StateCodec
    {
        /// <summary>
        /// 4: intención y progreso del vendaje. 17: pendiente de la mira. 18 (P6-06): la huella cubre también
        /// el escenario y no se admiten datos sobrantes tras el estado; el estado no cambia.
        /// 20: carril de avance de la IA, armas de apoyo desplegables, proyectiles de mortero y fuego.
        /// 23: expediciones de la IA a los pueblos lejanos.
        /// 24: gesto de la granada, fin de la carrera, fracción de cadencia y última vez útil del arma pesada.
        /// 21: rendición y pausas de la IA entre coberturas y entre comprobaciones.
        /// 27: cañón de posición (de quién es y a dónde tira) y tapias, trastos y casas rotos. La 26 no se carga: dos ramas la usaron para cosas distintas.
        /// 28: mapas v2 (puntos de reunión y casas ardiendo).
        /// </summary>
        public const int Version = 28;
        /// <summary>La más antigua que se sigue cargando.</summary>
        public const int OldestVersion = 3;
        public readonly int FormatVersion;
        private readonly StringBuilder output;
        private readonly char[] input;
        private int at;
        /// <summary>Vacío si todo va bien; si no, el primer problema encontrado.</summary>
        public string Error = "";

        public StateCodec()
        {
            FormatVersion = Version;
            output = new StringBuilder();
            input = new char[0];
        }

        public StateCodec(string text, int formatVersion = Version)
        {
            FormatVersion = formatVersion;
            output = null;
            input = text.ToCharArray();
        }

        public bool Writing()
        {
            return output != null;
        }

        public bool Failed()
        {
            return !Error.Equals("");
        }

        public void Fail(string why)
        {
            if (!Failed()) Error = why;
        }

        public string Text()
        {
            return output.ToString();
        }

        /// <summary>Al leer: true si ya no queda nada más que espacios por leer.</summary>
        public bool AtEnd()
        {
            while (at < input.Length && (input[at] == ' ' || input[at] == '\n' || input[at] == '\r')) at++;
            return at >= input.Length;
        }

        public long Long(long value)
        {
            if (Writing())
            {
                output.Append(value).Append(" ");
                return value;
            }
            while (at < input.Length && (input[at] == ' ' || input[at] == '\n' || input[at] == '\r')) at++;
            bool negative = at < input.Length && input[at] == '-';
            if (negative) at++;
            int start = at;
            long result = 0L;
            // Se acumula en negativo para admitir el menor valor posible.
            while (at < input.Length && input[at] >= '0' && input[at] <= '9')
            {
                result = result * 10L - (input[at] - '0');
                at++;
            }
            if (at == start)
            {
                Fail("guardado incompleto o dañado");
                return 0L;
            }
            return negative ? result : -result;
        }

        public int Whole(int value)
        {
            return (int)Long(value);
        }

        public double Real(double value)
        {
            return BitConverter.Int64BitsToDouble(Long(BitConverter.DoubleToInt64Bits(value)));
        }

        public bool Flag(bool value)
        {
            return Long(value ? 1L : 0L) == 1L;
        }

        private bool SameSize(int length)
        {
            if (Whole(length) == length) return true;
            Fail("el guardado no corresponde a este escenario");
            return false;
        }

        public void Wholes(int[] values)
        {
            if (!SameSize(values.Length)) return;
            for (int i = 0; i < values.Length; i++) values[i] = Whole(values[i]);
        }

        public void Reals(double[] values)
        {
            if (!SameSize(values.Length)) return;
            for (int i = 0; i < values.Length; i++) values[i] = Real(values[i]);
        }

        public void Flags(bool[] values)
        {
            if (!SameSize(values.Length)) return;
            for (int i = 0; i < values.Length; i++) values[i] = Flag(values[i]);
        }

        /// <summary>Lista de longitud variable.</summary>
        public int[] Path(int[] values)
        {
            int length = Whole(values.Length);
            if (length < 0 || length > 100000 || Failed())
            {
                Fail("guardado incompleto o dañado");
                return values;
            }
            int[] result = Writing() ? values : new int[length];
            for (int i = 0; i < length; i++) result[i] = Whole(result[i]);
            return result;
        }
    }

    public sealed class LoadResult
    {
        public Simulation Sim;
        public Scenario Scenario;
        public string Error = "";
    }

    /// <summary>Guardado completo de una batalla: escenario, versión, estado y huella de control.</summary>
    public static class SaveGame
    {
        private const string Mark = "FRENTE-1936-BATALLA";
        private const string Split = "\n=====\n";

        public static string Save(Scenario scenario, Simulation sim)
        {
            StateCodec codec = new StateCodec();
            sim.Sync(codec);
            string body = codec.Text();
            string head = Mark + " " + StateCodec.Version;
            string written = Scenario.Write(scenario);
            return head + Split + written + Split + body + Split + Hash(Signed(StateCodec.Version, written, body));
        }

        public static LoadResult Load(string text)
        {
            LoadResult result = new LoadResult();
            // Un editor o una copia de Windows pueden pasarlo a CRLF; el guardado solo escribe LF.
            if (text.IndexOf('\r') >= 0) text = text.Replace("\r\n", "\n");
            string[] parts = TextTools.Cut(text, Split);
            if (parts.Length != 4 || !parts[0].StartsWith(Mark))
            {
                result.Error = "no es una batalla guardada o está incompleta";
                return result;
            }
            // Se cargan las versiones 3 en adelante: cada campo nuevo se lee solo si el guardado lo tiene.
            int version = Number(parts[0]);
            if (version < 0)
            {
                result.Error = "la batalla se guardó con otra versión del juego";
                return result;
            }
            // La 26 la usaron dos ramas a la vez para datos distintos: no se puede saber cuál es.
            if (version == 26)
            {
                result.Error = "la batalla se guardó con otra versión del juego";
                return result;
            }
            if (version < StateCodec.OldestVersion)
            {
                result.Error = "la batalla se guardó con una versión del juego demasiado antigua";
                return result;
            }
            if (version > StateCodec.Version)
            {
                result.Error = "la batalla se guardó con una versión más nueva del juego";
                return result;
            }
            if (!parts[3].Trim().Equals("" + Hash(Signed(version, parts[1], parts[2]))))
            {
                result.Error = "el archivo está dañado";
                return result;
            }
            ScenarioResult read = Scenario.Read(parts[1]);
            if (read.Scenario == null)
            {
                result.Error = "escenario del guardado: " + read.Error;
                return result;
            }
            Simulation sim = read.Scenario.Start();
            StateCodec codec = new StateCodec(parts[2], version);
            sim.Sync(codec);
            // Desde el 18 el estado debe acabar justo ahí; los anteriores se cargan como siempre.
            if (version >= 18 && !codec.Failed() && !codec.AtEnd()) codec.Fail("guardado incompleto o dañado");
            if (codec.Failed()) result.Error = codec.Error;
            if (codec.Failed()) return result;
            result.Sim = sim;
            result.Scenario = read.Scenario;
            return result;
        }

        /// <summary>Número de versión de la cabecera; -1 si no es un número escrito como lo escribe Save.</summary>
        private static int Number(string head)
        {
            if (!head.StartsWith(Mark + " ")) return -1;
            string digits = head.Substring(Mark.Length + 1);
            if (digits.Length == 0 || digits.Length > 6 || (digits.Length > 1 && digits[0] == '0')) return -1;
            int n = 0;
            foreach (char c in digits)
            {
                if (c < '0' || c > '9') return -1;
                n = n * 10 + (c - '0');
            }
            return n;
        }

        /// <summary>Lo que cubre la huella: el estado y, desde el formato 18, también el escenario.</summary>
        private static string Signed(int version, string scenario, string body)
        {
            return version >= 18 ? scenario + Split + body : body;
        }

        private static long Hash(string text)
        {
            long h = 1469598103934665603L;
            foreach (char c in text.ToCharArray()) h = (h ^ c) * 1099511628211L;
            return h;
        }
    }
}
