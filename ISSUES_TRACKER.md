# Issues Tracker: HireFlow

- The project has 38 issues in 8 milestones.
- Both pods build the 36 core issues.
- Pod A builds 2 variant issues of its own.
- `GITHUB_ISSUES.md` holds the full text of each issue.

## M1: Scaffold, Pipeline and Domain Model

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 1 | Complete the solution scaffold, branch rules and README | m1, infra | 3, 4 | Todo |
| 2 | Add the API Dockerfile and complete Docker Compose | m1, infra, docker | 18 | Todo |
| 3 | Make CI the gatekeeper for every PR | m1, infra, ci | 18, 8 | Todo |
| 4 | Build the domain model with the application status machine | m1, domain | 1, 2, 10 | Todo |
| 5 | Build the openings importer and the profile generator | m1, data | 2, 1 | Todo |

## M2: Database Design and Data

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 6 | Design the schema with EF Core migrations, constraints and seed data | m2, db | 5, 6 | Todo |
| 7 | Write funnel and weekly candidate views and procedures | m2, db | 5 | Todo |
| 8 | Store resume versions and feedback | m2, db | 5, 2 | Todo |

## M3: REST API

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 9 | Build the profile and resume upload API | m3, api, security | 6, 20 | Todo |
| 10 | Build openings search and the application tracker API | m3, api | 6 | Todo |
| 11 | Build the recruiter posting API and Razor admin | m3, api, mvc | 6 | Todo |
| 12 | Document the API with OpenAPI and add Razor admin pages | m3, api, mvc | 6 | Todo |

## M4: Security, Testing, Logging and Clean Code

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 13 | Add JWT authentication with refresh tokens and roles | m4, security | 7 | Todo |
| 14 | Add resource policies and mask personal data | m4, security | 7, 9, 20 | Todo |
| 15 | Add global error handling and structured logging | m4, quality, logging | 6, 9 | Todo |
| 16 | Reach 60% coverage and pass the Sonar quality gate | m4, testing, ci | 8 | Todo |
| 17 | Refactor importers and scoring to SOLID patterns | m4, design | 10 | Todo |

## M5: AI I - Train and Serve the Models

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 18 | Build the TF-IDF baseline and the skill classifier | m5, ai, ml | 21 | Todo |
| 19 | Train the explainable match model on feedback | m5, ai, ml | 21 | Todo |
| 20 | Serve match scores with "why" chips | m5, ai, api | 21, 6 | Todo |
| 21 | Turn on the model quality gate in CI | m5, ai, ci | 18, 21 | Todo |

## M6: Angular Front End

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 22 | Build the Angular shell with routing, guards, interceptors and Bootstrap | m6, frontend | 13, 14 | Todo |
| 23 | Build the profile builder and preferences | m6, frontend | 11, 14 | Todo |
| 24 | Build the weekly shortlist and the application board | m6, frontend | 14 | Todo |
| 25 | Build the recruiter shortlist view | m6, frontend | 14 | Todo |
| 26 | Write Angular unit tests for components and services | m6, frontend, testing | 15 | Todo |

## M7: Integration, Microservice and AI II

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 27 | Connect Angular to the backend end to end | m7, integration | 16 | Todo |
| 28 | Build the weekly planner service behind a YARP gateway | m7, microservices | 17 | Todo |
| 29 | Build honest resume tailoring with a diff and PDF output | m7, ai, llm, frontend | 21, 14 | Todo |
| 30 | Build AI-native preferences and prep guides | m7, ai, llm, frontend | 21, 14 | Todo |
| 31 | [Pod A] Add internship mode | m7, variant-a | 6, 14 | Todo |
| 32 | [Pod A] Add a first-resume helper | m7, variant-a | 21, 14 | Todo |

## M8: Production Readiness and Demo

| # | Title | Labels | Modules | Status |
|---|---|---|---|---|
| 33 | Build production images and the full Compose stack | m8, docker | 18 | Todo |
| 34 | Extend CI into a CI/CD pipeline | m8, ci, cd | 18 | Todo |
| 35 | Write Kubernetes manifests and run on kind or minikube | m8, k8s | 18 | Todo |
| 36 | Write the cloud architecture and cost plan | m8, cloud, docs | 19 | Todo |
| 37 | Run the OWASP Top 10 and LLM Top 10 security review | m8, security | 20 | Todo |
| 38 | Prepare the demo, runbook, AI usage log and retro | m8, docs, agile | 22 | Todo |
