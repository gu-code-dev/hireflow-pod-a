# HireFlow

A career co-pilot for internships and jobs: clear matches, honest resumes, tidy applications.

> Galgotias University · .NET Full Stack capstone · Build, Understand, Defend

## Contents

- [Start here](#start-here)
- [Words you will see](#words-you-will-see)
- [The problem](#the-problem)
- [What you will build](#what-you-will-build)
- [The final demo as a story](#the-final-demo-as-a-story)
- [Why not just ask a chatbot?](#why-not-just-ask-a-chatbot)
- [The big picture](#the-big-picture)
- [One request, step by step](#one-request-step-by-step)
- [AI in this project](#ai-in-this-project)
- [Tech stack](#tech-stack)
- [Your first day](#your-first-day)
- [Solution structure](#solution-structure)
- [How you work on an issue](#how-you-work-on-an-issue)
- [The road: 8 milestones](#the-road-8-milestones)
- [Your pod's variant](#your-pods-variant)
- [Explore ideas](#explore-ideas)
- [Documents](#documents)
- [Course coverage](#course-coverage)

---

## Start here

- This repo holds your pod's capstone project: **HireFlow**.
- Your pod builds it in 8 milestones, about one week each.
- Read this README first. It explains the words, the parts and your first day.
- Then read `POD_GUIDE.md` for roles and `CONTRIBUTING.md` for the PR rules.
- Then open issue #1 with your whole pod.

## Words you will see

- The word **project** has two meanings here. The table keeps them apart.

| Word | What it means | In this repo |
|---|---|---|
| Capstone project | The whole product your pod builds in 8 milestones | HireFlow |
| Repo (repository) | The GitHub folder that holds all code, docs and issues | `hireflow-pod-a` |
| Pod | Your team of 4 or 5 students. The pod shares this repo | Pod A |
| Solution | One `.sln` file that lists every .NET project | `HireFlow.sln` |
| .NET project | One folder with a `.csproj` file. It builds one part of the system | `src/HireFlow.Api` |
| Layer | A group of .NET projects with one job, such as rules or database | Domain, Application, Infrastructure, Api |
| Issue | One task with a why, steps, files, tests and a done list | #1 to #38 |
| Milestone | A group of issues for one week, with a Q&A at the end | M1 to M8 |
| Branch | Your own line of work. It keeps `dev` safe until review | `feature/issue-4-domain-model` |
| PR (pull request) | Your request to merge a branch into `dev` | Opened on GitHub |
| CI | GitHub Actions builds and tests every PR | The green or red check |
| Maintainer | The person who reviews and merges PRs | Faculty, later a student co-maintainer too |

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

## The final demo as a story

- At the end, your pod shows the panel this story:

1. A student types job preferences in one sentence.
2. This week's shortlist appears with "why" chips.
3. The student opens a tailored resume as a diff and accepts the changes.
4. The student downloads the PDF and moves the application across the board.
5. The student opens a prep guide.
6. A recruiter sees a shortlist with names hidden and a reason for each score.

## Why not just ask a chatbot?

- A chatbot cannot keep a verified profile or score hundreds of openings the same way each week.
- A chatbot cannot remember every application's status.
- A chatbot cannot stop a resume from claiming a skill the student lacks.
- In HireFlow, the database holds the facts.
- A trained model scores and explains matches. A planner service runs each week.
- The LLM only rewords facts. A check confirms each fact is in the profile.

---

## The big picture

```mermaid
flowchart LR
  U0(["Student"]) --> Web
  U1(["Recruiter"]) --> Web
  U2(["PlacementOfficer"]) --> Web
  U3(["Admin"]) --> Web
  Web["Angular web app"] --> GW["YARP gateway"]
  GW --> Api["HireFlow.Api"]
  GW --> Svc["HireFlow.PlannerService"]
  Api --> SQL[("SQL Server")]
  Api -- events --> MQ[["RabbitMQ"]] --> Svc
  Svc --> SQL2[("PlannerService database")]
  Api --> ML["trained ML.NET models"]
  Api --> LLM["LLM through IChatClient"]
```

- **Users** (Student, Recruiter, PlacementOfficer, Admin) open the Angular app in a browser.
- **The gateway** is the one front door. It sends each call to the right service.
- **HireFlow.Api** holds most features. It saves data in SQL Server.
- **HireFlow.PlannerService** is a separate service. It gets events through RabbitMQ.
- **Trained models** give numbers. **The LLM** helps only with words.

## One request, step by step

- This is the main path through the system. The end-to-end issue builds it.

1. The user starts at the profile form.
2. The call reaches `ProfilesController`.
3. The profile service runs the rules.
4. EF Core and SQL Server save the change.
5. The answer goes back to the profile page.

```mermaid
sequenceDiagram
  participant U as Student
  participant W as the profile form
  participant A as ProfilesController
  participant S as the profile service
  participant D as EF Core and SQL Server
  U->>W: fill and submit
  W->>A: HTTP call with JWT
  A->>S: call the use case
  S->>D: save
  D-->>S: saved
  S-->>A: result
  A-->>W: 201 Created
  W-->>U: show the result
```

## AI in this project

| Feature | Approach | Why this approach |
|---|---|---|
| Skill normalising | A dictionary, then ML.NET text classification for unknown variants | Clean skills improve every later step |
| Match score | Trained: TF-IDF baseline, then ML.NET FastTree on feedback | Feature contributions explain each score |
| Preferences from a sentence | AI call: LLM turns a sentence into a preferences form | LLMs handle messy sentences well |
| Resume tailoring | AI call: LLM rewords profile facts. A check rejects new facts. | Helpful wording without made-up content |
| Prep guide | AI call: LLM builds a guide from the job description | Saves hours of preparation |

- **Trained model:** you train it on data with ML.NET. It gives numbers, ranges and labels.
- **LLM call:** a language model turns words into fields or writes a sentence.
- The LLM provider is a setting: Ollama (local and free), Azure OpenAI, OpenAI or a fake client.
- Tests and CI use the fake client. They need no key.
- Numbers come from the database or a trained model. The LLM never makes up a number.
- `AI_GUIDE.md` explains the models, the LLM calls and the AI-native UX rules.

```mermaid
flowchart LR
  Q{"What does the feature need?"} -- a number or a label --> M["trained ML.NET model"]
  Q -- words --> L["LLM call"] --> C["your code checks the reply"]
```

## Tech stack

| Layer | Tools | What it does for you |
|---|---|---|
| Backend API | ASP.NET Core Web API on .NET 10 (LTS), controllers, Razor admin pages | Answers every request from the app |
| Data | SQL Server 2022, EF Core, migrations, views, stored procedures | Stores data and keeps it correct |
| Validation and errors | FluentValidation, ProblemDetails, global exception middleware | Rejects bad input with clear messages |
| Auth | JWT access tokens, refresh tokens, role and resource policies | Knows who you are and what you may do |
| Logging | Serilog with correlation ids | Records what happened, so you can find bugs |
| Messaging | RabbitMQ | Carries messages between services |
| Gateway | YARP reverse proxy | One front door for all services |
| Machine learning | ML.NET, Microsoft.Extensions.ML | Trains and runs your own models in C# |
| LLM | Microsoft.Extensions.AI (`IChatClient`) | Calls a language model for words, never numbers |
| Documents | QuestPDF (Community licence) for resume PDFs | Extra tool for this project |
| Frontend | Angular 22, TypeScript, RxJS, signals, Bootstrap 5 | The screens users see on phone and laptop |
| Tests | xUnit, Moq, WebApplicationFactory, Testcontainers, Jasmine, Karma | Prove the code works, on every PR |
| Quality | dotnet format, SonarCloud or SonarQube, coverlet | Check style, coverage and risky code |
| DevOps | Docker, Docker Compose, GitHub Actions, GHCR, Kubernetes (kind or minikube) | Build, ship and run the system the same way everywhere |
| Cloud (design only) | Azure | Where the system would run for real users |

---

## Your first day

1. **Install the tools**
   - Git, the .NET 10 SDK, Node.js 22 LTS and Docker Desktop.
   - Check with `dotnet --version`, `node --version` and `docker --version`.
2. **Get the code**
   - Run the clone commands below.
   - You should see the solution file and the `src` folder.
3. **Create your settings**
   - Copy `.env.example` to `.env`.
   - `.env` holds local passwords. Git never commits it.
4. **Start the databases**
   - Docker starts SQL Server, RabbitMQ and Ollama.
   - Wait until `docker compose ps` shows `healthy`.
5. **Build and test**
   - `dotnet build` should end with `0 Warning(s)` and `0 Error(s)`.
   - `dotnet test` should show every test as passed.
6. **Run the API**
   - Open http://localhost:5080/swagger.
   - You should see the Swagger page.
7. **Run the web app**
   - Open http://localhost:4200.
   - You should see the Angular start page.
8. **Pick your first issue**
   - Open the Issues tab. Start with #1 as a pod.
   - Read `CONTRIBUTING.md` before your first PR.

```bash
git clone https://github.com/gu-code-dev/hireflow-pod-a.git
cd hireflow-pod-a
cp .env.example .env                    # set local passwords

docker compose --profile infra up -d    # SQL Server, RabbitMQ, Ollama
docker compose ps                       # wait for "healthy"
dotnet build                            # expect 0 warnings, 0 errors
dotnet test                             # expect all tests passed

dotnet run --project src/HireFlow.Api        # terminal 1: http://localhost:5080/swagger

cd web/hireflow-web                       # terminal 2
npm ci
npx ng serve                            # http://localhost:4200
```

- The repo starts as a scaffold.
- Every .NET project exists, builds and passes its first tests.
- The issues add the features, one milestone at a time.
- The Compose `full` profile works after you add the Dockerfiles.
- `DEVELOPMENT_GUIDE.md` has the full setup and fixes for common problems.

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

- Each folder under `src/`, `tests/` and `tools/` is one **.NET project** with a `.csproj` file.
- The table shows the job of each one and what it may reference.

| .NET project | Its job | What goes inside | May reference |
|---|---|---|---|
| `HireFlow.Domain` | The business rules | Entities, value objects, enums, rules, events | Nothing |
| `HireFlow.Application` | The use cases | Services, DTOs, validators, interfaces | Domain |
| `HireFlow.Infrastructure` | Talks to the outside world | EF Core, repositories, RabbitMQ, ML and LLM clients | Application, ML |
| `HireFlow.Api` | Answers HTTP requests | Controllers, middleware, auth, Razor admin pages | Application, Infrastructure |
| `HireFlow.PlannerService` | Weekly planner and notification service | Message handlers, its own DbContext | Domain |
| `HireFlow.Gateway` | The single front door | YARP routes and clusters | Nothing |
| `HireFlow.ML` | Model input and output shapes | Input and output classes | Nothing |
| `HireFlow.ML.Trainer` | Trains and checks the models | Training commands, metrics, the quality gate | ML |
| `HireFlow.DataGen` | Makes and imports data | Import and generate commands | Domain |
| `HireFlow.UnitTests` | Fast tests with no database | xUnit and Moq tests | Domain, Application |
| `HireFlow.IntegrationTests` | Tests with a real API and database | WebApplicationFactory and Testcontainers tests | Api |

```mermaid
flowchart TB
  Api["HireFlow.Api"] --> App["HireFlow.Application"]
  Api --> Infra["HireFlow.Infrastructure"]
  Infra --> App
  App --> Dom["HireFlow.Domain"]
  Infra --> MLp["HireFlow.ML"]
  Trainer["HireFlow.ML.Trainer"] --> MLp
  Svc["HireFlow.PlannerService"] --> Dom
```

- Arrows point from the user to the used .NET project.
- `HireFlow.Domain` has no arrows out. It must stay free of EF Core, HTTP and other .NET projects.

---

## How you work on an issue

```mermaid
flowchart LR
  A["Pick an issue"] --> B["Create a branch from dev"]
  B --> C["Code + tests"] --> D["Run build, format, tests"]
  D --> E["Open a PR to dev"] --> F{"CI green?"}
  F -- no --> C
  F -- yes --> G["Maintainer reviews"] --> H{"Changes asked?"}
  H -- yes --> C
  H -- no --> I["Merge into dev"] --> J["Close the issue"]
```

1. Assign the issue to yourself on GitHub.
2. Create the branch named in the issue: `git switch dev && git pull && git switch -c <branch>`.
3. Write the code and the tests. Commit in small steps.
4. Run `dotnet build`, `dotnet format` and `dotnet test` before you push.
5. Open a PR to `dev`. Write `Closes #<number>` in the description.
6. Fix any red CI check and any review comment.
7. The maintainer merges. GitHub closes the issue.

## The road: 8 milestones

```mermaid
flowchart LR
  M1["M1 Scaffold"] --> M2["M2 Database"] --> M3["M3 REST API"] --> M4["M4 Security and tests"]
  M4 --> M5["M5 AI models"] --> M6["M6 Angular"] --> M7["M7 Integration and AI"] --> M8["M8 Production and demo"]
```

| Milestone | You build | You have at the end |
|---|---|---|
| M1 | Scaffold, Pipeline and Domain Model | A layered solution in Docker and CI, a careers domain model, an openings importer and a skill normaliser. |
| M2 | Database Design and Data | A clean schema for profiles, openings, applications, resumes and feedback, with funnel reports. |
| M3 | REST API | A documented API for profiles, resumes, openings, the tracker and recruiter postings. |
| M4 | Security, Testing, Logging and Clean Code | A secure, tested and observable backend that passes the quality gate. |
| M5 | AI I - Train and Serve the Models | An explainable match model and a skill classifier, served by the API and checked in CI. |
| M6 | Angular Front End | A responsive Angular app for students and recruiters. |
| M7 | Integration, Microservice and AI II | A weekly planner service, honest resume tailoring with PDFs, and AI-native preferences and prep. |
| M8 | Production Readiness and Demo | Images, CI/CD, local Kubernetes, a cloud plan, a security review and the final demo. |

- `MILESTONES.md` lists the acceptance criteria and defense questions for each milestone.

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

<!-- Verified clean clone, .NET 10 build, tests, format, and Domain isolation for M1 Issue #1. -->
