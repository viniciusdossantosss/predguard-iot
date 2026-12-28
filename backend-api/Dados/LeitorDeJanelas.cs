using System.Globalization;
using BackendApi.Modelos;

namespace BackendApi.Dados;

// Le o janelas_30min.csv, o arquivo criado pelo preparar_dados.py.
public static class LeitorDeJanelas
{
    public static List<Janela> Ler(string caminho, DateTime inicio, DateTime fim)
    {
        var linhas = File.ReadAllLines(caminho);

        // A primeira linha tem os nomes das colunas
        var colunas = linhas[0].Split(',').ToList();
        var posicaoDaHora = colunas.IndexOf("timestamp");
        var posicaoDoDv = colunas.IndexOf("DV_eletric");
        var posicaoDaPressao = colunas.IndexOf("Reservoirs");
        var posicaoDoOleo = colunas.IndexOf("Oil_temperature");
        var posicaoDaCorrente = colunas.IndexOf("Motor_current");
        var posicaoDoLps = colunas.IndexOf("LPS");
        var posicaoDaTrava = colunas.IndexOf("leitura_travada");

        var janelas = new List<Janela>();
        foreach (var linha in linhas.Skip(1))
        {
            var campos = linha.Split(',');
            var dataHora = DateTime.Parse(campos[posicaoDaHora], CultureInfo.InvariantCulture);

            if (dataHora < inicio || dataHora > fim)
            {
                continue;
            }

            var janela = new Janela();
            janela.DataHora = dataHora;
            janela.DvEletric = LerNumero(campos[posicaoDoDv]);
            janela.Reservoirs = LerNumero(campos[posicaoDaPressao]);
            janela.OilTemperature = LerNumero(campos[posicaoDoOleo]);
            janela.MotorCurrent = LerNumero(campos[posicaoDaCorrente]);
            janela.Lps = LerNumero(campos[posicaoDoLps]);
            janela.LeituraTravada = LerNumero(campos[posicaoDaTrava]) == 1;
            janelas.Add(janela);
        }

        return janelas;
    }

    // InvariantCulture: no CSV o decimal usa ponto (8.96), e nao virgula
    private static double LerNumero(string texto)
    {
        return double.Parse(texto, CultureInfo.InvariantCulture);
    }
}
