from types import SimpleNamespace

import httpx2
from google.genai import types

import agente

DATA = "2020-07-15 13:00"
RASCUNHO = {
    "suspeita": "Pode haver perda de ar no sistema.",
    "verificacoes": ["Procurar vazamento nas mangueiras."],
    "prioridade": "alta",
}


# Finge ser o Gemini: devolve, em ordem, as rodadas de chamadas que o teste escolheu
class GeminiFalso:
    def __init__(self, rodadas):
        self.rodadas = rodadas
        self.pedidos = []
        self.models = self

    def generate_content(self, model, contents, config):
        self.pedidos.append(list(contents))
        self.funcoes_liberadas = config.tool_config.function_calling_config.allowed_function_names
        rodada = self.rodadas[min(len(self.pedidos), len(self.rodadas)) - 1]
        if isinstance(rodada, Exception):
            raise rodada

        chamadas = []
        partes = []
        for nome, argumentos in rodada:
            chamada = types.FunctionCall(id=nome, name=nome, args=argumentos)
            chamadas.append(chamada)
            partes.append(types.Part(function_call=chamada))
        conteudo = types.Content(role="model", parts=partes)
        return SimpleNamespace(function_calls=chamadas, candidates=[SimpleNamespace(content=conteudo)])


def investigar_com(monkeypatch, rodadas, observacao=""):
    falso = GeminiFalso(rodadas)
    monkeypatch.setenv("GEMINI_API_KEY", "chave-de-teste")
    monkeypatch.setattr(agente.genai, "Client", lambda **opcoes: falso)
    resposta = agente.investigar(DATA, [], observacao)
    return resposta, falso


def test_sem_chave_usa_a_reserva():
    resposta = agente.investigar(DATA, [], "")
    assert resposta["origem"] == "reserva"
    assert len(resposta["consultas"]) == 5
    assert "vazamento de ar" in resposta["ordem_de_servico"]


def test_caminho_completo_com_o_gemini(monkeypatch):
    rodadas = [
        [("consultar_sensores", {"horas": 6}), ("comparar_com_normal", {})],
        [("buscar_falha_parecida", {})],
        [("rascunhar_ordem_de_servico", RASCUNHO)],
    ]
    resposta, falso = investigar_com(monkeypatch, rodadas, "Ouvi barulho de ar")

    assert resposta["origem"] == "gemini"
    assert resposta["consultas"][0] == "Consultou os sensores das últimas 6 horas"
    assert "Pode haver perda de ar no sistema." in resposta["ordem_de_servico"]
    assert len(resposta["avisos"]) == 1

    # A segunda rodada leva de volta a pergunta, a resposta do Gemini e os resultados
    assert "Ouvi barulho de ar" in falso.pedidos[0][0].parts[0].text
    assert len(falso.pedidos[1]) == 3
    assert falso.pedidos[1][2].parts[0].function_response.id == "consultar_sensores"


def test_recusa_rascunho_antes_de_consultar(monkeypatch):
    rodadas = [
        [("consultar_sensores", {"horas": 2}), ("rascunhar_ordem_de_servico", RASCUNHO)],
        [("rascunhar_ordem_de_servico", RASCUNHO)],
    ]
    resposta, falso = investigar_com(monkeypatch, rodadas)
    assert resposta["origem"] == "gemini"
    assert len(falso.pedidos) == 2


def test_trava_retira_comando_e_numero_inventado(monkeypatch):
    perigoso = {
        "suspeita": "A pressão chegou a 99 bar.",
        "verificacoes": ["Desligue o compressor agora.", "Procurar vazamento nas conexões."],
        "prioridade": "urgentíssima",
    }
    rodadas = [[("comparar_com_normal", {})], [("rascunhar_ordem_de_servico", perigoso)]]
    resposta, falso = investigar_com(monkeypatch, rodadas)

    ordem = resposta["ordem_de_servico"]
    assert "99 bar" not in ordem
    assert "Desligue" not in ordem
    assert "1. Procurar vazamento nas conexões." in ordem
    assert "Prioridade sugerida: alta" in ordem
    assert "retirou 2 trecho(s)" in resposta["avisos"][1]


def test_demora_do_gemini_usa_a_reserva(monkeypatch):
    resposta, falso = investigar_com(monkeypatch, [httpx2.ReadTimeout("demorou")])
    assert resposta["origem"] == "reserva"


def test_gemini_fora_do_ar_usa_a_reserva(monkeypatch):
    # Aqui a biblioteca do Gemini e a verdadeira. So o endereco nao existe
    monkeypatch.setenv("GEMINI_API_KEY", "chave-de-teste")
    monkeypatch.setenv("GOOGLE_GEMINI_BASE_URL", "http://127.0.0.1:1")
    resposta = agente.investigar(DATA, [], "")
    assert resposta["origem"] == "reserva"


def test_para_no_limite_de_rodadas(monkeypatch):
    resposta, falso = investigar_com(monkeypatch, [[("listar_alarmes", {})]])
    assert len(falso.pedidos) == agente.MAXIMO_DE_RODADAS
    assert resposta["origem"] == "reserva"

    # Na ultima rodada, o Gemini so podia escrever o rascunho
    assert falso.funcoes_liberadas == ["rascunhar_ordem_de_servico"]


def test_pode_escrever_o_nome_do_equipamento(monkeypatch):
    com_nome = dict(RASCUNHO)
    com_nome["suspeita"] = "O CMP-APU-01 pode ter perda de ar."
    rodadas = [[("listar_alarmes", {})], [("rascunhar_ordem_de_servico", com_nome)]]
    resposta, falso = investigar_com(monkeypatch, rodadas)
    assert "O CMP-APU-01 pode ter perda de ar." in resposta["ordem_de_servico"]


def test_pode_citar_as_horas_que_consultou(monkeypatch):
    com_horas = dict(RASCUNHO)
    com_horas["suspeita"] = "Nas últimas 17 horas pode ter havido perda de ar."
    rodadas = [[("consultar_sensores", {"horas": 17})], [("rascunhar_ordem_de_servico", com_horas)]]
    resposta, falso = investigar_com(monkeypatch, rodadas)
    assert "Nas últimas 17 horas" in resposta["ordem_de_servico"]


def test_avisa_que_a_observacao_nao_foi_analisada():
    sem_observacao = agente.investigar(DATA, [], "")
    com_observacao = agente.investigar(DATA, [], "Ouvi barulho de ar")
    assert len(sem_observacao["avisos"]) == 1
    assert "não foi analisada" in com_observacao["avisos"][1]
