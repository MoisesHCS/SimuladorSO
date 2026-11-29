namespace SimuladorSO;

public static class Util
{
    /// <summary>Acha um arquivo pelo caminho dado ou subindo as pastas (útil ao rodar pelo Visual Studio).</summary>
    public static string? Localizar(string caminho)
    {
        if (File.Exists(caminho)) return caminho;
        foreach (var inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var dir = new DirectoryInfo(inicio);
            while (dir != null)
            {
                string candidato = Path.Combine(dir.FullName, caminho);
                if (File.Exists(candidato)) return candidato;
                dir = dir.Parent;
            }
        }
        return null;
    }

    public static Simulador Simular(Config cfg, Action<string>? aoRegistrar = null)
    {
        string? arquivo = Localizar(cfg.Carga) ?? throw new FileNotFoundException($"Carga não encontrada: {cfg.Carga}");
        var sim = new Simulador(cfg, Carga.LerArquivo(arquivo)) { AoRegistrar = aoRegistrar };
        sim.Executar();
        return sim;
    }
}
