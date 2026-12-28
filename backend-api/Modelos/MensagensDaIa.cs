using System.Text.Json.Serialization;

namespace BackendApi.Modelos;

// O que o C# e o servico Python enviam um para o outro.
// O JsonPropertyName diz o nome que o campo tem do lado do Python.

// 1. Rota /predict: calcula o Indice de Saude
public class PedidoDeIndices
{
    [JsonPropertyName("janelas")]
    public List<SensoresDaJanela> Janelas { get; set; } = [];
}

public class SensoresDaJanela
{
    [JsonPropertyName("DV_eletric")]
    public double DvEletric { get; set; }

    [JsonPropertyName("Reservoirs")]
    public double Reservoirs { get; set; }

    [JsonPropertyName("Oil_temperature")]
    public double OilTemperature { get; set; }

    [JsonPropertyName("Motor_current")]
    public double MotorCurrent { get; set; }
}

public class RespostaDosIndices
{
    [JsonPropertyName("indices")]
    public List<double> Indices { get; set; } = [];
}

// 2. Rota /analyze: o agente investiga um alarme
public class PedidoDeAnalise
{
    [JsonPropertyName("data_hora")]
    public DateTime DataHora { get; set; }

    [JsonPropertyName("alarmes")]
    public List<AlarmeParaOAgente> Alarmes { get; set; } = [];

    [JsonPropertyName("observacao")]
    public string Observacao { get; set; } = "";
}

public class AlarmeParaOAgente
{
    [JsonPropertyName("inicio")]
    public DateTime Inicio { get; set; }

    [JsonPropertyName("tipo")]
    public string Tipo { get; set; } = "";

    [JsonPropertyName("mensagem")]
    public string Mensagem { get; set; } = "";
}

public class RespostaDoAgente
{
    [JsonPropertyName("origem")]
    public string Origem { get; set; } = "";

    [JsonPropertyName("consultas")]
    public List<string> Consultas { get; set; } = [];

    [JsonPropertyName("ordem_de_servico")]
    public string OrdemDeServico { get; set; } = "";

    [JsonPropertyName("avisos")]
    public List<string> Avisos { get; set; } = [];

    // Preenchidos pelo C#. 200 quer dizer que deu certo. Nos outros casos, o Erro explica o motivo
    [JsonIgnore]
    public int Codigo { get; set; } = 200;

    [JsonIgnore]
    public string Erro { get; set; } = "";
}

public class ErroDoAgente
{
    [JsonPropertyName("detail")]
    public string Detalhe { get; set; } = "";
}
