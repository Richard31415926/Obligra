# Compile Angular in a Node stage and serve the compiled assets with Nginx.
FROM node:24-alpine AS build
WORKDIR /app
COPY frontend/apps/angular/package*.json ./
RUN npm ci
COPY frontend/apps/angular/ ./
RUN npm run build

FROM nginx:1.29-alpine
COPY frontend/apps/angular/nginx.conf /etc/nginx/obligra-site.template
COPY frontend/apps/angular/nginx-runtime.conf /etc/nginx/obligra-runtime.conf
COPY --from=build /app/dist/angular/browser /usr/share/nginx/html
ENV OBLIGRA_API_UPSTREAM=http://api:8080 OBLIGRA_TRUST_CADDY=false
USER 101:101
ENTRYPOINT ["/bin/sh", "-ec", "envsubst '$OBLIGRA_API_UPSTREAM $OBLIGRA_TRUST_CADDY' < /etc/nginx/obligra-site.template > /tmp/obligra-site.conf; exec nginx -c /etc/nginx/obligra-runtime.conf -g 'daemon off;'"]
CMD []
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 CMD wget -q -O - http://127.0.0.1:8080/healthz || exit 1

