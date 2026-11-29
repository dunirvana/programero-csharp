# Health checks: liveness e readiness

Exemplo de ASP.NET Core com dois endpoints de saúde separados: `/health/live` (o processo está de pé?) e `/health/ready` (pode receber tráfego?). A prontidão depende de um Redis e de um aquecimento inicial simulado.

## Como rodar

```bash
docker compose up --build
```

Em outro terminal:

```bash
curl -i http://localhost:8080/health/live
curl -i http://localhost:8080/health/ready   # 503 nos primeiros 10 segundos
docker compose stop redis
curl -i http://localhost:8080/health/ready   # 503 de novo, com o Redis fora
curl -i http://localhost:8080/health/live    # continua 200
```

## Testes

```bash
docker compose run --rm tests
```

Os testes sobem um servidor TCP falso no lugar do Redis, então não precisam de nenhum serviço externo.

Post: https://programero.blogspot.com/2026/11/health-checks-liveness-readiness.html
