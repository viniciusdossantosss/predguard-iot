import ferramentas
from saude import calcular_saude, linha_alarme, modelo, sensores_modelo


def test_normal_fica_alto_e_falha_fica_abaixo_de_50():
    fevereiro = ferramentas.pegar_periodo("2020-02-01", "2020-02-29 23:59")
    falha_1 = ferramentas.pegar_periodo("2020-04-18 00:30", "2020-04-18 23:59")

    assert calcular_saude(fevereiro).mean() > 90
    assert calcular_saude(falha_1).max() < 50


def test_mesma_decisao_do_notebook():
    # Abaixo de 50 no indice tem que ser igual a abaixo de -0,70 na nota
    notas = modelo.score_samples(ferramentas.janelas[sensores_modelo])
    indices = calcular_saude(ferramentas.janelas)

    diferentes = (notas < linha_alarme) != (indices < 50)
    assert diferentes.sum() == 0
