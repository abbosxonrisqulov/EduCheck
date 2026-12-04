# syntax=docker/dockerfile:1.7
# EduCheck veb-qismi: React ilovasi yig'iladi va Caddy orqali beriladi. Caddy HTTPS sertifikatini
# (Let's Encrypt) avtomatik oladi va /api so'rovlarini backendga uzatadi (infrastructure/caddy/Caddyfile).
#
#   docker build -t educheck-web ./frontend

FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN --mount=type=secret,id=ca,required=false \
    --mount=type=cache,id=npm,target=/root/.npm \
    if [ -f /run/secrets/ca ]; then export NODE_EXTRA_CA_CERTS=/run/secrets/ca; fi \
    && npm ci --no-audit --no-fund
COPY . .
# API shu domenda (/api), shuning uchun VITE_API_BASE_URL bo'sh.
RUN VITE_API_BASE_URL= npm run build

FROM caddy:2-alpine
COPY --from=build /app/dist /srv
