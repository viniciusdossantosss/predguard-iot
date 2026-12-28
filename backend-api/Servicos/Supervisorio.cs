using BackendApi.Dados;
using BackendApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace BackendApi.Servicos;

// Faz o papel do sistema supervisorio: recebe as leituras, registra os alarmes e guarda as decisoes.
public class Supervisorio
{
    // Uma mudanca por vez: dois cliques juntos nao podem pular leitura nem repetir alarme
    private static readonly SemaphoreSlim Vez = new SemaphoreSlim(1, 1);

    private readonly BancoDeDados banco;
    private readonly ClienteDaIa ia;
    private readonly string caminhoDoCsv;

    public Supervisorio(BancoDeDados banco, ClienteDaIa ia, IConfiguration configuracao)
    {
        this.banco = banco;
        this.ia = ia;
        caminhoDoCsv = configuracao["JANELAS_CSV"] ?? "../ai-service/data/janelas_30min.csv";
    }

    // 1. Apaga tudo e volta a demonstracao para o comeco
    public async Task Reiniciar()
    {
        await Vez.WaitAsync();
        try
        {
            await banco.Investigacoes.ExecuteDeleteAsync();
            await banco.Alarmes.ExecuteDeleteAsync();
            await banco.Janelas.ExecuteDeleteAsync();

            var janelas = LeitorDeJanelas.Ler(caminhoDoCsv, Demonstracao.Inicio, Demonstracao.Fim);
            foreach (var janela in janelas)
            {
                janela.Lida = janela.DataHora <= Demonstracao.JaLidasAte;
            }

            banco.Janelas.AddRange(janelas);
            await banco.SaveChangesAsync();
        }
        finally
        {
            Vez.Release();
        }
    }

    // 2. Recebe a proxima leitura e toca os alarmes fixos, que nao dependem da IA
    public async Task Avancar()
    {
        await Vez.WaitAsync();
        try
        {
            var proxima = await banco.Janelas
                .Where(janela => !janela.Lida)
                .OrderBy(janela => janela.DataHora)
                .FirstOrDefaultAsync();

            if (proxima != null)
            {
                proxima.Lida = true;
                await RegistrarAlarmes(proxima, RegrasDeAlarme.AvaliarSensores(proxima));
                await banco.SaveChangesAsync();
            }
        }
        finally
        {
            Vez.Release();
        }
    }

    // 3. Pede a IA os indices que faltam e toca o alarme do modelo.
    // Se a IA estava fora do ar, as leituras atrasadas sao completadas aqui quando ela voltar
    public async Task CompletarIndices()
    {
        await Vez.WaitAsync();
        try
        {
            var janelas = await BuscarJanelasSemIndice().OrderBy(janela => janela.DataHora).ToListAsync();
            if (janelas.Count == 0)
            {
                return;
            }

            var indices = await ia.CalcularIndices(janelas);
            if (indices.Count != janelas.Count)
            {
                return;
            }

            for (var posicao = 0; posicao < janelas.Count; posicao++)
            {
                var janela = janelas[posicao];
                janela.IndiceSaude = indices[posicao];

                var horaDaAnterior = janela.DataHora.AddMinutes(-30);
                var anterior = await banco.Janelas.FirstOrDefaultAsync(outra => outra.DataHora == horaDaAnterior);
                await RegistrarAlarmes(janela, RegrasDeAlarme.AvaliarModelo(janela, anterior));
                await banco.SaveChangesAsync();
            }
        }
        finally
        {
            Vez.Release();
        }
    }

    // 4. Junta tudo o que o painel mostra
    public async Task<EstadoDoPainel> LerEstado()
    {
        await CompletarIndices();

        var estado = new EstadoDoPainel();
        estado.InicioDaReproducao = Demonstracao.Inicio;
        estado.FimDaReproducao = Demonstracao.Fim.AddMinutes(30);

        estado.Historico = await banco.Janelas
            .Where(janela => janela.Lida)
            .OrderBy(janela => janela.DataHora)
            .ToListAsync();
        estado.JanelaAtual = estado.Historico.LastOrDefault();
        estado.TemProximaLeitura = await banco.Janelas.AnyAsync(janela => !janela.Lida);

        // Se alguma leitura confiavel ficou sem indice, a IA nao respondeu
        var faltaIndice = await BuscarJanelasSemIndice().AnyAsync();
        estado.IaDisponivel = !faltaIndice;

        estado.Alarmes = await banco.Alarmes
            .OrderByDescending(alarme => alarme.Inicio)
            .ThenByDescending(alarme => alarme.Id)
            .ToListAsync();
        estado.Investigacao = await banco.Investigacoes
            .OrderByDescending(investigacao => investigacao.Id)
            .FirstOrDefaultAsync();
        estado.AlarmeParaInvestigar = EscolherAlarmeParaInvestigar(estado);

        if (estado.JanelaAtual != null && estado.JanelaAtual.DataHora >= Demonstracao.FalhaRegistrada)
        {
            estado.FalhaRegistradaEm = Demonstracao.FalhaRegistrada;
        }

        return estado;
    }

