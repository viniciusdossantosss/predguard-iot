namespace BackendApi.Modelos;

// Um aviso que precisa ser reconhecido por uma pessoa.
public class Alarme
{
    public int Id { get; set; }

    // Hora em que o alarme tocou e ate quando a situacao continuou
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }

    public string Tipo { get; set; } = "";
    public string Mensagem { get; set; } = "";

    // Guarda so a hora do reconhecimento, sem nome nem outro dado pessoal (LGPD)
    public bool Reconhecido { get; set; }
    public DateTime? ReconhecidoEm { get; set; }
}
