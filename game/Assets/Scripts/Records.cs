using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Frente.Game
{
    /// <summary>Una batalla terminada, tal como se guarda en el historial.</summary>
    public sealed class BattleRecord
    {
        public string When = "";
        public string Map = "";
        public string Mode = "";
        public string Side = "";
        /// <summary>Victoria, Derrota o Empate.</summary>
        public string Result = "";
        public int Kills;
        public int Deaths;
        public int Shots;
        public int Hits;
        public int Seconds;
        public int Experience;
        /// <summary>Clase con la que más tiempo se combatió.</summary>
        public string Class = "";
        /// <summary>Medallas ganadas en esta batalla, separadas por comas. Solo para mostrar.</summary>
        public string Medals = "";
    }

    /// <summary>Lo hecho con cada clase en una batalla: una casilla por clase, en el orden de Arsenal.</summary>
    public sealed class ClassTally
    {
        public readonly int[] Kills = new int[Frente.Core.Arsenal.Classes.Length];
        public readonly int[] Deaths = new int[Frente.Core.Arsenal.Classes.Length];
        public readonly int[] Shots = new int[Frente.Core.Arsenal.Classes.Length];
        public readonly int[] Hits = new int[Frente.Core.Arsenal.Classes.Length];
        public readonly int[] Seconds = new int[Frente.Core.Arsenal.Classes.Length];
    }

    /// <summary>
    /// Condecoración. Se concede por lo hecho y solo se muestra: no da armas, vida ni puntería.
    /// Los nombres son genéricos a propósito; no imitan condecoraciones reales de ninguno de los bandos.
    /// </summary>
    public sealed class Medal
    {
        public string Id;
        public string Name;
        public string Rule;

        public Medal(string id, string name, string rule)
        {
            Id = id;
            Name = name;
            Rule = rule;
        }
    }

    /// <summary>
    /// Perfil local: nombre, experiencia, rango, totales e historial.
    /// Se guarda en archivos de texto en la carpeta de datos del juego; nada sale del equipo.
    /// </summary>
    public static class Records
    {
        public static readonly string[] Ranks = { "Recluta", "Soldado", "Cabo", "Sargento", "Alférez", "Teniente", "Capitán", "Comandante" };
        private static readonly int[] RankExperience = { 0, 150, 500, 1100, 2000, 3400, 5400, 8000 };
        private const int HistoryLimit = 60;

        public static string Name = "Combatiente";
        public static int Experience;
        public static int Battles;
        public static int Wins;
        public static int Losses;
        public static int Draws;
        public static int Kills;
        public static int Deaths;
        public static int Shots;
        public static int Hits;
        public static int Seconds;
        public static readonly List<BattleRecord> History = new List<BattleRecord>();
        public static readonly string[] ClassNames = { "Fusilero", "Apoyo", "Asalto", "Sanitario", "Ingeniero", "Francotirador", "Oficial", "Armas pesadas" };

        /// <summary>Retrato de una clase; la de armas pesadas viste como el Apoyo y usa el suyo.</summary>
        public static string Portrait(int kind, int side = 0)
        {
            return "Heroes/" + ClassNames[kind == Frente.Core.Arsenal.Heavy ? 1 : kind] + (side == 1 ? "_nacional" : "");
        }

        public static readonly ClassTally Classes = new ClassTally();
        /// <summary>Medallas ganadas: identificador y fecha.</summary>
        public static readonly Dictionary<string, string> Earned = new Dictionary<string, string>();

        public static readonly Medal[] Medals =
        {
            new Medal("bautismo", "Bautismo de fuego", "Termina tu primera batalla."),
            new Medal("superviviente", "Superviviente", "Gana una batalla de 5 minutos o más sin caer."),
            new Medal("certero", "Tirador certero", "En una batalla, acierta la mitad de 20 disparos o más."),
            new Medal("cinco", "Cinco en una jornada", "Abate a 5 enemigos en una batalla."),
            new Medal("ofensiva", "Ruptura del frente", "Gana un Asalto, de un sector o de varios."),
            new Medal("tenaz", "Tenacidad", "Termina 10 batallas."),
            new Medal("veterano", "Veterano del frente", "Termina 50 batallas."),
            new Medal("cien", "Cien bajas", "Abate a 100 enemigos en total."),
            new Medal("fusilero", "Fusilero distinguido", "Abate a 50 enemigos como fusilero."),
            new Medal("apoyo", "Ametrallador distinguido", "Abate a 50 enemigos con el fusil ametrallador."),
            new Medal("asalto", "Granadero de asalto", "Abate a 50 enemigos como asalto."),
            new Medal("horas", "Diez horas de trinchera", "Pasa 10 horas en el frente.")
        };

        /// <summary>Especialidad de una clase según el tiempo y las bajas con ella. Título, sin ventajas.</summary>
        public static string Specialty(int kind)
        {
            int score = Classes.Seconds[kind] / 60 + Classes.Kills[kind] * 3;
            if (score >= 900) return "Maestro";
            if (score >= 300) return "Veterano";
            if (score >= 90) return "Experto";
            if (score >= 20) return "Instruido";
            return "Novato";
        }

        /// <summary>Clase con la que más se ha combatido, o -1 si aún no hay datos.</summary>
        public static int FavouriteClass()
        {
            int best = -1;
            for (int k = 0; k < Frente.Core.Arsenal.Classes.Length; k++) if (Classes.Seconds[k] > 0 && (best < 0 || Classes.Seconds[k] > Classes.Seconds[best])) best = k;
            return best;
        }

        private static bool Deserves(string id, BattleRecord r)
        {
            switch (id)
            {
                case "bautismo": return Battles >= 1;
                case "superviviente": return r.Result == "Victoria" && r.Deaths == 0 && r.Seconds >= 300;
                case "certero": return r.Shots >= 20 && r.Hits * 2 >= r.Shots;
                case "cinco": return r.Kills >= 5;
                case "ofensiva": return r.Result == "Victoria" && (r.Mode == "Ofensiva" || r.Mode == GameSession.SectorAssault || r.Mode == "Asalto");
                case "tenaz": return Battles >= 10;
                case "veterano": return Battles >= 50;
                case "cien": return Kills >= 100;
                case "fusilero": return Classes.Kills[0] >= 50;
                case "apoyo": return Classes.Kills[1] >= 50;
                case "asalto": return Classes.Kills[2] >= 50;
                case "horas": return Seconds >= 36000;
            }
            return false;
        }

        private static string Folder { get { return Application.persistentDataPath; } }

        public static int RankIndex()
        {
            int rank = 0;
            for (int i = 0; i < RankExperience.Length; i++)
            {
                if (Experience >= RankExperience[i]) rank = i;
            }
            return rank;
        }

        public static string Rank() { return Ranks[RankIndex()]; }

        /// <summary>Fracción recorrida hacia el siguiente rango; 1 en el último.</summary>
        public static float RankProgress()
        {
            int r = RankIndex();
            if (r >= RankExperience.Length - 1) return 1f;
            return (Experience - RankExperience[r]) / (float)(RankExperience[r + 1] - RankExperience[r]);
        }

        public static int NextRankAt()
        {
            int r = RankIndex();
            return r >= RankExperience.Length - 1 ? Experience : RankExperience[r + 1];
        }

        /// <summary>Experiencia de una batalla: participar, abatir, sobrevivir y ganar.</summary>
        public static int ExperienceFor(BattleRecord r)
        {
            int xp = 25 + r.Kills * 10 + Math.Min(60, r.Seconds / 20);
            if (r.Result == "Victoria") xp += 100;
            else if (r.Result == "Empate") xp += 40;
            return xp;
        }

        public static void Add(BattleRecord r, ClassTally byClass)
        {
            int favourite = -1;
            for (int k = 0; k < Frente.Core.Arsenal.Classes.Length; k++)
            {
                Classes.Kills[k] += byClass.Kills[k];
                Classes.Deaths[k] += byClass.Deaths[k];
                Classes.Shots[k] += byClass.Shots[k];
                Classes.Hits[k] += byClass.Hits[k];
                Classes.Seconds[k] += byClass.Seconds[k];
                if (byClass.Seconds[k] > 0 && (favourite < 0 || byClass.Seconds[k] > byClass.Seconds[favourite])) favourite = k;
            }
            r.Class = favourite < 0 ? "" : ClassNames[favourite];
            r.Experience = ExperienceFor(r);
            Battles++;
            if (r.Result == "Victoria") Wins++;
            else if (r.Result == "Derrota") Losses++;
            else Draws++;
            Kills += r.Kills;
            Deaths += r.Deaths;
            Shots += r.Shots;
            Hits += r.Hits;
            Seconds += r.Seconds;
            Experience += r.Experience;
            List<string> fresh = new List<string>();
            foreach (Medal m in Medals)
            {
                if (Earned.ContainsKey(m.Id) || !Deserves(m.Id, r)) continue;
                Earned[m.Id] = r.When;
                fresh.Add(m.Name);
            }
            r.Medals = string.Join(", ", fresh.ToArray());
            History.Insert(0, r);
            while (History.Count > HistoryLimit) History.RemoveAt(History.Count - 1);
            Save();
        }

        public static void Load()
        {
            try
            {
                string profile = Path.Combine(Folder, "perfil.txt");
                if (File.Exists(profile))
                {
                    foreach (string line in File.ReadAllLines(profile, Encoding.UTF8))
                    {
                        int cut = line.IndexOf('=');
                        if (cut <= 0) continue;
                        string key = line.Substring(0, cut);
                        string value = line.Substring(cut + 1);
                        int number;
                        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
                        switch (key)
                        {
                            case "nombre": Name = Clean(value); break;
                            case "experiencia": Experience = number; break;
                            case "batallas": Battles = number; break;
                            case "victorias": Wins = number; break;
                            case "derrotas": Losses = number; break;
                            case "empates": Draws = number; break;
                            case "abatidos": Kills = number; break;
                            case "caidas": Deaths = number; break;
                            case "disparos": Shots = number; break;
                            case "impactos": Hits = number; break;
                            case "segundos": Seconds = number; break;
                            default:
                                if (key.StartsWith("medalla_", StringComparison.Ordinal)) Earned[key.Substring(8)] = value;
                                else if (key.StartsWith("clase", StringComparison.Ordinal) && key.Length > 7 && key[6] == '_') LoadClass(key[5] - '0', key.Substring(7), number);
                                break;
                        }
                    }
                }
                History.Clear();
                string history = Path.Combine(Folder, "historial.txt");
                if (!File.Exists(history)) return;
                foreach (string line in File.ReadAllLines(history, Encoding.UTF8))
                {
                    string[] f = line.Split('\t');
                    if (f.Length < 11) continue;
                    BattleRecord r = new BattleRecord { When = f[0], Map = f[1], Mode = f[2], Side = f[3], Result = f[4] };
                    int.TryParse(f[5], out r.Kills);
                    int.TryParse(f[6], out r.Deaths);
                    int.TryParse(f[7], out r.Shots);
                    int.TryParse(f[8], out r.Hits);
                    int.TryParse(f[9], out r.Seconds);
                    int.TryParse(f[10], out r.Experience);
                    // Columnas añadidas en la alfa 0.3; los historiales antiguos no las tienen.
                    if (f.Length > 11) r.Class = f[11];
                    if (f.Length > 12) r.Medals = f[12];
                    History.Add(r);
                }
            }
            catch (IOException e)
            {
                Debug.LogWarning("No se pudo leer el perfil: " + e.Message);
            }
        }

        public static void Save()
        {
            try
            {
                StringBuilder p = new StringBuilder();
                p.Append("nombre=").Append(Clean(Name)).Append('\n');
                p.Append("experiencia=").Append(Experience).Append('\n');
                p.Append("batallas=").Append(Battles).Append('\n');
                p.Append("victorias=").Append(Wins).Append('\n');
                p.Append("derrotas=").Append(Losses).Append('\n');
                p.Append("empates=").Append(Draws).Append('\n');
                p.Append("abatidos=").Append(Kills).Append('\n');
                p.Append("caidas=").Append(Deaths).Append('\n');
                p.Append("disparos=").Append(Shots).Append('\n');
                p.Append("impactos=").Append(Hits).Append('\n');
                p.Append("segundos=").Append(Seconds).Append('\n');
                for (int k = 0; k < Frente.Core.Arsenal.Classes.Length; k++)
                {
                    p.Append("clase").Append(k).Append("_abatidos=").Append(Classes.Kills[k]).Append('\n');
                    p.Append("clase").Append(k).Append("_caidas=").Append(Classes.Deaths[k]).Append('\n');
                    p.Append("clase").Append(k).Append("_disparos=").Append(Classes.Shots[k]).Append('\n');
                    p.Append("clase").Append(k).Append("_impactos=").Append(Classes.Hits[k]).Append('\n');
                    p.Append("clase").Append(k).Append("_segundos=").Append(Classes.Seconds[k]).Append('\n');
                }
                foreach (KeyValuePair<string, string> m in Earned) p.Append("medalla_").Append(Clean(m.Key)).Append('=').Append(Clean(m.Value)).Append('\n');
                File.WriteAllText(Path.Combine(Folder, "perfil.txt"), p.ToString(), new UTF8Encoding(false));
                StringBuilder h = new StringBuilder();
                foreach (BattleRecord r in History)
                {
                    h.Append(Clean(r.When)).Append('\t').Append(Clean(r.Map)).Append('\t').Append(Clean(r.Mode)).Append('\t')
                     .Append(Clean(r.Side)).Append('\t').Append(Clean(r.Result)).Append('\t').Append(r.Kills).Append('\t')
                     .Append(r.Deaths).Append('\t').Append(r.Shots).Append('\t').Append(r.Hits).Append('\t')
                     .Append(r.Seconds).Append('\t').Append(r.Experience).Append('\t').Append(Clean(r.Class)).Append('\t')
                     .Append(Clean(r.Medals)).Append('\n');
                }
                File.WriteAllText(Path.Combine(Folder, "historial.txt"), h.ToString(), new UTF8Encoding(false));
            }
            catch (IOException e)
            {
                Debug.LogWarning("No se pudo guardar el perfil: " + e.Message);
            }
        }

        private static void LoadClass(int kind, string field, int number)
        {
            if (kind < 0 || kind >= Frente.Core.Arsenal.Classes.Length) return;
            switch (field)
            {
                case "abatidos": Classes.Kills[kind] = number; break;
                case "caidas": Classes.Deaths[kind] = number; break;
                case "disparos": Classes.Shots[kind] = number; break;
                case "impactos": Classes.Hits[kind] = number; break;
                case "segundos": Classes.Seconds[kind] = number; break;
            }
        }

        public static string Clean(string text)
        {
            if (text == null) return "";
            return text.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ').Replace('=', '-').Trim();
        }

        public static string Duration(int seconds)
        {
            if (seconds >= 3600) return seconds / 3600 + " h " + seconds % 3600 / 60 + " min";
            return seconds / 60 + " min " + seconds % 60 + " s";
        }
    }
}
