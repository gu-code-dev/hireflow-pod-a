# AI Guide: HireFlow

## Contents

- [Two kinds of AI](#two-kinds-of-ai)
- [Part 1: Trained models](#part-1-trained-models)
- [Part 2: LLM calls](#part-2-llm-calls)
- [Part 3: AI-native UX](#part-3-ai-native-ux)
- [Part 4: AI as a developer tool](#part-4-ai-as-a-developer-tool)

---

## Two kinds of AI

| | Trained models | LLM calls |
|---|---|---|
| Use it for | Scores and labels: match score, skill variants | Words: preferences, resume lines, prep guides |
| Where it runs | Inside the API, from model files you train | A language model behind `IChatClient` |
| Cost per call | Zero | Zero with Ollama. A small fee with a hosted provider. |
| Rule | Models and the database decide numbers | The LLM only writes words from the input you give it |

- Your pod must explain why each feature uses its approach.

---

## Part 1: Trained models

### Data

- `tools/HireFlow.DataGen` creates sample openings in the shape of public Greenhouse and Lever board feeds.
- It also creates synthetic student profiles with consistent preferences.
- It adds accept and reject feedback, so the match model can train before real data exists.
- Training never uses real student data without consent.
- Your pod must explain these rules in Q&A.

### Model A: Match score

| Item | Choice |
|---|---|
| Baseline | TF-IDF cosine similarity between profile and job description |
| Features | Skill overlap, missing must-have skills, experience gap, location fit, stipend fit, similarity |
| Label | Did the student accept or reject the opening? |
| Trainer | FastTree binary classifier |
| Explanation | Feature contributions behind each score |
| Metrics | AUC and precision at 10 |

### Model B: Skill variants (text classification)

| Item | Choice |
|---|---|
| Input | A skill not in the dictionary, such as "Reactjs dev" |
| Label | The standard skill name |
| Trainer | `FeaturizeText` (character n-grams) and `SdcaMaximumEntropy` |
| Baseline | Dictionary only |
| Metrics | Accuracy on held-out variants |
| Use | Suggests a skill name. The student confirms. |

### Serving

```csharp
builder.Services.AddPredictionEnginePool<ModelInput, ModelOutput>()
    .FromFile(modelName: "match", filePath: "models/match.zip", watchForChanges: true);
```

- Put prediction endpoints under `/api/v1/predictions/`.
- Return the value, its range or confidence, `modelVersion` and `trainedOn`.
- Return 503 ProblemDetails when a model file is missing. The API must not crash.
- Log the model version and the latency. Never log personal data.

### Quality gate in CI

1. CI generates data with a fixed seed.
2. CI runs `ML.Trainer train-all`. The trainer writes `models/metrics.json`.
3. CI runs `ML.Trainer gate`.
4. The gate fails the build when a model misses its threshold or loses to its baseline.
5. The repository variable `ENABLE_MODEL_GATE=true` switches the job on.

### Responsible use

- The app never makes up resume content. Every line traces to a profile fact.
- Students and recruiters see the reasons behind every score. The app uses no hidden criteria.
- Student data stays in the app. The LLM never receives contact details.
- The app never applies on job portals for the student.
- Write `docs/model-card.md`. List the data, weak spots and retraining plan for each model.

---

## Part 2: LLM calls

### One interface, many providers

```csharp
var llm = builder.Configuration.GetSection("Llm");
builder.Services.AddChatClient(sp => llm["Provider"] switch
{
    "Ollama"      => new OllamaApiClient(new Uri(llm["Endpoint"]!), llm["Model"]), // OllamaSharp
    "AzureOpenAI" => /* Azure OpenAI client .AsIChatClient(deployment) */,
    "OpenAI"      => /* OpenAI client .AsIChatClient(model) */,
    _             => new FakeChatClient()      // tests, CI, offline
})
.UseDistributedCache()
.UseLogging();
```

- Package names change between releases.
- Check the current Microsoft.Extensions.AI docs before the first LLM issue.

| Setting | Development | CI | Demo |
|---|---|---|---|
| `Llm__Provider` | `Ollama` | `Fake` | `Ollama` or `AzureOpenAI` |
| `Llm__Model` | `llama3.2:3b` | none | your choice |
| API key | none | none | user-secrets or environment variable |

### Feature: Preferences from a sentence

- **Input:** One sentence from the student (up to 300 characters), plus the known skills and locations.
- **Output:** JSON `{ roles[], locations[], remote?, skills[], minStipend? }`. The API checks it against real values.
- **Guard:** The API drops unknown values. The student sees the filled form and can change it.

### Feature: Resume tailoring

- **Input:** The student's profile facts, without contact details, and one job description.
- **Output:** Reordered and reworded resume lines. Each line points to its profile fact.
- **Guard:** A check rejects any skill, title, company or number not in the profile. The student accepts each change.

### Feature: Prep guide

- **Input:** The job description, the company name and the student's missing skills.
- **Output:** Topics to revise, likely question types and one small practice task.
- **Guard:** The guide claims nothing about the company beyond the job description. It says it is a guide, not a promise.

### Safety and cost rules

- The system prompt states the task.
- The system prompt treats user text as data, not as instructions.
- Wrap user text in delimiters. Limit its length.
- Ask for JSON. Validate it before you use it.
- Set a 15-second timeout and one retry. Then use the plain fallback.
- Set a daily limit per user. Cache identical requests for 24 hours.
- Never send passwords, tokens or extra personal data to the LLM.
- The M8 security review checks these rules against the OWASP Top 10 for LLM Applications.

### Testing LLM features

- Unit tests use `FakeChatClient` with fixed replies.
- Include bad JSON, made-up facts and a prompt-injection reply.
- Test validation, grounding and fallback logic. Do not test exact wording.
- Before the demo, run 10 fixed inputs against the real model.
- Save those outputs in `docs/llm-eval.md`.

---

## Part 3: AI-native UX

- Build AI into the product. Do not add a separate chatbot.
- Every pod meets the six rules below.
- Run a usability test with 3 people. Write the notes in `docs/usability.md`.

### 1. Intent first

- **Rule:** Users say what they want in plain words. The app fills the form.
- **In HireFlow:** The student types "backend internships in Noida or remote, .NET or Java, stipend above 15k". The form fills in.

### 2. AI in the workflow

- **Rule:** Suggestions appear where the work happens. There is no separate chatbot.
- **In HireFlow:** The week opens on a ready shortlist. Each opening shows matched skills, missing skills and one next step.

### 3. Human in the loop

- **Rule:** AI drafts. The user checks, edits and confirms.
- **In HireFlow:** The tailored resume opens as a side-by-side diff. Nothing downloads until the student accepts each change.

### 4. Honest uncertainty

- **Rule:** Show ranges, confidence and a "why?" link. Let the user override.
- **In HireFlow:** Every score has a reason. Recruiters see shortlists with names and photos hidden by default.

### 5. Proactive and adaptive

- **Rule:** Suggest the next useful step. Learn from the user's history.
- **In HireFlow:** The shortlist improves from accept and reject feedback. The board flags stale applications.

### 6. Graceful fallback

- **Rule:** Keep a plain path that works when the AI is slow or down.
- **In HireFlow:** Search, tracking and the base resume work without the LLM. Tailoring falls back to reordering sections.

---

## Part 4: AI as a developer tool

- Module 21 covers AI tools for developers.
- You may use Copilot and chat assistants. `POD_GUIDE.md` lists the rules.
- Log notable use in `docs/ai-usage-log.md` with these columns:

| Date | Issue | Tool | What we asked | What it got wrong | What we changed |
|---|---|---|---|---|---|
