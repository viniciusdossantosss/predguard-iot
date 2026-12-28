namespace BackendApi.Modelos;

// Uma janela de 30 minutos do compressor.
// Cada linha do arquivo janelas_30min.csv vira um objeto deste.
public class Janela
{
    public int Id { get; set; }

    // Hora em que a janela comeca
    public DateTime DataHora { get; set; }

    // Hora em que ela termina. E calculada, por isso nao vira coluna no banco
    public DateTime Fim
    {
        get { return DataHora.AddMinutes(30); }
    }

    // Sensores usados pelo modelo (media da janela)
    public double DvEletric { get; set; }
    public double Reservoirs { get; set; }
    public double OilTemperature { get; set; }
    public double MotorCurrent { get; set; }

    // Vale 1 quando o alarme de pressao baixa da propria maquina disparou
    public double Lps { get; set; }

    // Verdadeiro quando o sensor ficou congelado nesta janela
    public bool LeituraTravada { get; set; }

    // Verdadeiro depois que a janela aparece no painel
    public bool Lida { get; set; }

    // Fica vazio ate o servico Python calcular
    public double? IndiceSaude { get; set; }
}
