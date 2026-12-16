# Development Guide: HireFlow

## Contents

- [1. Install the tools](#1-install-the-tools)
- [2. First-time setup](#2-first-time-setup)
- [3. Daily workflow](#3-daily-workflow)
- [4. Run the whole system](#4-run-the-whole-system)
- [5. Useful commands](#5-useful-commands)
- [6. Debugging exercises](#6-debugging-exercises)
- [7. Troubleshooting](#7-troubleshooting)

---

## 1. Install the tools

| Tool | Version | Check |
|---|---|---|
| .NET SDK | 10 (LTS) | `dotnet --version` |
| EF Core CLI | same as the SDK | `dotnet ef --version` |
| Node.js | current LTS | `node -v` |
| Angular CLI | 22 | `ng version` |
| Docker Desktop or Docker Engine | recent | `docker compose version` |
| Git | recent | `git --version` |
| jq (reads JSON in test commands) | recent | `jq --version` |
| IDE | Visual Studio 2022+ or VS Code with C# Dev Kit | |

- Install the EF Core CLI with `dotnet tool install -g dotnet-ef`.
- Install the Angular CLI with `npm i -g @angular/cli`.
- Laptop with 8 GB RAM? Run Ollama with a small model, such as `llama3.2:3b` or `qwen2.5:3b`.
- You can also point the LLM settings at a hosted provider.

## 2. First-time setup

```bash
git clone https://github.com/gu-code-dev/hireflow-pod-a.git
cd hireflow-pod-a
cp .env.example .env

# SQL Server, RabbitMQ and Ollama
docker compose --profile infra up -d
docker compose exec ollama ollama pull llama3.2:3b    # one time, about 2 GB

# Local secrets (never commit these)
cd src/HireFlow.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=HireFlow;User Id=sa;Password=<from .env>;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>"
cd ../..
```

- The next commands work after you finish the M1 to M5 issues:

```bash
dotnet ef database update --project src/HireFlow.Infrastructure --startup-project src/HireFlow.Api
dotnet run --project tools/HireFlow.DataGen -- generate --seed 42 --out data/generated
dotnet run --project src/HireFlow.ML.Trainer -- train-all
```

## 3. Daily workflow

```bash
git switch dev && git pull
git switch -c feature/issue-N-short-name

# Backend with hot reload: http://localhost:5080, Swagger at /swagger
dotnet watch --project src/HireFlow.Api

# Frontend: http://localhost:4200
cd web/hireflow-web && npx ng serve

# Before you push
dotnet format
dotnet test
cd web/hireflow-web && npx ng test --watch=false
```

---

## 4. Run the whole system

- This works after you finish the M8 Dockerfile issue.

```bash
docker compose --profile full up -d --build
docker compose ps          # every service shows healthy
docker compose logs -f api
```

| Service | URL |
|---|---|
| Web app (through the gateway) | http://localhost:8080 |
| API Swagger | http://localhost:8080/api/swagger |
| RabbitMQ admin | http://localhost:15672 |
| Ollama | http://localhost:11434 |

## 5. Useful commands

```bash
# Add a migration
dotnet ef migrations add AddSomething --project src/HireFlow.Infrastructure --startup-project src/HireFlow.Api

# Coverage report
dotnet test --collect:"XPlat Code Coverage"
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"tests/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:Html

# Train one model and print its metrics
dotnet run --project src/HireFlow.ML.Trainer -- train match

# Local Kubernetes (M8)
kind create cluster --name hireflow
kubectl apply -f deploy/k8s/
kubectl get pods -n hireflow
```

---

## 6. Debugging exercises

- Faculty asks about these in Q&A.
- Try each one once.

- Add a conditional breakpoint in the status machine. Stop only on a move backwards.
- Use a logpoint to trace each feature's share of one match score.
- Make the Fake LLM return a made-up line. Step through the grounding check.
- Read the call stack when the global exception middleware catches an error.
- Watch the interceptor refresh an expired token in the browser network tab.

## 7. Troubleshooting

### The SQL Server container stops

- Check `MSSQL_SA_PASSWORD` in `.env`.
- The password needs 8 or more characters with upper case, lower case, a digit and a symbol.
- On Apple silicon, use the `azure-sql-edge` image or Rosetta.

### `dotnet ef` cannot find the DbContext

- Pass both `--project` and `--startup-project`.

### The browser shows a CORS error

- Call the gateway URL from Angular, not the API.
- Check `environment.ts`.

### LLM calls time out

- Pull a smaller model.
- Or set `Llm__Provider=Fake` to work offline.

### A prediction endpoint returns 503

- A file in `models/` is missing.
- Run the trainer.
