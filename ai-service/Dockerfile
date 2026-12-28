FROM python:3.12-slim
WORKDIR /app

# 1. As bibliotecas vem antes do codigo: se elas nao mudarem, o Docker reaproveita esta etapa
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

# 2. Copiar o codigo, o modelo treinado e as janelas de 30 minutos
COPY . .

# 3. Nao rodar como administrador
RUN useradd --create-home api
USER api

# 4. Ligar a API
EXPOSE 8000
CMD ["uvicorn", "main:app", "--host", "0.0.0.0", "--port", "8000"]
