FROM node:24-alpine AS dependencies
WORKDIR /app
COPY src/Reporting.API/package*.json ./
RUN npm ci --omit=dev

FROM node:24-alpine
ENV NODE_ENV=production
WORKDIR /app
COPY --from=dependencies /app/node_modules ./node_modules
COPY src/Reporting.API/package.json ./
COPY src/Reporting.API/src ./src
USER root
RUN mkdir -p /data && chown node:node /data
USER node
EXPOSE 8080
CMD ["node", "src/server.js"]
