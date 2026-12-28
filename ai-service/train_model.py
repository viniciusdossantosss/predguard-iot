import json
import os

import joblib
import pandas as pd
from sklearn.ensemble import IsolationForest

caminho_janelas = "data/janelas_30min.csv"
pasta_modelo = "modelo"
caminho_modelo = "modelo/modelo_anomalia.joblib"
caminho_metricas = "modelo/metrics.json"

# Decisoes tomadas nos notebooks 01_exploracao_iot.ipynb e 02_modelo_anomalia.ipynb
sensores_modelo = ["DV_eletric", "Reservoirs", "Oil_temperature", "Motor_current"]
fim_do_treino = "2020-04-01"
inicio_do_teste = "2020-05-01"
linha_alarme = -0.70

# Falhas guardadas para o teste (ordens de servico da manutencao)
falhas_de_teste = {
    "falha_2": ["2020-05-29 23:30", "2020-05-30 06:00"],
    "falha_3": ["2020-06-05 10:00", "2020-06-07 14:30"],
    "falha_4": ["2020-07-15 14:30", "2020-07-15 19:00"],
}


# 1. Ler as janelas e tirar as que tem sensor travado
janelas = pd.read_csv(caminho_janelas)
janelas["timestamp"] = pd.to_datetime(janelas["timestamp"])
confiaveis = janelas[janelas["leitura_travada"] == 0].copy()


# 2. Separar o treino: fevereiro e marco, sem os dias suspeitos
treino = confiaveis[confiaveis["timestamp"] < fim_do_treino]
treino = treino[treino["dia_suspeito"] == 0]
print("Janelas de treino:", len(treino))


# 3. Treinar o modelo so com o funcionamento normal
modelo = IsolationForest(n_estimators=200, random_state=42)
modelo.fit(treino[sensores_modelo])


# 4. Achar a nota tipica, usada no Indice de Saude
notas_treino = pd.Series(modelo.score_samples(treino[sensores_modelo]))
nota_tipica = notas_treino.median()


# 5. Marcar os alarmes: 2 janelas seguidas abaixo da linha
confiaveis["nota"] = modelo.score_samples(confiaveis[sensores_modelo])
estranha = confiaveis["nota"] < linha_alarme
anterior = estranha.shift(1) == True
seguidas = confiaveis["timestamp"].diff() == pd.Timedelta("30min")
confiaveis["alarme"] = estranha & anterior & seguidas


# 6. Medir o atraso do aviso em cada falha de teste
teste = confiaveis[confiaveis["timestamp"] >= inicio_do_teste]
avisos = teste[teste["alarme"]]

# Janelas seguidas contam como um alarme so
comecou = avisos["timestamp"].diff() != pd.Timedelta("30min")
fora_das_falhas = avisos[comecou]["timestamp"]

atrasos = {}
for nome in falhas_de_teste:
    inicio = pd.Timestamp(falhas_de_teste[nome][0])
    fim = pd.Timestamp(falhas_de_teste[nome][1])

    avisos_da_falha = avisos[avisos["timestamp"] >= inicio]
    avisos_da_falha = avisos_da_falha[avisos_da_falha["timestamp"] <= fim]

    if len(avisos_da_falha) == 0:
        atrasos[nome] = None
    else:
        # A janela so fica pronta 30 minutos depois de comecar
        hora_do_aviso = avisos_da_falha["timestamp"].min() + pd.Timedelta("30min")
        espera = hora_do_aviso - inicio
        atrasos[nome] = espera.total_seconds() / 3600

    # Tirar da conta os alarmes que comecaram na falha ou ate 24 horas antes
    um_dia_antes = inicio - pd.Timedelta("24h")
    perto_da_falha = (fora_das_falhas >= um_dia_antes) & (fora_das_falhas <= fim)
    fora_das_falhas = fora_das_falhas[~perto_da_falha]


# 7. Contar os alarmes por semana (7 dias x 48 janelas = 336 janelas)
semanas = len(teste) / 336
alarmes_por_semana = len(fora_das_falhas) / semanas


# 8. Salvar o modelo e as metricas
metricas = {
    "sensores": sensores_modelo,
    "linha_alarme": linha_alarme,
    "nota_tipica": round(float(nota_tipica), 4),
    "janelas_de_treino": len(treino),
    "janelas_de_teste": len(teste),
    "horas_ate_avisar": atrasos,
    "alarmes_fora_das_falhas": len(fora_das_falhas),
    "alarmes_fora_por_semana": round(alarmes_por_semana, 2),
}

os.makedirs(pasta_modelo, exist_ok=True)
joblib.dump(modelo, caminho_modelo)
with open(caminho_metricas, "w", encoding="utf-8") as arquivo:
    json.dump(metricas, arquivo, indent=2, ensure_ascii=False)

print(json.dumps(metricas, indent=2, ensure_ascii=False))
print("Modelo salvo em:", caminho_modelo)
