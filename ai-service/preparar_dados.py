import pandas as pd

caminho_csv = "data/raw/MetroPT3(AirCompressor).csv"
caminho_janelas = "data/janelas_30min.csv"

# Decisoes tomadas no notebook 01_exploracao_iot.ipynb
sensores_modelo = ["DV_eletric", "Reservoirs", "Oil_temperature", "Motor_current"]
limite_repeticao = 0.5
limite_trabalho = 0.20
fim_do_treino = "2020-04-01"


# 1. Ler o CSV e colocar em ordem de data
dados = pd.read_csv(caminho_csv)
dados = dados.drop(columns=["Unnamed: 0"])
dados["timestamp"] = pd.to_datetime(dados["timestamp"])
dados = dados.sort_values("timestamp")
print("Leituras:", len(dados))


# 2. Achar as horas travadas (mais da metade das leituras do Reservoirs repetiu)
repeticao = pd.DataFrame()
repeticao["timestamp"] = dados["timestamp"]
repeticao["repetiu"] = dados["Reservoirs"].diff() == 0

leituras_da_hora = repeticao.resample("1h", on="timestamp")
parte_que_repetiu = leituras_da_hora["repetiu"].mean()
horas_travadas = parte_que_repetiu[parte_que_repetiu > limite_repeticao]
print("Horas travadas:", len(horas_travadas))


# 3. Marcar as leituras feitas nas horas travadas
hora_da_leitura = dados["timestamp"].dt.floor("1h")
dados["leitura_travada"] = hora_da_leitura.isin(horas_travadas.index)
print("Leituras travadas:", dados["leitura_travada"].sum())


# 4. Achar os dias suspeitos de fevereiro e marco (mais de 20% do dia trabalhando)
dados_confiaveis = dados[dados["leitura_travada"] == False]
dois_meses = dados_confiaveis[dados_confiaveis["timestamp"] < fim_do_treino]

dias = dois_meses.resample("1D", on="timestamp")
trabalho_por_dia = dias["DV_eletric"].mean()
dias_suspeitos = trabalho_por_dia[trabalho_por_dia > limite_trabalho]
print("Dias suspeitos:", len(dias_suspeitos))


# 5. Marcar as leituras feitas nos dias suspeitos
dia_da_leitura = dados["timestamp"].dt.floor("1D")
dados["dia_suspeito"] = dia_da_leitura.isin(dias_suspeitos.index)


# 6. Calcular os valores de cada janela de 30 minutos
leituras_da_janela = dados.resample("30min", on="timestamp")

# Sensores do modelo: media da janela
janelas = leituras_da_janela[sensores_modelo].mean()

# Fora do modelo: o LPS tem um alarme proprio, e os outros dois ficam para consulta
janelas["DV_pressure"] = leituras_da_janela["DV_pressure"].mean()
janelas["TP2_maximo"] = leituras_da_janela["TP2"].max()
janelas["LPS"] = leituras_da_janela["LPS"].max()

# Marcas: a janela fica marcada se tiver alguma leitura marcada
janelas["leitura_travada"] = leituras_da_janela["leitura_travada"].max()
janelas["dia_suspeito"] = leituras_da_janela["dia_suspeito"].max()

# Tirar as janelas sem nenhuma leitura
janelas = janelas.dropna()
print("Janelas:", len(janelas))
print("Janelas travadas:", janelas["leitura_travada"].sum())


# 7. Salvar o resultado em um CSV
janelas = janelas.round(4)
janelas.to_csv(caminho_janelas)
print("Arquivo salvo em:", caminho_janelas)
