# PredGuard IoT — Manutenção Preditiva Industrial com IA

Aplicação de monitoramento e manutenção preditiva de compressor industrial usando telemetria real de sensores IoT
(**MetroPT-3 Dataset**, UCI ID 791), detecção de anomalias sem rótulo e Copiloto de Manutenção com Google Gemini
e Guardrails.

## Arquitetura
- `ai-service/` — Python, FastAPI, Pandas, Scikit-Learn (`IsolationForest`) e Google Gemini + Guardrails.
- `backend-api/` — C#, ASP.NET Core (.NET 10) e SQLite (histórico supervisório e gestão de alarmes).
- `frontend-web/` — Angular (painel de sensores, índice de saúde, alarmes e copiloto).

## Segurança e Governança
Segredos nunca são versionados (uso de `.env` local a partir do `.env.example`). Recomendações da IA exigem
validação humana (*human-in-the-loop*).