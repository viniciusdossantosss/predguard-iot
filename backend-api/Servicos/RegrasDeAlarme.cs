using BackendApi.Modelos;

namespace BackendApi.Servicos;

// Decide quais alarmes tocam em uma janela. Nao usa banco nem rede, entao e facil de testar.
public static class RegrasDeAlarme
{
    // 50 e a linha de alarme do Indice de Saude, escolhida no notebook 02
    public const double LinhaDeAlarme = 50;

    // A partir de 95% da janela trabalhando, consideramos que nao houve descanso.
    // E uma escolha nossa: o limite oficial viria do manual da maquina
    public const double CargaContinua = 0.95;

    // 1. Regras fixas: olham so os sensores e funcionam mesmo sem a IA
    public static List<Alarme> AvaliarSensores(Janela janela)
    {
        var alarmes = new List<Alarme>();

        // Com o sensor travado, as outras regras nao sao confiaveis
        if (janela.LeituraTravada)
        {
            alarmes.Add(CriarAlarme(janela, "Sensor travado",
                "Os sensores repetiram o mesmo valor. Esta leitura não é confiável."));
            return alarmes;
        }

        if (janela.DvEletric >= CargaContinua)
        {
            alarmes.Add(CriarAlarme(janela, "Carga contínua",
                "O compressor trabalhou a leitura inteira, sem descanso."));
        }

        if (janela.Lps > 0)
        {
            alarmes.Add(CriarAlarme(janela, "Pressão baixa (LPS)",
                "O sensor de pressão baixa da própria máquina disparou."));
        }

        return alarmes;
    }

    // 2. Regra da IA: duas janelas seguidas abaixo da linha de alarme.
    // A "anterior" e a janela de 30 minutos antes. Vem vazia (null) se nao houve leitura
    public static List<Alarme> AvaliarModelo(Janela janela, Janela? anterior)
    {
        var alarmes = new List<Alarme>();
        if (anterior == null)
        {
            return alarmes;
        }

        // Sem indice calculado, a comparacao da falso e o alarme nao toca
        if (janela.IndiceSaude < LinhaDeAlarme && anterior.IndiceSaude < LinhaDeAlarme)
        {
            alarmes.Add(CriarAlarme(janela, "Modelo de IA",
                "O Índice de Saúde ficou abaixo de 50 em 2 leituras seguidas."));
        }

        return alarmes;
    }

    // O alarme so pode tocar quando a janela termina, porque antes a media ainda nao existe
    private static Alarme CriarAlarme(Janela janela, string tipo, string mensagem)
    {
        var alarme = new Alarme();
        alarme.Inicio = janela.Fim;
        alarme.Fim = janela.Fim;
        alarme.Tipo = tipo;
        alarme.Mensagem = mensagem;
        return alarme;
    }
}
