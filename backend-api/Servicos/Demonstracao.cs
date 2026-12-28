namespace BackendApi.Servicos;

// O trecho do historico real que o painel reproduz: a falha 4, de 15/07/2020.
public static class Demonstracao
{
    // As leituras voltaram as 21:28, depois de 14 horas sem registro. Na volta, o LPS tocou por
    // 49 segundos, enquanto a pressao subia. O trecho comeca depois disso
    public static readonly DateTime Inicio = new DateTime(2020, 7, 14, 21, 30, 0);
    public static readonly DateTime Fim = new DateTime(2020, 7, 16, 6, 0, 0);

    // As janelas ate aqui ja aparecem quando o painel abre
    public static readonly DateTime JaLidasAte = new DateTime(2020, 7, 15, 11, 0, 0);

    // Inicio da falha no registro da manutencao
    public static readonly DateTime FalhaRegistrada = new DateTime(2020, 7, 15, 14, 30, 0);
}
