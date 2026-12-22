using System;
using System.IO;
using System.Linq;
using Frente.Core;

// Genera una partida guardada con el núcleo del commit en el que se compila y la huella esperada
// al cargarla y seguir 200 pasos. Uso: guardado <escenario> <semilla> <salida.save>
// Se ejecutó en 64fbbba (formato 16) para la prueba de compatibilidad de P1-04.
internal static class Program
{
    private static int Main(string[] args)
    {
        string path = args[0];
        string dir = Path.GetDirectoryName(Path.GetFullPath(path));
        ScenarioResult read = Scenario.Read(File.ReadAllText(path), r => File.ReadAllText(Path.Combine(dir, r)));
        if (read.Scenario == null) { Console.Error.WriteLine(read.Error); return 1; }
        Scenario scenario = read.Scenario;
        scenario.Config.Seed = long.Parse(args[1]);
        scenario.Config.HumanSide = 0;
        Simulation sim = scenario.Start();
        // Un jugador en un fusilero republicano, con una intención no trivial: anda, apunta y dispara.
        PlayerSeat seat = new PlayerSeat(7, 0);
        int id = sim.Soldiers.First(s => s.Side == 0 && s.Kind == 0).Id;
        if (!seat.Take(sim, id)) { Console.Error.WriteLine("no se pudo ocupar el soldado"); return 1; }
        Intent wanted = new Intent { MoveX = 1.0, MoveY = 0.2, LookX = 1.0, LookY = 0.1, Aim = true, Fire = true };
        for (int t = 0; t < 600; t++)
        {
            if (sim.Soldiers[id].Alive) sim.Submit(7, id, wanted);
            sim.Step();
        }
        string saved = SaveGame.Save(scenario, sim);
        File.WriteAllText(args[2], saved);
        LoadResult loaded = SaveGame.Load(saved);
        if (loaded.Error != "") { Console.Error.WriteLine(loaded.Error); return 1; }
        long atLoad = loaded.Sim.Checksum();
        for (int t = 0; t < 200; t++) loaded.Sim.Step();
        Console.WriteLine("formato=" + StateCodec.Version + " tic=" + sim.Tick + " soldado=" + id
            + " huella_al_cargar=" + atLoad + " huella_200_pasos=" + loaded.Sim.Checksum() + " bytes=" + saved.Length);
        return 0;
    }
}
