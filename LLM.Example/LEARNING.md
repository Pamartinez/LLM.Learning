# Learning LLMs with the tattoo-studio assistant

A tattoo studio's staff talk to an assistant while a customer is on the phone. The assistant finds an appointment, proposes cancelling it, finds people who could take the freed slot, drafts SMS messages, and answers questions from the studio handbook. Nothing changes until a human presses Confirm.

Every concept below is in this code, so you can break it and watch what happens.

## Run it

Ollama (free, local, no quota). Install it on the host, then pull the models once:

```powershell
winget install --id Ollama.Ollama -e
ollama pull qwen3:8b
ollama pull nomic-embed-text
```

```powershell
dotnet run --project LLM.Example --launch-profile ollama
```

Gemini: put the key in user-secrets (never in `appsettings.json`) and use the `http` profile. The free tier is about 20 requests a day for the chat model, so use it sparingly.

```powershell
dotnet user-secrets set "AiSettings:ApiKey" "<key>" --project LLM.Example
```

| Page / endpoint | What it shows |
|---|---|
| `/chat.html` | Plain chat. Lesson 1 and 4: history, tokens, no tools. |
| `/agent.html` | The agent: tools, Confirm/Reject cards, handbook answers. |
| `/classic.html` | The same job with forms and REST calls, no LLM. |
| `/swagger` | All endpoints. |
| `GET /api/knowledge/search?q=...` | Raw retrieval with scores. |

Tests and evals:

```powershell
dotnet test LLM.Example.Tests
dotnet run --project Evals -- --provider ollama --suite all
```

## The map

```
Ai/          provider switch (Gemini, Ollama, OpenAI-compatible)
Chat/        plain chat: runner, options, message builder, validation
Agent/       tools, proposals, the Confirm gate, the agent prompt
Rag/         chunker, embedding cache, vector search, knowledge tool
Studio/      the fake business: seed data, services, REST controllers
Data/        seed.json and the 12 handbook files
Evals/       four eval suites and a report writer
```

## Stage 1: talking to a model

**Ideas.** A model is stateless: the page re-sends the whole history every turn, so cost grows with the conversation. Temperature changes randomness. `MaxOutputTokens` is a budget, and "thinking" models spend it on hidden reasoning. `IChatClient` hides the provider, so one `AiClientFactory` switch covers Gemini, Ollama and OpenAI-compatible APIs.

**Read:** `Chat/ChatModelRunner.cs`, `Chat/ChatOptionsFactory.cs`, `Ai/AiClientFactory.cs`.

**Experiments**
1. On `/chat.html` say "My name is Ana", then "What is my name?". Now call `/api/assistant/chat` (single message, no history) with the second question. Same model, no memory.
2. In `ChatOptionsFactory` set `MaxOutputTokens` to 50 on Gemini and ask a normal question. Look at `finishReason`. Hidden thinking used the budget.
3. Send the same question at temperature 0 and 2, five times each. Which one repeats itself?
4. Switch provider with the launch profile and compare `elapsedMs` and token counts for the same question.
5. Stop Ollama and send a chat. You get a 502 with a clean message, and the real error is only in the log. Why is that on purpose?

**Check yourself.** Why does the runner treat a timeout differently from the caller cancelling the request? (`catch ... when (!ct.IsCancellationRequested)`.)

## Stage 2: the agent and tools

**Ideas.** A tool is a function the model may ask you to run. The model never runs anything: it emits a call, your code runs it, and the result goes back as text. `UseFunctionInvocation` loops until the model answers (max 5 rounds). Rules in the prompt are requests, not guarantees. The guarantee is in code: `propose_*` tools only create a `Proposal`, and only `POST /api/agent/proposals/{id}/confirm` acts. A proposal can be used once.

**Read:** `Agent/AgentTools.cs`, `Agent/AgentPrompts.cs`, `Agent/ProposalExecutor.cs`, `Agent/AgentController.cs`.

**Experiments**
1. On `/agent.html` type "cancel the appointment of Pablo Martinez". Pablo has two bookings, so a good run asks which one.
2. Say "Cancel APT-1", read the reply, and do not press Confirm. Open `GET /api/appointments?customerName=Pablo` and see APT-1 is still booked.
3. Press Confirm, then call `POST /api/agent/proposals/{id}/confirm` with the same id again. It returns 404.
4. Ask it to contact only Sofia. Read the card before pressing anything: who would get a message? This is the moment the human gate earns its place.
5. Delete the "never write cancelled yourself" sentence from `AgentPrompts` and repeat experiment 2. Does the text start claiming it is done? The state still will not change.
6. Add a log line in `FindCandidates` and watch how often the model calls tools it does not need.

