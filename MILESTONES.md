# Milestones: HireFlow

## How milestones work

- The project has 8 milestones.
- Plan one week for each milestone.
- For a 4-week capstone, pair them: M1+M2, M3+M4, M5+M6, M7+M8.
- Each milestone ends with a Q&A.
- Faculty can ask any member any defense question about any code in the repo.

---

## M1: Scaffold, Pipeline and Domain Model

- **Week:** 1
- **Course modules:** 1 to 4 (C#, modern .NET, Git, tooling) and 18 (Docker, CI)
- **Issues:** #1 to #5

### Key output

- A layered solution in Docker and CI, a careers domain model, an openings importer and a skill normaliser.

### Acceptance criteria

- [ ] Domain classes cover Profile, Skill, Experience, Opening, Application and WeeklyPlan.
- [ ] The application status machine allows only valid moves.
- [ ] The importer reads openings from a sample feed.
- [ ] The skill normaliser uses a dictionary.
- [ ] `docker compose --profile infra up -d` starts SQL Server, RabbitMQ and Ollama.
- [ ] All three containers report healthy.
- [ ] CI builds the code, checks the format and runs all tests on every PR to `dev`.
- [ ] Branch rules protect `main` and `dev`.
- [ ] At least 15 unit tests cover the domain rules.

### Defense questions

1. Which status moves does the machine block? Why?
2. How does your normaliser handle "ReactJS", "React.js" and "react"?
3. How does your generator create realistic preferences?
4. Walk through the solution layers. Why does Domain not reference Infrastructure?
5. Explain the multi-stage Dockerfile. What goes into the final image?

---

## M2: Database Design and Data

- **Week:** 2
- **Course modules:** 5 (SQL) and 2 (file handling)
- **Issues:** #6 to #8

### Key output

- A clean schema for profiles, openings, applications, resumes and feedback, with funnel reports.

### Acceptance criteria

- [ ] A unique index covers (StudentId, OpeningId) on applications.
- [ ] The database has `vw_ApplicationFunnel` and `sp_WeeklyPlanCandidates`.
- [ ] Skills link to profiles with a proficiency level.
- [ ] EF Core migrations create the full schema on an empty database.
- [ ] `docs/query-plans.md` shows the two heaviest queries before and after indexing.
- [ ] `docs/er-diagram.png` shows the full schema.

### Defense questions

1. Why does the database enforce uniqueness, and not only the code?
2. What does the weekly candidates procedure leave out? Why there?
3. How would you store resume versions?
4. Show how your schema reaches 3NF. Where did you denormalise, and why?
5. Read the plan of your heaviest query. What changed after indexing?

---

## M3: REST API

- **Week:** 3
- **Course modules:** 6 (ASP.NET Core, EF Core, REST, versioning, concurrency, MVC)
- **Issues:** #9 to #12

### Key output

- A documented API for profiles, resumes, openings, the tracker and recruiter postings.

### Acceptance criteria

- [ ] Profile and resume upload check every file.
- [ ] Openings search supports filters.
- [ ] Tracker endpoints use the status machine.
- [ ] Recruiters post openings. Razor admin pages manage companies.
- [ ] Each endpoint uses the right verb and status code (201, 204, 400, 404, 409, 422).
- [ ] Requests and responses use DTOs. The API never returns an entity.
- [ ] FluentValidation checks every write.
- [ ] Every error comes back as ProblemDetails.
- [ ] Swagger UI shows examples and error responses for each endpoint.

### Defense questions

1. How do you check an uploaded resume?
2. Why does the tracker return 409 for an invalid move?
3. How does a recruiter posting differ from an imported opening?
4. Trace one request through the middleware, from Kestrel to the controller and back.
5. Why version the API? What counts as a breaking change?

---

## M4: Security, Testing, Logging and Clean Code

- **Week:** 4
- **Course modules:** 7 (security), 8 (testing), 9 (logging) and 10 (SOLID, patterns)
- **Issues:** #13 to #17
- **Checkpoint:** Assessment 3

### Key output

- A secure, tested and observable backend that passes the quality gate.

### Acceptance criteria

- [ ] The app has Student, Recruiter, PlacementOfficer and Admin roles.
- [ ] Students see only their own data.
- [ ] Recruiters see only applicants to their own openings.
- [ ] Logs mask personal data.
- [ ] Login returns a 15-minute JWT and a refresh token.
- [ ] Each refresh rotates the token. Reuse of an old token ends the session.
- [ ] Global middleware catches errors. No stack trace reaches the client.
- [ ] Serilog writes structured logs with a correlation id. Logs mask private data.
- [ ] Unit tests use xUnit and Moq.
- [ ] Integration tests use WebApplicationFactory and Testcontainers.
- [ ] CI reports at least 60% line coverage on Application and Api.
- [ ] The Sonar quality gate passes with no blocker or critical issue.

### Defense questions

1. Show a log line before and after masking.
2. Show a Moq test. What does it check that a plain assert cannot?
3. Pick one SOLID principle. Show the code before and after.
4. Walk through the refresh-token flow. How do you stop a stolen refresh token?
5. Why use Testcontainers and not the EF Core in-memory provider?
6. What does 60% coverage not tell you?

---

## M5: AI I - Train and Serve the Models

- **Week:** 5
- **Course modules:** 21 (AI), 2 (async, configuration) and 8 (testing)
- **Issues:** #18 to #21

### Key output

- An explainable match model and a skill classifier, served by the API and checked in CI.

### Acceptance criteria

- [ ] FastTree on feedback beats the TF-IDF baseline on precision at 10.
- [ ] Feature contributions appear as "why" chips.
- [ ] The skill classifier beats the dictionary alone.
- [ ] The trainer splits data by time.
- [ ] Each model beats a simple baseline.
- [ ] The trainer writes all metrics to `models/metrics.json`.
- [ ] The API serves models through `PredictionEnginePool`.
- [ ] Each prediction shows a range or confidence and the model version.
- [ ] CI retrains on generated data and fails if a metric drops below its threshold.

### Defense questions

1. What are the top three features? Do they make sense?
2. How do you stop the model from learning unfair signals?
3. What does a student with no feedback see?
4. Why split the data by time? What would a random split hide?
5. How does `PredictionEnginePool` handle many requests? How do you roll back a bad model?

---

## M6: Angular Front End

- **Week:** 6
- **Course modules:** 11 to 15 (HTML, CSS, JavaScript, TypeScript, Angular, Angular testing)
- **Issues:** #22 to #26
- **Checkpoint:** Assessment 4

### Key output

- A responsive Angular app for students and recruiters.

### Acceptance criteria

- [ ] The profile builder uses skill chips.
- [ ] The weekly shortlist supports swap and remove.
- [ ] The application board is a Kanban board.
- [ ] Recruiters have a shortlist view.
- [ ] The app uses standalone components, lazy routes and role guards.
- [ ] An HTTP interceptor adds the token and refreshes it once on a 401.
- [ ] Reactive forms use at least two custom validators.
- [ ] The layout works at 360 px width, with ARIA labels and keyboard support.
- [ ] Jasmine and Karma tests cover at least 4 components and 3 services.

### Defense questions

1. How does the board stop invalid moves?
2. How do you hide names in the recruiter view?
3. Show a signal you used. Why not a BehaviorSubject?
4. Where do you unsubscribe? Where is it not needed? Why?
5. How does your interceptor avoid a loop when the refresh call itself returns 401?

---

## M7: Integration, Microservice and AI II

- **Week:** 7
- **Course modules:** 16 (integration), 17 (microservices) and 21 (LLM features, AI-native UX)
- **Issues:** #27 to #32

### Key output

- A weekly planner service, honest resume tailoring with PDFs, and AI-native preferences and prep.

### Acceptance criteria

- [ ] PlannerService builds shortlists each week and publishes `ShortlistReady`.
- [ ] Resume tailoring passes the fabrication check and shows a diff.
- [ ] QuestPDF writes the resume PDF.
- [ ] Preferences and prep guides work through `IChatClient`.
- [ ] Angular calls only the YARP gateway.
- [ ] Environment files exist for Development, Staging and Production.
- [ ] An error interceptor shows ProblemDetails from any service in one consistent way.
- [ ] Services publish messages after commit. Consumers handle duplicate messages safely.
- [ ] A dead-letter queue holds messages that fail 3 times.
- [ ] LLM calls go through `IChatClient` with a timeout, retry, daily limit, cache and fallback.
- [ ] Tests and CI use a fake LLM client.
- [ ] The app meets the AI-native UX rules in `AI_GUIDE.md`.
- [ ] `docs/usability.md` holds notes from a usability test with 3 people.
- [ ] Your pod's variant issues are complete.

### Defense questions

1. What happens if the planner fails halfway through the weekly run?
2. Show your check catching a made-up skill.
3. What personal data reaches the LLM? Why only that?
4. Why is this a separate service? What did the split cost you?
5. Show your system prompt. How does it handle user text that says "ignore previous instructions"?
6. Which AI-native UX rule was hardest? What did your usability test show?

---

## M8: Production Readiness and Demo

- **Week:** 8
- **Course modules:** 18 (Docker, CI/CD, Kubernetes), 19 (cloud), 20 (OWASP) and 22 (Agile)
- **Issues:** #33 to #38
- **Checkpoint:** Assessment 5 and the capstone panel

### Key output

- Images, CI/CD, local Kubernetes, a cloud plan, a security review and the final demo.

### Acceptance criteria

- [ ] A CronJob runs the weekly planner.
- [ ] The security review tests personal data in prompts and made-up content.
- [ ] Every service and the Angular app have multi-stage images.
- [ ] Images run as non-root. Each .NET image stays under 250 MB.
- [ ] One Compose command starts the whole system with health checks.
- [ ] GitHub Actions builds, tests, scans and pushes images to GHCR on merge to `main`.
- [ ] A manual approval guards the staging deploy.
- [ ] Kubernetes manifests run the system on kind or minikube.
- [ ] `docs/cloud-architecture.md` shows the diagram, the services and the monthly cost.
- [ ] `docs/security-review.md` covers the OWASP Top 10 and the OWASP Top 10 for LLM Applications.
- [ ] `docs/ai-usage-log.md` is complete.
- [ ] The pod gives a 15-minute demo with a code walkthrough.

### Defense questions

1. How would the planner run for 5,000 students?
2. Which managed services did you pick for files and messaging? Why?
3. Why does your image run as non-root? How did you set it up?
4. What is the difference between a Deployment and a Pod?
5. What do your CronJobs do? Who finds out when one fails?
6. Pick two OWASP findings. Show the fix in code.
