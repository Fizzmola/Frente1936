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
        /// Formato del archivo del juego: una línea con el bando del jugador (-1, 0 o 1) y después el guardado.
        /// Sirve para decidir si un <c>.nuevo</c> que quedó a medias se puede recuperar.
        /// </summary>
        public static bool Playable(string text)
        {
            int cut = text.IndexOf('\n');
            int side;
            if (cut < 0 || !int.TryParse(text.Substring(0, cut).Trim(), out side) || side < -1 || side > 1) return false;
            return SaveGame.Load(text.Substring(cut + 1)).Sim != null;
        }
    }
}
