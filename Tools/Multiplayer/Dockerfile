FROM python:3.13.18-slim-bookworm

ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1

WORKDIR /app
RUN install -d -m 0700 -o 10001 -g 10001 /data
COPY server.py ./

USER 10001:10001
VOLUME ["/data"]
EXPOSE 8765
STOPSIGNAL SIGINT
HEALTHCHECK --interval=10s --timeout=3s --start-period=5s --retries=3 \
    CMD ["python", "-c", "from http.client import HTTPConnection; c=HTTPConnection('127.0.0.1',8765,timeout=2); c.request('GET','/health'); raise SystemExit(c.getresponse().status != 200)"]

ENTRYPOINT ["python", "/app/server.py"]
CMD ["--host", "0.0.0.0", "--port", "8765", "--db", "/data/accounts.sqlite3"]
