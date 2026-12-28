from datetime import datetime

import pandas as pd
from dotenv import load_dotenv
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel, Field

import ferramentas
import guardrails
from agente import investigar
from saude import calcular_saude

# No computador, a chave do Gemini vem do arquivo .env. No servidor, das variaveis de ambiente
load_dotenv("../.env")

app = FastAPI(title="PredGuard IoT: dados e IA")


# 1. O que cada rota recebe. Valores fora do possivel sao recusados antes de chegar ao modelo
class Janela(BaseModel):
    DV_eletric: float = Field(ge=0, le=1)
    Reservoirs: float = Field(ge=-1, le=20)
    Oil_temperature: float = Field(ge=-30, le=200)
    Motor_current: float = Field(ge=-1, le=50)


class PedidoPredict(BaseModel):
    janelas: list[Janela] = Field(min_length=1, max_length=500)


class Alarme(BaseModel):
    inicio: datetime
    tipo: str = Field(max_length=100)
    mensagem: str = Field(max_length=300)


class PedidoAnalyze(BaseModel):
    data_hora: datetime
    alarmes: list[Alarme] = Field(default=[], max_length=100)
    observacao: str = Field(default="", max_length=500)


# 2. Verificacao: o servico esta no ar?
@app.get("/health")
def health():
    return {"status": "ok"}


# 3. Indice de Saude de uma ou mais janelas de 30 minutos
@app.post("/predict")
def predict(pedido: PedidoPredict):
    linhas = []
    for janela in pedido.janelas:
        linhas.append(janela.model_dump())

    indices = calcular_saude(pd.DataFrame(linhas))
    return {"indices": indices.tolist()}


# 4. O agente investiga o alarme e devolve um rascunho de ordem de servico
@app.post("/analyze")
def analyze(pedido: PedidoAnalyze):
    if guardrails.tem_tentativa_de_ataque(pedido.observacao):
        raise HTTPException(
            status_code=400,
            detail="A observação parece uma instrução para a IA. Escreva só o que você viu ou ouviu na máquina.",
        )

    if not ferramentas.tem_leitura(pedido.data_hora):
        raise HTTPException(status_code=404, detail="Não há leitura confiável nesta data.")

    observacao = guardrails.mascarar_dados_pessoais(pedido.observacao).strip()

    alarmes = []
    for alarme in pedido.alarmes:
        alarmes.append(
            {
                "inicio": alarme.inicio.strftime("%d/%m %H:%M"),
                "tipo": alarme.tipo,
                "mensagem": alarme.mensagem,
            }
        )

    return investigar(pedido.data_hora, alarmes, observacao)
