# PredGuard IoT: manutenção preditiva com IA

Painel que acompanha um compressor de ar industrial e avisa quando ele sai do funcionamento normal, antes que o problema
piore. O projeto usa dados reais de sensores (**MetroPT-3**, UCI), um modelo que aprendeu só com o funcionamento normal e
um agente com Google Gemini, que investiga o alarme e escreve um rascunho de ordem de serviço.

**O sistema avisa. Quem investiga e decide é sempre uma pessoa.**

**Veja no ar:** <https://predguard.duckdns.org>

![Painel no momento da falha de 15/07/2020: Índice de Saúde em 36, com o alarme da IA às 13:30 e a falha registrada às 14:30](docs/painel.png)

## Como funciona

```mermaid
flowchart LR
    A[Navegador] --> B[Painel<br>Angular]
    B --> C[Supervisório<br>C# + SQLite]
    C --> D[Dados e IA<br>Python]
    D --> E[Google Gemini]
```

| Pasta | O que faz | Tecnologias |
| :--- | :--- | :--- |
| `frontend-web/` | Mostra sensores, Índice de Saúde, gráfico, alarmes e o agente | Angular 22 |
| `backend-api/` | Recebe as leituras, toca os alarmes e guarda as decisões das pessoas | C#, ASP.NET Core (.NET 10), SQLite |
| `ai-service/` | Calcula o Índice de Saúde e roda o agente com as travas de segurança | Python 3.12, FastAPI, scikit-learn, Google Gemini |

Os comandos abaixo são para o **PowerShell do Windows**. Escolha **uma** das duas formas de rodar.

## Forma 1: rodar com Docker (mais rápida)

**1. Instale os programas.** Depois, feche e abra o PowerShell.

| Programa | Como instalar |
| :--- | :--- |
| Git | `winget install --id Git.Git -e` |
| Docker Desktop | `winget install --id Docker.DockerDesktop -e` |

**2. Abra o Docker Desktop** e espere ele mostrar que está rodando.

**3. Baixe o projeto e ligue tudo:**

```powershell
New-Item -ItemType Directory -Force C:\Projetos
cd C:\Projetos
git clone https://github.com/viniciusdossantosss/predguard-iot.git
cd predguard-iot
docker compose up -d --build
```

**4. Abra <http://localhost>.** Deu certo se aparecer `Servidor conectado` no alto da página.

Para desligar, use `docker compose down`. Os alarmes e as decisões continuam guardados.

## Forma 2: rodar sem Docker (para mexer no código)

**1. Instale os programas.** Depois, feche e abra o PowerShell.

| Programa | Para que serve | Como instalar |
| :--- | :--- | :--- |
| Git | Baixar o projeto | `winget install --id Git.Git -e` |
| Python 3.12 | Dados e IA | `winget install --id Python.Python.3.12 -e` |
| .NET SDK 10 | Backend em C# | `winget install --id Microsoft.DotNet.SDK.10 -e` |
| Node.js | Painel em Angular | `winget install --id OpenJS.NodeJS.LTS -e` |

**2. Baixe o projeto:**

```powershell
New-Item -ItemType Directory -Force C:\Projetos
cd C:\Projetos
git clone https://github.com/viniciusdossantosss/predguard-iot.git
```

**3. Abra três janelas do PowerShell**, uma para cada parte. Deixe as três abertas.

Janela 1, dados e IA:

```powershell
cd C:\Projetos\predguard-iot\ai-service
py -3.12 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements-dev.txt
python -m uvicorn main:app --port 8000
```

Janela 2, backend:

```powershell
cd C:\Projetos\predguard-iot\backend-api
dotnet run
```

Janela 3, painel:

```powershell
cd C:\Projetos\predguard-iot\frontend-web
npm install
npm start
```

**4. Abra <http://localhost:4200>.** Deu certo se aparecer `Servidor conectado` no alto da página. Para desligar, use
`Ctrl+C` em cada janela.

Nas próximas vezes, pule o `py -3.12 -m venv .venv` e as instalações (`pip install` e `npm install`).

## Ligar o Gemini no agente (opcional)

Sem a chave, o sistema funciona inteiro, e o agente usa uma **resposta reserva**, com roteiro fixo. Com a chave, a IA
escolhe o que consultar e escreve o rascunho.

1. Crie uma chave gratuita em <https://aistudio.google.com/apikey>.
2. Na pasta `C:\Projetos\predguard-iot`, crie o seu arquivo `.env`:

   ```powershell
   Copy-Item .env.example .env
   notepad .env
   ```

3. Cole a chave depois de `GEMINI_API_KEY=`, sem espaços, e salve.
4. Ligue de novo. Com Docker, rode `docker compose up -d`. Sem Docker, use `Ctrl+C` na janela 1 e rode o `uvicorn` outra
   vez.

Deu certo se, acima do rascunho, aparecer `Escrito pela IA (Google Gemini)`.

