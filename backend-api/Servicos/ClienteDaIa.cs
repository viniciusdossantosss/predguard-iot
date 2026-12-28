using System.Net;
using System.Text.Json;
using BackendApi.Modelos;

namespace BackendApi.Servicos;

// Conversa com o servico Python. Se ele nao responder, o supervisorio continua funcionando sem a IA.
public class ClienteDaIa
{
    private readonly HttpClient http;
    private readonly ILogger<ClienteDaIa> registro;

    public ClienteDaIa(HttpClient http, ILogger<ClienteDaIa> registro)
    {
        this.http = http;
        this.registro = registro;
    }

    // Devolve um indice para cada janela, na mesma ordem. A lista vem vazia se a IA nao respondeu
    public async Task<List<double>> CalcularIndices(List<Janela> janelas)
    {
        var pedido = new PedidoDeIndices();
        foreach (var janela in janelas)
        {
            var sensores = new SensoresDaJanela();
            sensores.DvEletric = janela.DvEletric;
            sensores.Reservoirs = janela.Reservoirs;
            sensores.OilTemperature = janela.OilTemperature;
            sensores.MotorCurrent = janela.MotorCurrent;
            pedido.Janelas.Add(sensores);
        }

        try
        {
            // Este calculo leva menos de 1 segundo. Se passar de 2, desistimos para o painel nao travar
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var resposta = await http.PostAsJsonAsync("/predict", pedido, limite.Token);
            resposta.EnsureSuccessStatusCode();

            var conteudo = await resposta.Content.ReadFromJsonAsync<RespostaDosIndices>(limite.Token);
            if (conteudo != null)
            {
                return conteudo.Indices;
            }
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or JsonException)
        {
            registro.LogWarning("O servico Python nao calculou os indices: {Erro}", erro.GetType().Name);
        }

        return [];
    }

    // Pede ao agente para investigar. O Codigo da resposta diz se deu certo
    public async Task<RespostaDoAgente> Investigar(DateTime dataHora, List<Alarme> alarmes, string observacao)
    {
        var pedido = new PedidoDeAnalise();
        pedido.DataHora = dataHora;
        pedido.Observacao = observacao;
        foreach (var alarme in alarmes)
        {
            var enviado = new AlarmeParaOAgente();
            enviado.Inicio = alarme.Inicio;
            enviado.Tipo = alarme.Tipo;
            enviado.Mensagem = alarme.Mensagem;
            pedido.Alarmes.Add(enviado);
        }

        try
        {
            var resposta = await http.PostAsJsonAsync("/analyze", pedido);

            if (resposta.StatusCode == HttpStatusCode.OK)
            {
                var conteudo = await resposta.Content.ReadFromJsonAsync<RespostaDoAgente>();
                if (conteudo != null)
                {
                    return conteudo;
                }
            }

            // 400: a trava recusou a observacao. 404: nao ha leitura confiavel nesta hora
            if (resposta.StatusCode == HttpStatusCode.BadRequest || resposta.StatusCode == HttpStatusCode.NotFound)
            {
                var motivo = await resposta.Content.ReadFromJsonAsync<ErroDoAgente>();
                if (motivo != null)
                {
                    return CriarErro((int)resposta.StatusCode, motivo.Detalhe);
                }
            }
        }
        catch (Exception erro) when (erro is HttpRequestException or TaskCanceledException or JsonException)
        {
            registro.LogWarning("O agente nao respondeu: {Erro}", erro.GetType().Name);
        }

        return CriarErro(503, "O agente não está disponível agora. O alarme continua registrado.");
    }

    private static RespostaDoAgente CriarErro(int codigo, string erro)
    {
        var resposta = new RespostaDoAgente();
        resposta.Codigo = codigo;
        resposta.Erro = erro;
        return resposta;
    }
}
