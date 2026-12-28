using System.Net;
using System.Text.Json;
using BackendApi.Dados;
using BackendApi.Modelos;
using BackendApi.Servicos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace BackendApi.Tests;

// Finge ser o servico Python: pode estar ligado ou desligado
public class IaFalsa : HttpMessageHandler
{
    public bool Ligada { get; set; } = true;
    public double Indice { get; set; } = 90;

    // Acontece no meio da investigacao. Serve para testar duas pessoas ao mesmo tempo
    public Func<Task> DuranteAInvestigacao { get; set; } = () => Task.CompletedTask;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage pedido, CancellationToken parar)
    {
        if (!Ligada)
        {
            throw new HttpRequestException("desligada");
        }

        if (pedido.RequestUri!.AbsolutePath == "/analyze")
        {
            await DuranteAInvestigacao();
            return CriarResposta(new { origem = "reserva", consultas = new[] { "Consultou" }, ordem_de_servico = "Rascunho" });
        }

        // Devolve o mesmo indice para todas as janelas recebidas
        var texto = await pedido.Content!.ReadAsStringAsync(parar);
        var quantidade = JsonDocument.Parse(texto).RootElement.GetProperty("janelas").GetArrayLength();
        return CriarResposta(new { indices = Enumerable.Repeat(Indice, quantidade) });
    }

    private static HttpResponseMessage CriarResposta(object conteudo)
    {
        var resposta = new HttpResponseMessage(HttpStatusCode.OK);
        resposta.Content = new StringContent(JsonSerializer.Serialize(conteudo));
        return resposta;
    }
}

// Usa as leituras de verdade e um banco que existe so na memoria
public class SupervisorioTests : IDisposable
{
    private readonly SqliteConnection conexao = new SqliteConnection("Data Source=:memory:");
    private readonly BancoDeDados banco;
    private readonly IaFalsa ia = new IaFalsa();
    private readonly Supervisorio supervisorio;

    public SupervisorioTests()
    {
        conexao.Open();
        var opcoes = new DbContextOptionsBuilder<BancoDeDados>().UseSqlite(conexao).Options;
        banco = new BancoDeDados(opcoes);
        banco.Database.EnsureCreated();

        var http = new HttpClient(ia);
        http.BaseAddress = new Uri("http://ia-falsa");
        var cliente = new ClienteDaIa(http, NullLogger<ClienteDaIa>.Instance);

        var csv = Path.Combine(AppContext.BaseDirectory, "../../../../ai-service/data/janelas_30min.csv");
        var valores = new Dictionary<string, string?>();
        valores["JANELAS_CSV"] = csv;
        var configuracao = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();

        supervisorio = new Supervisorio(banco, cliente, configuracao);
        supervisorio.Reiniciar().Wait();
    }

    public void Dispose()
    {
        banco.Dispose();
        conexao.Dispose();
    }

    private async Task<EstadoDoPainel> AvancarAte(int hora, int minuto)
    {
        var alvo = new DateTime(2020, 7, 15, hora, minuto, 0);
        var estado = await supervisorio.LerEstado();
        while (estado.JanelaAtual!.DataHora < alvo)
        {
            await supervisorio.Avancar();
            estado = await supervisorio.LerEstado();
        }

        return estado;
    }

    [Fact]
    public async Task Comeca_no_dia_15_as_11h_sem_alarmes()
    {
        var estado = await supervisorio.LerEstado();

        Assert.Equal(new DateTime(2020, 7, 15, 11, 0, 0), estado.JanelaAtual!.DataHora);
        Assert.Equal(28, estado.Historico.Count);
        Assert.Empty(estado.Alarmes);
        Assert.True(estado.IaDisponivel);

        // As leituras que ja chegam prontas tambem nao tocariam nenhum alarme fixo
        foreach (var janela in estado.Historico)
        {
            Assert.Empty(RegrasDeAlarme.AvaliarSensores(janela));
        }
    }

    [Fact]
    public async Task Alarme_que_continua_nao_vira_outro_alarme()
    {
        await supervisorio.LerEstado();
        ia.Indice = 40;
        var estado = await AvancarAte(13, 0);

        // Leituras das 11:30 as 13:00 abaixo de 50: a segunda termina as 12:30 e a ultima as 13:30
        Assert.Single(estado.Alarmes);
        Assert.Equal(new DateTime(2020, 7, 15, 12, 30, 0), estado.Alarmes[0].Inicio);
        Assert.Equal(new DateTime(2020, 7, 15, 13, 30, 0), estado.Alarmes[0].Fim);
    }

