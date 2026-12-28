namespace BackendApi.Modelos;

// Tudo o que o painel precisa para se desenhar, em uma resposta so.
public class EstadoDoPainel
{
    // Leituras que ja chegaram, da mais antiga para a mais nova
    public Janela? JanelaAtual { get; set; }
    public List<Janela> Historico { get; set; } = [];
    public bool TemProximaLeitura { get; set; }

    // Do alarme mais novo para o mais antigo
    public List<Alarme> Alarmes { get; set; } = [];

    // Ultima investigacao do agente e o alarme que ele pode investigar agora
    public Investigacao? Investigacao { get; set; }
    public Alarme? AlarmeParaInvestigar { get; set; }

    // Falso quando o servico Python nao respondeu
    public bool IaDisponivel { get; set; }

    // Comeco e fim do trecho reproduzido, para o grafico
    public DateTime InicioDaReproducao { get; set; }
    public DateTime FimDaReproducao { get; set; }

    // Inicio da falha no registro da manutencao. So aparece depois que a reproducao chega nela
    public DateTime? FalhaRegistradaEm { get; set; }
}
