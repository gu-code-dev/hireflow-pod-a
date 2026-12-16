# HireFlow

A career co-pilot for internships and jobs: clear matches, honest resumes, tidy applications.

> Galgotias University · .NET Full Stack capstone · Build, Understand, Defend

## Contents

- [The problem](#the-problem)
- [What you will build](#what-you-will-build)
- [Why not just ask a chatbot?](#why-not-just-ask-a-chatbot)
- [AI in this project](#ai-in-this-project)
- [Tech stack](#tech-stack)
- [Quick start](#quick-start)
- [Solution structure](#solution-structure)
- [Your pod's variant](#your-pods-variant)
- [Explore ideas](#explore-ideas)
- [Documents](#documents)
- [Course coverage](#course-coverage)

---

## The problem

- Students send one generic resume to dozens of openings.
- They track applications in their heads.
- They walk into interviews unprepared.
- HireFlow scores each opening against the student's profile and explains the score.
- It suggests a weekly shortlist, tailors honest resumes, tracks applications and builds prep guides.
- Students apply themselves. HireFlow never fills in job portal forms.

## What you will build

- **Profile builder:** Skills, projects and experience. A normaliser turns "ReactJS" into React.
- **Openings:** Recruiters post openings in the app. Public job-board feeds add more.
- **Clear match score:** Each opening shows matched skills, missing skills and one way to close a gap.
- **Weekly shortlist:** Ten suggested roles each week. Students swap, remove and approve them.
- **Honest resumes:** The app reorders and rewords facts from the profile only. Students see a diff first.
- **Tracker and prep:** A Kanban board for applications and a prep guide for each company.

## Why not just ask a chatbot?

- A chatbot cannot keep a verified profile or score hundreds of openings the same way each week.
- A chatbot cannot remember every application's status.
- A chatbot cannot stop a resume from claiming a skill the student lacks.
- In HireFlow, the database holds the facts.
- A trained model scores and explains matches. A planner service runs each week.
- The LLM only rewords facts. A check confirms each fact is in the profile.

---

## AI in this project

| Feature | Approach | Why this approach |
|---|---|---|
| Skill normalising | A dictionary, then ML.NET text classification for unknown variants | Clean skills improve every later step |
| Match score | Trained: TF-IDF baseline, then ML.NET FastTree on feedback | Feature contributions explain each score |
| Preferences from a sentence | AI call: LLM turns a sentence into a preferences form | LLMs handle messy sentences well |
| Resume tailoring | AI call: LLM rewords profile facts. A check rejects new facts. | Helpful wording without made-up content |
| Prep guide | AI call: LLM builds a guide from the job description | Saves hours of preparation |

- The LLM provider is a setting: Ollama (local and free), Azure OpenAI, OpenAI or a fake client.
- Tests and CI use the fake client. They need no key.
- Numbers come from the database or a trained model. The LLM never makes up a number.
- `AI_GUIDE.md` explains the models, the LLM calls and the AI-native UX rules.

## Tech stack

| Layer | Tools |
|---|---|
| Backend API | ASP.NET Core Web API on .NET 10 (LTS), controllers, Razor admin pages |
| Data | SQL Server 2022, EF Core, migrations, views, stored procedures |
| Validation and errors | FluentValidation, ProblemDetails, global exception middleware |
| Auth | JWT access tokens, refresh tokens, role and resource policies |
| Logging | Serilog with correlation ids |
| Messaging | RabbitMQ |
| Gateway | YARP reverse proxy |
| Machine learning | ML.NET, Microsoft.Extensions.ML |
| LLM | Microsoft.Extensions.AI (`IChatClient`) |
| Documents | QuestPDF (Community licence) for resume PDFs |
| Frontend | Angular 22, TypeScript, RxJS, signals, Bootstrap 5 |
| Tests | xUnit, Moq, WebApplicationFactory, Testcontainers, Jasmine, Karma |
| Quality | dotnet format, SonarCloud or SonarQube, coverlet |
| DevOps | Docker, Docker Compose, GitHub Actions, GHCR, Kubernetes (kind or minikube) |
| Cloud (design only) | Azure |

---

## Quick start

```bash
git clone https://github.com/gu-code-dev/hireflow-pod-a.git
cd hireflow-pod-a
cp .env.example .env                    # set local passwords

docker compose --profile infra up -d    # SQL Server, RabbitMQ, Ollama
dotnet build
dotnet test

cd web/hireflow-web
npm ci
npx ng serve                            # http://localhost:4200
```

- The repo starts as a scaffold.
- Every project exists, builds and passes its first tests.
- The issues add the features, one milestone at a time.
- The Compose `full` profile works after you add the Dockerfiles.
- `DEVELOPMENT_GUIDE.md` has the full setup.

## Solution structure

```
HireFlow.sln
src/
  HireFlow.Domain/            entities, value objects, rules, events
  HireFlow.Application/       services, DTOs, validators, interfaces
  HireFlow.Infrastructure/    EF Core, repositories, RabbitMQ, ML and LLM clients
  HireFlow.Api/               controllers, middleware, auth, Razor admin pages
  HireFlow.PlannerService/ weekly planner and notification service
  HireFlow.Gateway/           YARP gateway
  HireFlow.ML/                model input and output classes
  HireFlow.ML.Trainer/        console app that trains and checks models
tools/HireFlow.DataGen/       data importer and generator
tests/
  HireFlow.UnitTests/
  HireFlow.IntegrationTests/
web/hireflow-web/          Angular app
models/                  trained model files
data/                    sample data
deploy/k8s/              Kubernetes manifests
docs/                    plans, reviews and logs
```

---

## Your pod's variant

- This repository belongs to **Pod A**.
- Your variant: **Internship mode**. Stipend and duration filters, lighter prep guides and a first-resume helper.
- The other pod builds **Recruiter and placement cell** in its own repository.
- Both pods build the same core issues.

## Explore ideas

- **When:** Start only after faculty accept M6.
- **How many:** Pick at most two.

### Ideas

- Use local ONNX sentence embeddings for better matching.
- Build a mock interview question bank per company.
- Link skill gaps to course modules.
- Add placement analytics for the placement cell.

## Documents

| File | Use it for |
|---|---|
| `MILESTONES.md` | Key output, acceptance criteria and defense questions for each milestone |
| `POD_GUIDE.md` | Roles, ways of working, timeline and Q&A rules |
| `ISSUES_TRACKER.md` | All issues at a glance |
| `GITHUB_ISSUES.md` | Full text of each issue |
| `AI_GUIDE.md` | Trained models, LLM calls and AI-native UX rules |
| `CONTRIBUTING.md` | Branches, commits, PRs and coding rules |
| `DEVELOPMENT_GUIDE.md` | Setup and daily workflow |

## Course coverage

| Course modules | Where you use them |
|---|---|
| 1 to 2: C#, modern .NET | M1 domain model, data generator, async, LINQ, configuration |
| 3 to 4: Git, tooling | M1 branches, PR flow, CI, debugging exercises |
| 5: SQL | M2 schema, constraints, views, procedures, transactions, indexes |
| 6: ASP.NET Core, EF Core | M3 REST API, DTOs, versioning, concurrency, Razor admin |
| 7, 9, 10: Security, logging, SOLID | M4 JWT, policies, Serilog, patterns |
| 8: Testing | M4 onward, coverage gate in CI |
| 11 to 15: HTML, CSS, JS, TS, Angular | M6 Angular app and tests |
| 16 to 17: Integration, microservices | M7 end-to-end flow, PlannerService, gateway |
| 18: Docker, CI/CD, Kubernetes | M1 Compose and CI, M8 images, CD and Kubernetes |
| 19: Cloud | M8 cloud plan and cost |
| 20: OWASP | M4 and M8 security review, including the LLM Top 10 |
| 21: AI | M5 model training, M7 LLM features and AI-native UX |
| 22: Agile | Board, standups, PR reviews and retros |
