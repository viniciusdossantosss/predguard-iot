using BackendApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace BackendApi.Dados;

// Liga as classes do C# as tabelas do SQLite.
// Cada DbSet e uma tabela, e cada propriedade da classe e uma coluna.
public class BancoDeDados : DbContext
{
    public BancoDeDados(DbContextOptions<BancoDeDados> opcoes) : base(opcoes)
    {
    }

    public DbSet<Janela> Janelas { get; set; }
    public DbSet<Alarme> Alarmes { get; set; }
    public DbSet<Investigacao> Investigacoes { get; set; }
}