    // 5. Uma pessoa viu o alarme. Devolve falso se ele nao existe
    public async Task<bool> Reconhecer(int id)
    {
        var alarme = await banco.Alarmes.FindAsync(id);
        if (alarme == null)
        {
            return false;
        }

        if (!alarme.Reconhecido)
        {
            alarme.Reconhecido = true;
            alarme.ReconhecidoEm = await LerHoraDaReproducao();
            await banco.SaveChangesAsync();
        }

        return true;
    }

    // 6. O agente investiga um alarme com os dados que existem ate agora
    public async Task<RespostaDoAgente> Investigar(int alarmeId, string observacao)
    {
        var alarme = await banco.Alarmes.FindAsync(alarmeId);
        var atual = await BuscarJanelaAtual();
        if (alarme == null || atual == null)
        {
            var erro = new RespostaDoAgente();
            erro.Codigo = 404;
            erro.Erro = "Alarme não encontrado.";
            return erro;
        }

        var alarmes = await banco.Alarmes.OrderBy(item => item.Inicio).ToListAsync();
        var resposta = await ia.Investigar(atual.DataHora, alarmes, observacao);

        // Todos veem a mesma demonstracao: alguem pode ter recomecado enquanto o agente trabalhava
        var alarmeAindaExiste = await banco.Alarmes.AnyAsync(item => item.Id == alarmeId);
        if (!alarmeAindaExiste)
        {
            resposta.Codigo = 404;
            resposta.Erro = "A demonstração recomeçou durante a investigação. Este alarme não existe mais.";
        }

        // A observacao do operador nao e guardada (LGPD)
        if (resposta.Codigo == 200)
        {
            var investigacao = new Investigacao();
            investigacao.AlarmeId = alarmeId;
            investigacao.Origem = resposta.Origem;
            investigacao.Consultas = resposta.Consultas;
            investigacao.OrdemDeServico = resposta.OrdemDeServico;
            investigacao.Avisos = resposta.Avisos;
            banco.Investigacoes.Add(investigacao);
            await banco.SaveChangesAsync();
        }

        return resposta;
    }

    // 7. Uma pessoa aprova ou recusa o rascunho. A decisao nao pode ser trocada depois
    public async Task<bool> Decidir(int investigacaoId, bool aprovada)
    {
        var investigacao = await banco.Investigacoes.FindAsync(investigacaoId);
        if (investigacao == null)
        {
            return false;
        }

        if (investigacao.Decisao == "pendente")
        {
            if (aprovada)
            {
                investigacao.Decisao = "aprovada";
            }
            else
            {
                investigacao.Decisao = "recusada";
            }

            investigacao.DecididaEm = await LerHoraDaReproducao();
            await banco.SaveChangesAsync();
        }

        return true;
    }

    // Se o mesmo alarme ja tocava na janela anterior, ele continua em vez de virar outro
    private async Task RegistrarAlarmes(Janela janela, List<Alarme> novos)
    {
        foreach (var novo in novos)
        {
            var aberto = await banco.Alarmes.FirstOrDefaultAsync(
                alarme => alarme.Tipo == novo.Tipo && alarme.Fim == janela.DataHora);

            if (aberto != null)
            {
                aberto.Fim = novo.Fim;
            }
            else
            {
                banco.Alarmes.Add(novo);
            }
        }
    }

    // O alarme mais novo, a menos que o rascunho dele ainda espere uma decisao ou ja tenha sido aprovado
    private static Alarme? EscolherAlarmeParaInvestigar(EstadoDoPainel estado)
    {
        var maisNovo = estado.Alarmes.FirstOrDefault();
        var investigacao = estado.Investigacao;
        if (maisNovo == null || investigacao == null)
        {
            return maisNovo;
        }

        if (investigacao.Decisao == "pendente")
        {
            return null;
        }

        if (investigacao.Decisao == "aprovada" && investigacao.AlarmeId == maisNovo.Id)
        {
            return null;
        }

        return maisNovo;
    }

    private async Task<Janela?> BuscarJanelaAtual()
    {
        return await banco.Janelas
            .Where(janela => janela.Lida)
            .OrderByDescending(janela => janela.DataHora)
            .FirstOrDefaultAsync();
    }

    private IQueryable<Janela> BuscarJanelasSemIndice()
    {
        return banco.Janelas.Where(janela => janela.Lida && !janela.LeituraTravada && janela.IndiceSaude == null);
    }

    // A hora "de agora" na demonstracao e o fim da ultima leitura
    private async Task<DateTime?> LerHoraDaReproducao()
    {
        var atual = await BuscarJanelaAtual();
        if (atual == null)
        {
            return null;
        }

        return atual.Fim;
    }
}
