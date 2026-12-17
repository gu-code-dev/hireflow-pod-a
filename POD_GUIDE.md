# Pod Guide: HireFlow

## Contents

- [What is a pod?](#what-is-a-pod)
- [Pod members](#pod-members)
- [Roles](#roles)
- [How to work on an issue](#how-to-work-on-an-issue)
- [Sprint timeline](#sprint-timeline)
- [Q&A sessions](#qa-sessions)
- [Daily standup](#daily-standup)
- [PR review checklist](#pr-review-checklist)
- [AI usage policy](#ai-usage-policy)
- [Project board](#project-board)
- [Git quick reference](#git-quick-reference)

---

## What is a pod?

- A pod is a team of 3 to 5 students.
- Your pod builds one repository together, like a small product team.
- Two pods build HireFlow. Each pod has its own repository.
- Pod A builds the **Internship mode** variant.
- Pod B builds the **Recruiter and placement cell** variant.
- Both pods share the problem and the core issues, but not the code.

## Pod members

| Role | Name | HCL ID | GitHub username |
|---|---|---|---|
| Faculty (maintainer for all milestones) | TBD | - | TBD |
| Contributor | TBD | TBD | TBD |
| Contributor | TBD | TBD | TBD |
| Contributor | TBD | TBD | TBD |
| Contributor | TBD | TBD | TBD |
| Contributor (pods of 5) | TBD | TBD | TBD |

### Maintainer turns

| Milestones | Maintainers |
|---|---|
| M1 and M2 | Faculty |
| M3 and M4 | Faculty and TBD |
| M5 and M6 | Faculty and TBD |
| M7 and M8 | Faculty and TBD |

---

## Roles

### Faculty (maintainer and product manager)

- Is a maintainer for the whole course.
- Reviews, approves and merges every PR in M1 and M2.
- From M3, shares the maintainer role with one student.
- From M3, spot-checks PRs and reviews the student maintainer's own PRs.
- Picks the student maintainer after each defense, from the signs below.
- Owns the milestones. Accepts or rejects each milestone.
- Merges `dev` into `main` once per milestone.
- Runs a Q&A every 2 to 3 days.
- Runs a defense at the end of each milestone.

### Student maintainer (from M3, changes every 2 milestones)

- Shares the maintainer role with faculty.
- Reviews every PR first.
- Approves and merges PRs into `dev` after review and green CI.
- Fixes merge conflicts on `dev`.
- Keeps the project board up to date.
- Runs the daily standup thread.
- Never approves or merges their own PR. Faculty reviews it.
- In pods of 3 or 4, the student maintainer also writes code.
- In pods of 5, the student maintainer writes no PRs during their turn.
- Turns: M3 and M4, M5 and M6, M7 and M8.
- Faculty takes the role back after a merge with red CI or no review.
- Faculty also takes it back after a week with no reviews.

### How to earn the student maintainer role

| Sign | What faculty checks on GitHub |
|---|---|
| You ship steady work | 3 or more merged PRs, with tests, in at least 2 layers |
| You review with care | 5 or more useful review comments on teammates' PRs |
| You keep CI green | Your PRs pass CI. You fix red builds fast. |
| You show up | A standup post every day, and quick replies to comments |
| You understand the code | A strong answer at the last milestone defense |

### Code owners

- `.github/CODEOWNERS` lists the maintainers of this repo.
- GitHub asks the code owners to review every PR.
- A PR merges only after a code owner approves it.
- Faculty is always a code owner.
- Faculty adds the student maintainer at the start of each turn.

### Contributors

- Pick up any open issue.
- Nobody owns one layer for the whole project.
- Each contributor merges at least one backend, one frontend, one AI and one DevOps issue.
- Review each other's PRs.
- Be ready to explain any code in the repo, not only your own.

---

## How to work on an issue

- For each issue, your pod picks one of two ways to work.

### Option A: Competitive PRs

- Use this for small, clear issues, such as a validator, a component or a test suite.

1. Two or more contributors build the same issue on their own.
2. Each one uses a branch named `feature/issue-N-short-name-yourname`.
3. Each one opens a PR to `dev`.
4. Everyone reviews all the competing PRs.
5. The maintainer merges the best PR.
6. The maintainer closes the others with a note on what the pod learned.

### Option B: Collaborative PR

- Use this for large issues, such as the auth flow, model training or a microservice.

1. Agree on the design in a short call.
2. Write the design in the issue.
3. Work on one branch: `feature/issue-N-short-name`.
4. Split the work.
5. Add a co-author line to each shared commit: `Co-authored-by: Name <email>`.
6. Open one PR. The others review it.

### Approvals

- Every PR needs one approval from a code owner: faculty or the student maintainer.
- Pods of 4 or 5 also need one approval from another contributor.
- In M1 and M2, faculty approves and merges every PR.
- From M3, faculty or the student maintainer merges.

---

## Sprint timeline

| Week | Milestone | Issues |
|---|---|---|
| 1 | M1: Scaffold, Pipeline and Domain Model | #1 to #5 |
| 2 | M2: Database Design and Data | #6 to #8 |
| 3 | M3: REST API | #9 to #12 |
| 4 | M4: Security, Testing, Logging and Clean Code | #13 to #17 |
| 5 | M5: AI I - Train and Serve the Models | #18 to #21 |
| 6 | M6: Angular Front End | #22 to #26 |
| 7 | M7: Integration, Microservice and AI II | #27 to #30, variant #31 to #32 |
| 8 | M8: Production Readiness and Demo | #33 to #38 |

- Running a 4-week capstone? Pair M1 with M2, M3 with M4, and so on.
- The batch already knows Modules 1 to 17, so the early milestones move fast.
- M1 and M8 match the Docker, CI/CD, cloud and OWASP lessons in Modules 18 to 21.

## Q&A sessions

- Faculty runs a Q&A every 2 to 3 days.
- Faculty runs a defense at the end of each milestone.
- Faculty picks any member and asks any question from `MILESTONES.md`.
- Faculty may also ask about any line of code.
- "My teammate wrote that" does not count as an answer.
- Faculty accepts a milestone only when every member answers at least one question well.

## Daily standup

- Post in the pod channel by 10 am.
- Answer three questions:

1. What did I finish yesterday? Add the PR or issue link.
2. What am I doing today?
3. What blocks me?

## PR review checklist

- Pull the branch. Check each point before you approve.

- [ ] It builds and runs on your machine (`docker compose --profile infra up -d`, `dotnet run`, `ng serve`).
- [ ] `dotnet test` and `npx ng test --watch=false` pass.
- [ ] `dotnet format --verify-no-changes` passes.
- [ ] New code has tests. Coverage did not drop.
- [ ] The PR adds no secrets, keys or connection strings.
- [ ] Validation, errors and logging follow `CONTRIBUTING.md`.
- [ ] The PR links the issue and meets its acceptance criteria.
- [ ] The author understands any AI-written code and notes it in the PR.

---

## AI usage policy

### You may use Copilot, ChatGPT, Claude or similar tools to:

- Write boilerplate, such as DTOs, mappings and test scaffolds.
- Explain errors and concepts.
- Suggest refactoring ideas and test cases.

### You may not:

- Merge AI output that you cannot explain line by line.
- Let an AI tool make a design choice that you cannot defend.
- Paste secrets, keys or real personal data into an AI tool.

### Record your AI use

- Note AI help in the PR description.
- Add notable use to `docs/ai-usage-log.md`: the prompt, the output and what you fixed.
- The Q&A checks that you understand the code.

## Project board

- **Name:** HireFlow Sprint Board
- **Columns:** Todo, In Progress, In Review, Done
- To pick up an issue, assign yourself. Move the card to In Progress.
- Open a PR with `Closes #N`. Move the card to In Review.
- After the merge, move the card to Done.

## Git quick reference

```bash
git switch dev && git pull
git switch -c feature/issue-10-short-name

# work, then commit
git add -p
git commit -m "feat(scope): what changed (#10)"
git push -u origin feature/issue-10-short-name

# stay up to date
git fetch origin && git rebase origin/dev
```
