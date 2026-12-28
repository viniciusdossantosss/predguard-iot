namespace BackendApi.Modelos;

// O que o agente consultou e o rascunho que ele escreveu para um alarme.
public class Investigacao
{
    public int Id { get; set; }
    public int AlarmeId { get; set; }

    // "gemini" quando a IA escreveu, "reserva" quando ela nao estava disponivel
    public string Origem { get; set; } = "";
    public List<string> Consultas { get; set; } = [];
    public string OrdemDeServico { get; set; } = "";
    public List<string> Avisos { get; set; } = [];

    // "pendente" ate uma pessoa decidir. Depois, "aprovada" ou "recusada"
    public string Decisao { get; set; } = "pendente";
    public DateTime? DecididaEm { get; set; }
}
