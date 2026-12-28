using BackendApi.Dados;
using BackendApi.Modelos;
using BackendApi.Servicos;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Ler as variaveis de ambiente. O valor depois do ?? e usado quando a variavel nao existe.
// No Windows, "localhost" perde 2 segundos tentando outro endereco antes. Por isso o 127.0.0.1
var caminhoDoBanco = builder.Configuration["SQLITE_PATH"] ?? "predguard.db";
var enderecoDaIa = builder.Configuration["AI_SERVICE_URL"] ?? "http://127.0.0.1:8000";
var enderecoDoPainel = builder.Configuration["FRONTEND_URL"] ?? "http://localhost:4200";


// 2. Banco de dados SQLite: um arquivo so, sem servidor
builder.Services.AddDbContext<BancoDeDados>(opcoes =>
{
    opcoes.UseSqlite("Data Source=" + caminhoDoBanco);
});


// 3. Cliente HTTP que chama o servico Python. O agente pode demorar, por isso 60 segundos
builder.Services.AddHttpClient<ClienteDaIa>(cliente =>
{
    cliente.BaseAddress = new Uri(enderecoDaIa);
    cliente.Timeout = TimeSpan.FromSeconds(60);
});
builder.Services.AddScoped<Supervisorio>();


// 4. CORS: no navegador, so o painel pode chamar esta API
builder.Services.AddCors(opcoes =>
{
    opcoes.AddDefaultPolicy(regra =>
    {
        regra.WithOrigins(enderecoDoPainel);
        regra.AllowAnyHeader();
        regra.AllowAnyMethod();
    });
});


// 5. No maximo 5 investigacoes por minuto, para ninguem gastar a cota gratuita do Gemini
builder.Services.AddRateLimiter(opcoes =>
{
    opcoes.RejectionStatusCode = 429;
    opcoes.AddFixedWindowLimiter("agente", limite =>
    {
        limite.PermitLimit = 5;
        limite.Window = TimeSpan.FromMinutes(1);
    });
});

var app = builder.Build();
app.UseCors();
app.UseRateLimiter();


// 6. Na primeira vez, criar as tabelas e carregar as leituras.
// Depois disso, os alarmes e as decisoes continuam guardados mesmo se o servidor reiniciar
using (var escopo = app.Services.CreateScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<BancoDeDados>();
    banco.Database.EnsureCreated();

    var bancoVazio = !banco.Janelas.Any();
    if (bancoVazio)
    {
        var supervisorio = escopo.ServiceProvider.GetRequiredService<Supervisorio>();
        await supervisorio.Reiniciar();
    }
}


// 7. Verificacao: a API esta no ar e o banco responde?
app.MapGet("/health", async (BancoDeDados banco) =>
{
    var bancoRespondeu = await banco.Database.CanConnectAsync();
    if (bancoRespondeu)
    {
        return Results.Ok(new { status = "ok" });
    }

    return Results.Json(new { status = "sem banco" }, statusCode: 503);
});


// 8. Rotas do painel. Todas devolvem o estado completo, ja atualizado
app.MapGet("/painel", async (Supervisorio supervisorio) =>
{
    return Results.Ok(await supervisorio.LerEstado());
});

app.MapPost("/leituras/avancar", async (Supervisorio supervisorio) =>
{
    await supervisorio.Avancar();
    return Results.Ok(await supervisorio.LerEstado());
});

app.MapPost("/demonstracao/reiniciar", async (Supervisorio supervisorio) =>
{
    await supervisorio.Reiniciar();
    return Results.Ok(await supervisorio.LerEstado());
});

app.MapPost("/alarmes/{id}/reconhecer", async (int id, Supervisorio supervisorio) =>
{
    var encontrado = await supervisorio.Reconhecer(id);
    if (!encontrado)
    {
        return Results.NotFound(new { erro = "Alarme não encontrado." });
    }

    return Results.Ok(await supervisorio.LerEstado());
});

app.MapPost("/alarmes/{id}/investigar", async (int id, PedidoDeInvestigacao pedido, Supervisorio supervisorio) =>
{
    if (pedido.Observacao.Length > 500)
    {
        return Results.BadRequest(new { erro = "A observação pode ter no máximo 500 letras." });
    }

    var resposta = await supervisorio.Investigar(id, pedido.Observacao);
    if (resposta.Codigo != 200)
    {
        return Results.Json(new { erro = resposta.Erro }, statusCode: resposta.Codigo);
    }

    return Results.Ok(await supervisorio.LerEstado());
}).RequireRateLimiting("agente");

app.MapPost("/investigacoes/{id}/decidir", async (int id, PedidoDeDecisao pedido, Supervisorio supervisorio) =>
{
    var encontrada = await supervisorio.Decidir(id, pedido.Aprovada);
    if (!encontrada)
    {
        return Results.NotFound(new { erro = "Rascunho não encontrado." });
    }

    return Results.Ok(await supervisorio.LerEstado());
});

app.Run();
