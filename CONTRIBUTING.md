# Contributing: HireFlow

## Contents

- [Branches](#branches)
- [Commits](#commits)
- [Pull requests](#pull-requests)
- [C# coding rules](#c-coding-rules)
- [Logging rules](#logging-rules)
- [Angular coding rules](#angular-coding-rules)
- [Tests](#tests)
- [Definition of done](#definition-of-done)

---

## Branches

| Branch | Use | Who merges |
|---|---|---|
| `main` | Accepted milestones only | Faculty |
| `dev` | Work for the current milestone | A maintainer: faculty, or the student maintainer from M3 |
| `feature/issue-N-short-name` | One issue | A maintainer, after review |
| `fix/issue-N-short-name` | One bug fix | A maintainer, after review |

- Branch rules protect `main` and `dev`.
- Nobody pushes to them directly.
- Every PR needs passing CI and approvals. `POD_GUIDE.md` gives the numbers.

## Commits

- Use Conventional Commits.
- Add the issue number at the end.

```
feat(match): add TF-IDF similarity baseline (#17)
test(resume): reject lines with skills not in the profile (#33)
fix(auth): rotate refresh token on use (#13)
chore(ci): add model quality gate (#21)
docs(cloud): add Azure cost estimate (#34)
```

- Keep commits small. Put one idea in each commit.
- For pair work, add `Co-authored-by:` lines.

## Pull requests

- Target `dev`.
- Fill in the PR template.
- Write `Closes #N` in the description.
- Keep each PR under about 400 changed lines. Split larger work.
- Add screenshots or a short GIF for UI changes.
- Add the Swagger request for API changes.
- Say which parts used AI help and what you changed.
- Answer every review comment with a change or a reason.

---

## C# coding rules

- Follow the .NET naming rules:
  - `PascalCase` for types and members
  - `camelCase` for locals and parameters
  - `_camelCase` for private fields
  - `I` at the start of interface names
  - `Async` at the end of async method names
- Keep nullable reference types on. Leave no warnings in the build.
- Use file-scoped namespaces. Put one public type in each file.
- Keep controllers thin: validate, call a service, map the result.
- Return DTOs from the API, never entities.
- Validate every write with FluentValidation.
- Throw domain exceptions, such as `InvalidStatusTransitionException` or `FabricatedContentException`.
- The global middleware turns domain exceptions into ProblemDetails.
- Never catch an exception and hide it.
- Use `async` all the way. Never call `.Result` or `.Wait()`.
- Use `decimal` for money.
- Use `DateOnly` or UTC `DateTimeOffset` for dates.
- Avoid hard-coded numbers and strings. Use constants, enums or options.
- Read settings with the options pattern.
- Keep secrets in user-secrets or environment variables only.

## Logging rules

- Use structured properties, for example:

```csharp
_logger.LogInformation("Application {ApplicationId} moved to {Status}", application.Id, application.Status);
```

- Pick the right level:
  - Debug: detail for developers
  - Information: business events
  - Warning: problems you handled
  - Error: failures
- Never log these:
  - passwords and tokens
  - names
  - phone numbers
  - email addresses
  - resume text
  - LLM prompts that contain user text

## Angular coding rules

- Use standalone components.
- Keep each component and its spec in one folder.
- Type everything. Never use `any`.
- Keep state in services, with signals or a BehaviorSubject.
- Keep components focused on display.
- Use the `async` pipe or `takeUntilDestroyed` to avoid leaks.
- Use reactive forms for any form with validation.
- Put all user-facing text in the translation files.

---

## Tests

- Every bug fix adds a test that fails before the fix.
- Name unit tests `Method_State_ExpectedResult`, for example `Tailor_LineWithUnknownSkill_RejectsLine`.
- Integration tests use Testcontainers. They never touch the shared dev database.
- Never delete or skip a failing test to make CI pass.
- Fix the code, or tell the maintainer.

## Definition of done

- The work meets the acceptance criteria in the issue.
- Tests exist, and CI passes.
- A code owner approves the PR, and a maintainer merges it into `dev`.
- You update the docs or Swagger examples when behaviour changes.
- You can explain every line in Q&A.
