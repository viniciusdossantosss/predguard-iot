import json

import joblib
import numpy as np

# 1. Carregar o modelo treinado e os numeros do treino (feitos pelo train_model.py)
modelo = joblib.load("modelo/modelo_anomalia.joblib")

with open("modelo/metrics.json", encoding="utf-8") as arquivo:
    metricas = json.load(arquivo)

sensores_modelo = metricas["sensores"]
linha_alarme = metricas["linha_alarme"]
nota_tipica = metricas["nota_tipica"]


# 2. Mesma conta do notebook 02: 100 = tipico, 50 = linha de alarme
def calcular_saude(janelas):
    notas = modelo.score_samples(janelas[sensores_modelo])

    distancia_da_linha = notas - linha_alarme
    distancia_total = nota_tipica - linha_alarme
    saude = 50 + 50 * distancia_da_linha / distancia_total

    # Nao deixar passar de 100 nem ficar abaixo de 0
    saude = np.clip(saude, 0, 100)

    # Arredondar para baixo: 49,96 nao pode virar 50,0 e esconder um alarme
    return np.floor(saude * 10) / 10
