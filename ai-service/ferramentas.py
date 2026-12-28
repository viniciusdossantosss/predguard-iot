# As 5 funcoes que o agente pode usar. Todas so leem dados: nenhuma mexe na maquina.
# Nenhuma delas olha para depois da data analisada, como seria na vida real.
import pandas as pd

from saude import calcular_saude, sensores_modelo

EQUIPAMENTO = "compressor de ar CMP-APU-01"

# Medias de fevereiro, medidas na Pergunta 4 do notebook 01
NORMAL = {
    "DV_eletric": 0.06,
    "Reservoirs": 8.96,
    "Oil_temperature": 56.31,
    "Motor_current": 1.25,
}

# Falhas registradas pela manutencao: todas foram vazamentos de ar
FALHAS = [
    {"inicio": "2020-04-18 00:00", "fim": "2020-04-18 23:59"},
    {"inicio": "2020-05-29 23:30", "fim": "2020-05-30 06:00"},
    {"inicio": "2020-06-05 10:00", "fim": "2020-06-07 14:30"},
    {"inicio": "2020-07-15 14:30", "fim": "2020-07-15 19:00"},
]

# Ler as janelas e tirar as que tem sensor travado
janelas = pd.read_csv("data/janelas_30min.csv")
janelas["timestamp"] = pd.to_datetime(janelas["timestamp"])
janelas = janelas[janelas["leitura_travada"] == 0]


def pegar_periodo(inicio, fim):
    periodo = janelas[janelas["timestamp"] >= pd.Timestamp(inicio)]
    periodo = periodo[periodo["timestamp"] <= pd.Timestamp(fim)]
    return periodo


def descrever_janela(janela):
    # Troca os nomes dos sensores por nomes que uma pessoa entende
    return {
        "tempo_trabalhando_porcento": round(janela["DV_eletric"] * 100),
        "corrente_do_motor_A": round(janela["Motor_current"], 2),
        "temperatura_do_oleo_C": round(janela["Oil_temperature"], 1),
        "pressao_do_reservatorio_bar": round(janela["Reservoirs"], 2),
    }


def tem_leitura(data_hora):
    return len(pegar_periodo(data_hora, data_hora)) > 0


def limitar_horas(horas):
    # A IA pode mandar um valor estranho. No minimo 1 e no maximo 24 horas
    try:
        horas = int(horas)
    except (TypeError, ValueError):
        horas = 6
    return max(1, min(24, horas))


# 1. Leituras das ultimas horas
def consultar_sensores(data_hora, horas):
    fim = pd.Timestamp(data_hora)
    inicio = fim - pd.Timedelta(hours=horas)

    periodo = pegar_periodo(inicio, fim)
    indices = calcular_saude(periodo)
    leituras = []
    for posicao in range(len(periodo)):
        janela = periodo.iloc[posicao]
        leitura = descrever_janela(janela)
        leitura["hora"] = janela["timestamp"].strftime("%d/%m %H:%M")
        leitura["indice_de_saude"] = float(indices[posicao])
        leituras.append(leitura)
    return leituras


# 2. Leitura atual ao lado do normal de fevereiro
def comparar_com_normal(data_hora):
    leituras = consultar_sensores(data_hora, 1)
    return {
        "atual": leituras[-1],
        "normal_de_fevereiro": descrever_janela(NORMAL),
        "linha_de_alarme_do_indice": 50,
    }


# 3. Alarmes que o supervisorio (C#) enviou junto com o pedido
def listar_alarmes(alarmes):
    return alarmes


# 4. Falha antiga com os sensores mais parecidos com os de agora
def buscar_falha_parecida(data_hora):
    agora = pegar_periodo(data_hora, data_hora)

    # Dividir pelo desvio deixa os 4 sensores na mesma escala
    fevereiro = pegar_periodo("2020-02-01", "2020-02-29 23:59")
    desvio = fevereiro[sensores_modelo].std()
    sensores_agora = agora.iloc[0][sensores_modelo].astype(float)

    mais_parecida = {}
    menor_distancia = None
    for falha in FALHAS:
        # So vale a falha que ja tinha terminado na data analisada
        if pd.Timestamp(falha["fim"]) >= pd.Timestamp(data_hora):
            continue

        media_da_falha = pegar_periodo(falha["inicio"], falha["fim"])[sensores_modelo].mean()
        diferenca = (sensores_agora - media_da_falha) / desvio
        distancia = (diferenca**2).sum()

        if menor_distancia is None or distancia < menor_distancia:
            menor_distancia = distancia
            mais_parecida = descrever_janela(media_da_falha)
            mais_parecida["data"] = pd.Timestamp(falha["inicio"]).strftime("%d/%m/%Y")
            mais_parecida["registro_da_manutencao"] = "vazamento de ar"
    return mais_parecida


def escrever_numero(numero, casas):
    # 8.96 vira "8,96"
    return f"{numero:.{casas}f}".replace(".", ",")


# 5. Rascunho da ordem de servico. As medicoes saem dos dados, e nunca do texto da IA
def rascunhar_ordem_de_servico(data_hora, suspeita, verificacoes, prioridade):
    inicio = pd.Timestamp(data_hora)
    fim = inicio + pd.Timedelta("30min")
    comparacao = comparar_com_normal(data_hora)
    atual = comparacao["atual"]
    normal = comparacao["normal_de_fevereiro"]

    linhas = [
        "Equipamento: " + EQUIPAMENTO,
        "Leitura: " + inicio.strftime("%d/%m/%Y, das %H:%M") + " às " + fim.strftime("%H:%M"),
        "Prioridade sugerida: " + prioridade,
        "",
        "Medições (agora / normal de fevereiro):",
    ]

    medicoes = [
        ["Tempo trabalhando", "tempo_trabalhando_porcento", 0, "%"],
        ["Corrente do motor", "corrente_do_motor_A", 2, "A"],
        ["Temperatura do óleo", "temperatura_do_oleo_C", 1, "°C"],
        ["Pressão do reservatório", "pressao_do_reservatorio_bar", 2, "bar"],
    ]
    for nome, campo, casas, unidade in medicoes:
        valor_atual = escrever_numero(atual[campo], casas)
        valor_normal = escrever_numero(normal[campo], casas)
        linhas.append(f"- {nome}: {valor_atual} {unidade} / {valor_normal} {unidade}")

    saude = escrever_numero(atual["indice_de_saude"], 1)
    linhas.append(f"- Índice de Saúde: {saude} (linha de alarme: 50)")
    linhas.append("")
    linhas.append("Suspeita, a confirmar: " + suspeita)
    linhas.append("")
    linhas.append("Verificar:")

    numero = 1
    for verificacao in verificacoes:
        linhas.append(f"{numero}. {verificacao}")
        numero = numero + 1

    return "\n".join(linhas)
