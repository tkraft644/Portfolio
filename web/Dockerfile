# syntax=docker/dockerfile:1

FROM node:24-bookworm-slim AS build
WORKDIR /src

COPY package.json package-lock.json ./
RUN npm ci --ignore-scripts

COPY . ./
RUN npm run build

FROM node:24-bookworm-slim AS final
WORKDIR /app

ENV NODE_ENV=production
ENV HOST=0.0.0.0
ENV PORT=8080
EXPOSE 8080

COPY --from=build /src/.output ./
USER node
CMD ["node", "server/index.mjs"]