    [Fact]
    public async Task Sem_a_IA_os_alarmes_fixos_continuam()
    {
        ia.Ligada = false;
        var estado = await AvancarAte(14, 30);

        Assert.False(estado.IaDisponivel);
        Assert.Null(estado.JanelaAtual!.IndiceSaude);
        Assert.Single(estado.Alarmes);
        Assert.Equal("Carga contínua", estado.Alarmes[0].Tipo);
    }

    [Fact]
    public async Task Quando_a_IA_volta_completa_o_que_faltou()
    {
        await supervisorio.LerEstado();
        ia.Ligada = false;
        await AvancarAte(13, 0);

        ia.Ligada = true;
        ia.Indice = 40;
        var estado = await supervisorio.LerEstado();

        Assert.True(estado.IaDisponivel);
        Assert.Equal(40, estado.JanelaAtual!.IndiceSaude);
        Assert.Single(estado.Alarmes);
        Assert.Equal("Modelo de IA", estado.Alarmes[0].Tipo);
    }

    [Fact]
    public async Task Falha_registrada_so_aparece_depois_que_chega()
    {
        var antes = await AvancarAte(14, 0);
        Assert.Null(antes.FalhaRegistradaEm);

        var depois = await AvancarAte(14, 30);
        Assert.Equal(new DateTime(2020, 7, 15, 14, 30, 0), depois.FalhaRegistradaEm);
    }

    [Fact]
    public async Task Pessoa_reconhece_investiga_e_decide()
    {
        await supervisorio.LerEstado();
        ia.Indice = 40;
        var estado = await AvancarAte(12, 0);
        var alarme = estado.AlarmeParaInvestigar!;

        Assert.True(await supervisorio.Reconhecer(alarme.Id));
        await supervisorio.Investigar(alarme.Id, "");

        // Com um rascunho esperando decisao, nao da para pedir outro
        estado = await supervisorio.LerEstado();
        Assert.True(estado.Alarmes[0].Reconhecido);
        Assert.Equal("pendente", estado.Investigacao!.Decisao);
        Assert.Null(estado.AlarmeParaInvestigar);

        // Depois de aprovado, a decisao nao muda mais
        await supervisorio.Decidir(estado.Investigacao.Id, true);
        await supervisorio.Decidir(estado.Investigacao.Id, false);
        estado = await supervisorio.LerEstado();
        Assert.Equal("aprovada", estado.Investigacao!.Decisao);
        Assert.Null(estado.AlarmeParaInvestigar);
    }

    [Fact]
    public async Task Recusar_permite_pedir_outra_investigacao()
    {
        await supervisorio.LerEstado();
        ia.Indice = 40;
        var estado = await AvancarAte(12, 0);
        await supervisorio.Investigar(estado.Alarmes[0].Id, "");

        estado = await supervisorio.LerEstado();
        await supervisorio.Decidir(estado.Investigacao!.Id, false);

        estado = await supervisorio.LerEstado();
        Assert.Equal("recusada", estado.Investigacao!.Decisao);
        Assert.NotNull(estado.AlarmeParaInvestigar);
    }

    [Fact]
    public async Task Recomecar_durante_a_investigacao_descarta_o_rascunho()
    {
        await supervisorio.LerEstado();
        ia.Indice = 40;
        var estado = await AvancarAte(12, 0);

        ia.DuranteAInvestigacao = supervisorio.Reiniciar;
        var resposta = await supervisorio.Investigar(estado.Alarmes[0].Id, "");
        Assert.Equal(404, resposta.Codigo);

        estado = await supervisorio.LerEstado();
        Assert.Null(estado.Investigacao);
    }

    [Fact]
    public async Task Id_que_nao_existe_nao_quebra()
    {
        Assert.False(await supervisorio.Reconhecer(999));
        Assert.False(await supervisorio.Decidir(999, true));

        var resposta = await supervisorio.Investigar(999, "");
        Assert.Equal(404, resposta.Codigo);
    }

    [Fact]
    public async Task Chega_ao_fim_e_consegue_recomecar()
    {
        for (var vez = 0; vez < 50; vez++)
        {
            await supervisorio.Avancar();
        }

        var fim = await supervisorio.LerEstado();
        Assert.False(fim.TemProximaLeitura);
        Assert.Equal(new DateTime(2020, 7, 16, 6, 0, 0), fim.JanelaAtual!.DataHora);

        await supervisorio.Reiniciar();
        var comeco = await supervisorio.LerEstado();
        Assert.Equal(28, comeco.Historico.Count);
        Assert.Empty(comeco.Alarmes);
    }
}
