using System.Reflection;
using SimuladorSO.Testes;

// Roda todos os métodos públicos estáticos da classe Testes.
foreach (var metodo in typeof(Testes).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
{
    Teste.Atual = metodo.Name;
    int antes = Teste.Falhas;
    try { metodo.Invoke(null, null); }
    catch (Exception e)
    {
        Teste.Falhas++;
        Console.WriteLine($"  ERRO [{metodo.Name}] {(e.InnerException ?? e).Message}");
    }
    Console.WriteLine($"{(Teste.Falhas == antes ? "ok    " : "FALHOU")} {metodo.Name}");
}

Console.WriteLine($"\n{Teste.Verificacoes} verificações, {Teste.Falhas} falhas");
return Teste.Falhas == 0 ? 0 : 1;
