import ferramentas


def test_nao_olha_para_o_futuro():
    leituras = ferramentas.consultar_sensores("2020-07-15 13:00", 6)
    assert len(leituras) == 13
    assert leituras[0]["hora"] == "15/07 07:00"
    assert leituras[-1]["hora"] == "15/07 13:00"


def test_so_compara_com_falhas_que_ja_terminaram():
    # Antes da falha 1, nao existe falha para comparar
    assert ferramentas.buscar_falha_parecida("2020-04-10 10:00") == {}

    # Durante a falha 2, a unica conhecida e a falha 1
    assert ferramentas.buscar_falha_parecida("2020-05-30 01:00")["data"] == "18/04/2020"

    # Durante a falha 4, ela mesma nao pode aparecer
    assert ferramentas.buscar_falha_parecida("2020-07-15 15:00")["data"] != "15/07/2020"


def test_limita_as_horas():
    assert ferramentas.limitar_horas(1000) == 24
    assert ferramentas.limitar_horas(-5) == 1
    assert ferramentas.limitar_horas(None) == 6


def test_medicoes_da_ordem_saem_dos_dados():
    ordem = ferramentas.rascunhar_ordem_de_servico("2020-07-15 13:00", "teste", ["item"], "alta")
    assert "das 13:00 às 13:30" in ordem
    assert "Corrente do motor: 4,90 A / 1,25 A" in ordem
    assert "Índice de Saúde: 47,1 (linha de alarme: 50)" in ordem
