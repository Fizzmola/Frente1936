using System;
using System.IO;

namespace Frente.Core
{
    /// <summary>
    /// P6-06: escribe y lee el archivo del guardado sin dejar nunca un instante sin una batalla válida en disco.
    /// Primero se escribe <c>ruta.nuevo</c> y después se cambia por el anterior en una sola operación.
    /// Si el juego se cerró antes del cambio y falta el principal, la lectura recupera el <c>.nuevo</c> válido.
    /// </summary>
    public static class SaveFile
    {
        public const string Pending = ".nuevo";

        public static void Write(string path, string text)
        {
            string pending = path + Pending;
            File.WriteAllText(pending, text);
            // Replace cambia el contenido de una vez; sin destino, Move ya es una sola operación.
            if (File.Exists(path)) File.Replace(pending, path, null);
            else File.Move(pending, path);
        }

        /// <summary>Hay algo que cargar: el principal o un <c>.nuevo</c> que quedó sin renombrar.</summary>
        public static bool Exists(string path)
        {
            return File.Exists(path) || File.Exists(path + Pending);
        }

        /// <summary>
        /// Texto del guardado, o null si no hay. Sin principal, se usa el <c>.nuevo</c> solo si
        /// <paramref name="valid"/> lo acepta, y entonces pasa a ser el principal.
        /// </summary>
        public static string Read(string path, Func<string, bool> valid)
        {
            if (File.Exists(path)) return File.ReadAllText(path);
            string pending = path + Pending;
            if (!File.Exists(pending)) return null;
            string text = File.ReadAllText(pending);
            if (!valid(text)) return null;
            File.Move(pending, path);
            return text;
        }

        /// <summary>
        /// Primera línea del archivo: el bando del jugador y, tras una barra, sus cifras personales de la batalla. Los
        /// guardados anteriores solo llevan el bando y se siguen cargando.
        /// </summary>
        public static string Header(int side, int[] personal)
        {
            string line = side.ToString();
            if (personal != null && personal.Length > 0) line += "|" + string.Join(",", personal);
            return line + "\n";
        }

        /// <summary>
        /// Separa la primera línea del guardado. Las cifras personales vuelven vacías si no están o no se entienden:
        /// perderlas no debe impedir cargar la batalla.
        /// </summary>
        public static bool Split(string text, out int side, out int[] personal, out string battle)
        {
            side = -1;
            personal = new int[0];
            battle = "";
            int cut = text == null ? -1 : text.IndexOf('\n');
            if (cut < 0) return false;
            string[] parts = text.Substring(0, cut).Trim().Split('|');
            if (!int.TryParse(parts[0], out side) || side < -1 || side > 1) return false;
            battle = text.Substring(cut + 1);
            if (parts.Length != 2) return true;
            string[] figures = parts[1].Split(',');
            int[] values = new int[figures.Length];
            for (int i = 0; i < figures.Length; i++)
                if (!int.TryParse(figures[i], out values[i]) || values[i] < 0) return true;
            personal = values;
            return true;
        }

        /// <summary>
        /// Formato del archivo del juego: la línea de <see cref="Header"/> y después el guardado.
        /// Sirve para decidir si un <c>.nuevo</c> que quedó a medias se puede recuperar.
        /// </summary>
        public static bool Playable(string text)
        {
            int side;
            int[] personal;
            string battle;
            return Split(text, out side, out personal, out battle) && SaveGame.Load(battle).Sim != null;
        }
    }
}
