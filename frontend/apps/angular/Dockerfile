FROM node:24-alpine AS build
WORKDIR /app
COPY frontend/apps/angular/package*.json ./
RUN npm ci
COPY frontend/apps/angular/ ./
RUN npm run build

FROM nginx:1.29-alpine
COPY frontend/apps/angular/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/angular/browser /usr/share/nginx/html
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 CMD wget -q -O - http://localhost:8080/healthz || exit 1

