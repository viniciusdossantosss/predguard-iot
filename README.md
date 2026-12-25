# PredGuard IoT — Manutenção Preditiva Industrial com IA

Aplicação de monitoramento e manutenção preditiva de compressor industrial usando telemetria real de sensores IoT
(**MetroPT-3 Dataset**, UCI ID 791), detecção de anomalias sem rótulo e Copiloto de Manutenção com Google Gemini
e Guardrails.

## Arquitetura
- `ai-service/` — Python, FastAPI, Pandas, Scikit-Learn (`IsolationForest`) e Google Gemini + Guardrails.
- `backend-api/` — C#, ASP.NET Core (.NET 10) e SQLite (histórico supervisório e gestão de alarmes).
- `frontend-web/` — Angular (painel de sensores, índice de saúde, alarmes e copiloto).

> **Estado atual:** só o `ai-service/` existe no repositório, com o notebook de exploração dos dados. Por isso, ainda
> não é preciso instalar .NET ou Node.js, nem criar o `.env`.

## Como executar em outro computador
Os comandos abaixo são para o **PowerShell do Windows**.

### 1. Instalar os programas
| Programa | Para que serve | Como instalar |
| :--- | :--- | :--- |
| Git | Baixar o projeto | `winget install --id Git.Git -e` |
| Python 3.12 | Rodar o código | `winget install --id Python.Python.3.12 -e` |
| PyCharm | Abrir o notebook | <https://www.jetbrains.com/pycharm/download/> |

Feche e abra o PowerShell depois de instalar. Para conferir:

```powershell
git --version
py -3.12 --version
```

### 2. Baixar o projeto
```powershell
New-Item -ItemType Directory -Force C:\Projetos
cd C:\Projetos
git clone https://github.com/viniciusdossantosss/predguard-iot.git
cd predguard-iot\ai-service
```

### 3. Criar o ambiente Python e instalar as bibliotecas
Dentro da pasta `ai-service`:

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
```

O começo da linha passa a mostrar `(.venv)`. Se o Windows bloquear o `Activate.ps1`, rode o comando abaixo uma vez e
tente ativar de novo:

```powershell
Set-ExecutionPolicy -Scope CurrentUser RemoteSigned
```

### 4. Baixar os dados dos sensores
O CSV tem cerca de 218 MB e **não vai para o GitHub**, então precisa ser baixado em cada computador. O download ocupa
mais 218 MB, que são liberados no último comando. Ainda dentro da pasta `ai-service`:

```powershell
New-Item -ItemType Directory -Force data\raw
curl.exe -L --fail -o data\raw\metropt3.zip "https://archive.ics.uci.edu/static/public/791/metropt+3+dataset.zip"
tar -xf data\raw\metropt3.zip -C data\raw
Remove-Item data\raw\metropt3.zip
```

O arquivo precisa ficar exatamente neste caminho, porque é onde o notebook procura:

```text
ai-service\data\raw\MetroPT3(AirCompressor).csv
```

Se o link direto falhar, baixe pela [página oficial do dataset](https://archive.ics.uci.edu/dataset/791/metropt+3+dataset).

### 5. Rodar o notebook
1. No PyCharm, abra a pasta `C:\Projetos\predguard-iot\ai-service`.
2. Em **Settings > Python > Interpreter**, escolha o Python que já existe em `.venv\Scripts\python.exe`.
3. Abra `notebooks/01_exploracao_iot.ipynb` e use **Run All**. Se o PyCharm pedir para instalar o Jupyter, aceite.

**Deu certo se** o notebook chegar ao fim sem erro e mostrar `Horas travadas: 171` e `Leituras que sobraram: 1466338`.

### Nas próximas vezes
O `.venv` e o CSV continuam no computador. Basta atualizar o projeto e as bibliotecas:

```powershell
cd C:\Projetos\predguard-iot\ai-service
git pull
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
```

### Problemas comuns
| Mensagem | O que fazer |
| :--- | :--- |
| `FileNotFoundError: ...MetroPT3(AirCompressor).csv` | O CSV não está em `ai-service\data\raw`. Refaça o passo 4. |
| `ModuleNotFoundError: No module named 'pandas'` | O PyCharm está usando outro Python. Refaça o item 2 do passo 5. |
| `No suitable Python runtime found` | O Python 3.12 não está instalado. Refaça o passo 1. |

## Fonte dos dados
MetroPT-3 Dataset (Davari et al., 2021), UCI Machine Learning Repository, licença CC BY 4.0,
DOI [10.24432/C5VW3R](https://doi.org/10.24432/C5VW3R).

## Segurança e Governança
Segredos nunca são versionados (uso de `.env` local a partir do `.env.example`). Recomendações da IA exigem
validação humana (*human-in-the-loop*).