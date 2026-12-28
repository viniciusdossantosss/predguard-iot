using BackendApi.Modelos;
using BackendApi.Servicos;

namespace BackendApi.Tests;

public class RegrasDeAlarmeTests
{
    // Uma janela com o funcionamento normal de fevereiro
    private static Janela CriarJanela(double? indice)
    {
        var janela = new Janela();
        janela.DataHora = new DateTime(2020, 7, 15, 13, 0, 0);
        janela.DvEletric = 0.06;
        janela.IndiceSaude = indice;
        return janela;
    }

    [Theory]
    [InlineData(47.1, 46.5, 1)]
    [InlineData(47.1, 51.0, 0)]
    [InlineData(50.0, 46.5, 0)]
    [InlineData(null, 46.5, 0)]
    [InlineData(47.1, null, 0)]
    public void Modelo_so_toca_com_duas_janelas_abaixo_de_50(double? atual, double? anterior, int esperado)
    {
        var alarmes = RegrasDeAlarme.AvaliarModelo(CriarJanela(atual), CriarJanela(anterior));
        Assert.Equal(esperado, alarmes.Count);
    }

    [Fact]
    public void Modelo_nao_toca_se_faltou_a_leitura_anterior()
    {
        Assert.Empty(RegrasDeAlarme.AvaliarModelo(CriarJanela(10), null));
    }

    [Fact]
    public void Alarme_toca_quando_a_janela_termina()
    {
        var alarmes = RegrasDeAlarme.AvaliarModelo(CriarJanela(40), CriarJanela(40));
        Assert.Equal(new DateTime(2020, 7, 15, 13, 30, 0), alarmes[0].Inicio);
    }

    [Fact]
    public void Funcionamento_normal_nao_toca_alarme_fixo()
    {
        Assert.Empty(RegrasDeAlarme.AvaliarSensores(CriarJanela(95)));
    }

    [Fact]
    public void Carga_continua_e_pressao_baixa_podem_tocar_juntas()
    {
        var janela = CriarJanela(null);
        janela.DvEletric = 1.0;
        janela.Lps = 0.02;

        var alarmes = RegrasDeAlarme.AvaliarSensores(janela);
        Assert.Equal(2, alarmes.Count);
        Assert.Equal("Carga contínua", alarmes[0].Tipo);
        Assert.Equal("Pressão baixa (LPS)", alarmes[1].Tipo);
    }

    [Fact]
    public void Sensor_travado_cala_os_outros_alarmes()
    {
        var janela = CriarJanela(null);
        janela.DvEletric = 1.0;
        janela.Lps = 1;
        janela.LeituraTravada = true;

        var alarmes = RegrasDeAlarme.AvaliarSensores(janela);
        Assert.Single(alarmes);
        Assert.Equal("Sensor travado", alarmes[0].Tipo);
    }
}
