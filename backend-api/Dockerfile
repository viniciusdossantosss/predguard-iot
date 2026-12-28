# 1. Compilar usando a imagem completa, que tem o SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilacao
WORKDIR /codigo

# As bibliotecas vem antes do codigo: se elas nao mudarem, o Docker reaproveita esta etapa
COPY BackendApi.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish --configuration Release --no-restore --output /publicado

# 2. Rodar usando uma imagem menor, sem o SDK
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilacao /publicado .

# Pasta do banco, liberada para o usuario comum da imagem
RUN mkdir /dados && chown $APP_UID /dados
ENV SQLITE_PATH=/dados/predguard.db

# Nao rodar como administrador
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "BackendApi.dll"]
