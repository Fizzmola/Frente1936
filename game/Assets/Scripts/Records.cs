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

        public static void Add(BattleRecord r)
        {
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
                File.WriteAllText(Path.Combine(Folder, "perfil.txt"), p.ToString(), new UTF8Encoding(false));
                StringBuilder h = new StringBuilder();
                foreach (BattleRecord r in History)
                {
                    h.Append(Clean(r.When)).Append('\t').Append(Clean(r.Map)).Append('\t').Append(Clean(r.Mode)).Append('\t')
                     .Append(Clean(r.Side)).Append('\t').Append(Clean(r.Result)).Append('\t').Append(r.Kills).Append('\t')
                     .Append(r.Deaths).Append('\t').Append(r.Shots).Append('\t').Append(r.Hits).Append('\t')
                     .Append(r.Seconds).Append('\t').Append(r.Experience).Append('\n');
                }
                File.WriteAllText(Path.Combine(Folder, "historial.txt"), h.ToString(), new UTF8Encoding(false));
            }
            catch (IOException e)
            {
                Debug.LogWarning("No se pudo guardar el perfil: " + e.Message);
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