> A chave é uma senha. O `.env` fica só no seu computador: ele está no `.gitignore` e não vai para o GitHub.

## Roteiro da demonstração

O painel reproduz o histórico real de 15/07/2020, dia de um vazamento de ar registrado pela manutenção.

1. Clique em **Recomeçar**. O painel volta para as 11:00.
2. Clique 4 vezes em **Avançar 30 minutos**. Às 13:30, sai a segunda leitura seguida abaixo de 50, e o
   **alarme da IA** toca.
3. Clique em **Reconhecer** e depois em **Pedir investigação**. O agente mostra o que consultou e o rascunho.
4. Clique em **Aprovar** ou **Recusar**.
5. Clique mais 3 vezes em **Avançar 30 minutos**. Aparece a **falha registrada**, às 14:30: a IA avisou 1 hora antes.
6. Continue até o fim. O alarme de pressão da própria máquina só toca às 17:30, e o índice sobe depois do conserto.

## Rodar os testes

```powershell
cd C:\Projetos\predguard-iot\ai-service
.\.venv\Scripts\Activate.ps1
python -m pytest
```

```powershell
cd C:\Projetos\predguard-iot\backend-api.Tests
dotnet test
```

## Refazer a análise e o treino (opcional)

O modelo treinado já vem pronto. Estes passos servem para conferir a análise ou treinar de novo. Faça antes a janela 1 da
forma 2.

**1. Baixe os dados brutos.** O CSV tem cerca de 218 MB e não vai para o GitHub. Na pasta `ai-service`:

```powershell
New-Item -ItemType Directory -Force data\raw
curl.exe -L --fail -o data\raw\metropt3.zip "https://archive.ics.uci.edu/static/public/791/metropt+3+dataset.zip"
tar -xf data\raw\metropt3.zip -C data\raw
Remove-Item data\raw\metropt3.zip
```

O arquivo precisa ficar em `ai-service\data\raw\MetroPT3(AirCompressor).csv`. Se o link falhar, baixe pela
[página oficial](https://archive.ics.uci.edu/dataset/791/metropt+3+dataset).

**2. Recrie as janelas de 30 minutos e o modelo:**

```powershell
python preparar_dados.py
python train_model.py
```

**3. Abra os notebooks.** No PyCharm, abra a pasta `ai-service`, escolha o Python de `.venv\Scripts\python.exe` em
**Settings > Python > Interpreter** e use **Run All**:

- `notebooks/01_exploracao_iot.ipynb`: os dados são confiáveis? O que muda em uma falha?
- `notebooks/02_modelo_anomalia.ipynb`: treino, linha de alarme e teste.

## Problemas comuns

| O que aparece | O que fazer |
| :--- | :--- |
| `failed to connect to the docker API` | O Docker Desktop está fechado. Abra e espere ele ligar. |
| `port is already allocated` ou `address already in use` | Outro programa usa a porta. Feche o programa, ou desligue a outra forma de rodar. |
| O Windows bloqueia o `Activate.ps1` | Rode uma vez `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` e tente de novo. |
| `No suitable Python runtime found` | O Python 3.12 não está instalado. Refaça o passo 1 da forma 2. |
| `Sem conexão com o servidor`, no painel | O backend (janela 2) está desligado. Ligue e clique em **Tentar de novo**. |
| `A IA não respondeu`, no painel | O Python (janela 1) está desligado. Ligue e clique em **Tentar de novo**. |
| `Resposta reserva`, no rascunho | Falta a chave do Gemini, ou a cota gratuita acabou. O resto continua funcionando. |
| `FileNotFoundError: ...MetroPT3(AirCompressor).csv` | Faltam os dados brutos. Refaça o passo 1 da análise. |

## Segurança e uso responsável da IA

- **Uma pessoa decide.** O agente só lê dados e sugere. Ele não liga nem desliga a máquina, e o rascunho precisa de
  aprovação.
- **Privacidade (LGPD).** CPF, e-mail e telefone são escondidos antes de o texto ir para a IA, e a observação original não
  é gravada.
- **Travas do agente.** Pedidos para ignorar as regras são recusados. Números que não existem nos dados e ordens para ligar
  ou desligar a máquina são retirados do rascunho.
- **Sem a IA, o sistema continua.** Os alarmes fixos funcionam mesmo se o Python ou o Gemini caírem.
- **Limites.** O modelo avisa que algo mudou, mas não diz a causa. No teste de maio a agosto, ele detectou as 3 falhas, só
  uma delas antes do início, e tocou cerca de 1 vez por semana fora das falhas registradas.

## Fonte dos dados

DAVARI, N. *et al.* **MetroPT-3 Dataset**. UCI Machine Learning Repository, 2021. Licença CC BY 4.0.
DOI: [10.24432/C5VW3R](https://doi.org/10.24432/C5VW3R).
