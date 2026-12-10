FROM node:24-bookworm-slim
WORKDIR /app
RUN mkdir /data && chown node:node /data
COPY --chown=node:node server.mjs ./
ENV PORT=8080 SAVE_DIRECTORY=/data
USER node
EXPOSE 8080
CMD ["node", "server.mjs"]
