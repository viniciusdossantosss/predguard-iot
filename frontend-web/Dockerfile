# 1. Compilar o painel com o Node
FROM node:24-slim AS compilacao
WORKDIR /codigo

# As bibliotecas vem antes do codigo: se elas nao mudarem, o Docker reaproveita esta etapa
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# 2. Entregar os arquivos prontos com o Caddy, que tambem cuida do HTTPS
FROM caddy:2-alpine
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=compilacao /codigo/dist/frontend-web/browser /site