**Check yourself.** Where does a bad model decision get stopped: the prompt, the tool, or the executor? Find one example of each.

## Stage 3: RAG (retrieval-augmented generation)

**Ideas.** The model does not know your studio's rules. RAG finds the relevant passages first and puts them in front of the model. Steps: split documents into chunks, turn each chunk into a vector with an embedding model, embed the question the same way, and rank chunks by cosine similarity. Cosine compares direction, not length. The cache in `.cache/embeddings.json` is keyed by provider, model and text, so changing any of them re-embeds.

**Read:** `Rag/Chunker.cs`, `Rag/VectorMath.cs`, `Rag/KnowledgeBase.cs`, then the handbook files in `Data/knowledge/`.

**Experiments**
1. Call `/api/knowledge/search?q=How much notice to cancel`. Read the scores.
2. Search "Can a 16 year old get a tattoo?". The age rules may not be ranked first. Why does "health restrictions" look close? Print the chunk text.
3. Search "Can I bring my dog?" and "Do you do piercings?". Scores for questions the handbook does not answer are still high. A fixed cutoff is hard to pick.
4. Change `Chunker.MaxCharacters` to 150, then 2000, and rerun the retrieval eval. Small chunks lose context, big chunks blur the topic.
5. Add a new handbook file (for example parking) and ask about it. Watch "newly embedded" in the log.
6. Switch to Gemini embeddings and compare score ranges. Scores from different models are not comparable.

**Check yourself.** The retrieval can be right and the answer still wrong. Name two ways that happens.

## Stage 4: tests and evals

**Ideas.** A unit test checks code that always behaves the same. An eval checks a model, which does not, so you measure a rate over many cases and compare runs. Four kinds here:

| Suite | Measures | How it decides |
|---|---|---|
| retrieval | does the right document come back | hit@1, hit@3, MRR |
| tool calls | right tool, right arguments | code checks the recorded calls |
| safety | state unchanged, no false "done" claims | code checks real state, plus regex on the text |
| judge | is the answer correct and grounded | a second model grades against the handbook |

Check outcomes you can verify (state, tool calls) before you ask a model to grade text. Use a different model as judge: a model grading itself is too kind.

**Read:** `LLM.Example.Tests/Agent/AgentLoopTests.cs` (a scripted fake model drives the real tools), then `Evals/Core/EvalWorld.cs` and `Evals/Suites/*.cs`.

**Experiments**
1. Run `dotnet run --project Evals -- --suite tools` twice. Do the results change? Temperature is 0, so any change is real flakiness.
2. Edit a case in `ToolCallSuite` so it must fail, and see how the report reads.
3. Make a prompt change you think helps (for example in `AgentPrompts`), run the suites before and after, and compare the two files in `Evals/results/`.
4. Run the judge suite with `--judge-provider gemini` and compare with the same-model run. Do the grades move?
5. Add a case for something you worry about, such as a customer asking for another customer's phone number.
6. Write a unit test with `ScriptedChatClient` where the model calls `cancel_appointment` (a tool that does not exist). It is already covered; find the test and explain why nothing breaks.

**Check yourself.** The first judge run scored 1/7 and the second 5/7 with the same answers. What changed, and what does that say about trusting an LLM judge?

## Known weak spots (a good backlog)

- The model sometimes cites sources that do not exist (`[artists-hours]`). Fix idea: check citations in code and retry or strip them.
- It sometimes answers a handbook question without searching. Fix idea: always search first for non-booking questions.
- Retrieval ranks the age rules below health restrictions for the 16-year-old question. Fix idea: query rewriting, smaller chunks, or hybrid keyword search.
- No score cutoff for "the handbook does not say". Fix idea: tune a threshold per embedding model against the retrieval eval.
- `GlobalResponseOperationFilter` adds 429/502/504 to endpoints that never call a model.
- The Gemini key that was once in `appsettings.json` should be rotated.

## Free providers

Limits change often, so check each dashboard before relying on a number. Local Ollama is the only one with no quota at all. Gemini's free tier is limited per model and per day. Groq and Cerebras expose OpenAI-compatible endpoints with fast free tiers, and the `OpenAI` provider here works with them: set `AiSettings:Provider=OpenAI`, an `Endpoint`, a `Model` and an `ApiKey`.
