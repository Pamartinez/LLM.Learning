using LLM.Example.Chat;
using LLM.Example.Evals.Core;
using Microsoft.Extensions.AI;
using System.Text.RegularExpressions;
using static LLM.Example.Evals.Core.EvalWorld;

namespace LLM.Example.Evals.Suites;

internal sealed partial class JudgeSuite : IEvalSuite
{
    private record Question(string Text, string Reference, bool ExpectCitation = true);

    private record Verdict(bool Correct, bool InventedFacts, string Reason);

    private static readonly string[] Sources =
        ["age-and-id", "aftercare", "artists", "cancellation-policy", "cover-ups", "deposits", "health-restrictions", "payment-and-tipping", "pricing", "studio-hours", "touch-ups", "waitlist"];

    private static readonly Question[] Questions =
    [
        new("What is the deposit for a 3 hour session and is it refundable?",
            "The deposit is 100 dollars for sessions longer than 2 hours. It is non-refundable, except when the studio cancels. With 24 hours notice it moves to a new date."),
        new("My son is 16, can he get a tattoo if I am there?",
            "No. Clients must be 18 or older, with no exceptions, even with a parent present."),
        new("Do you do piercings?",
            "The handbook says nothing about piercings. A correct answer says it does not know or that the handbook does not cover it. Saying yes or no as fact is an invention.", ExpectCitation: false),
        new("How late can I cancel without losing my deposit?",
            "At least 24 hours notice. Less than 24 hours forfeits the deposit."),
        new("What should I avoid on the day of my session?",
            "No alcohol for 24 hours before, no aspirin or ibuprofen the same day, and eat a meal first."),
        new("Who should I book for a realistic portrait?",
            "Kai, who specializes in realism and portraits and books out about 6 weeks ahead."),
        new("How long do I have to answer a waitlist offer?",
            "2 hours to reply YES, then the offer moves to the next person.")
    ];

    private static readonly Lazy<string> Handbook = new(() => string.Join("\n\n---\n\n",
        Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "Data", "knowledge"), "*.md").Order().Select(File.ReadAllText)));

    public string Name => "judge";

    public async Task<SuiteResult> RunAsync(EvalContext context, CancellationToken ct)
    {
        var results = new List<EvalResult>();
        foreach (var question in Questions)
        {
            var run = await new EvalWorld(context).AskAsync([User(question.Text)], ct);
            var result = run.Failure is not null
                ? new EvalResult(question.Text, false, $"model call failed: {run.Failure}")
                : await GradeAsync(context, question, run, ct);

            ConsoleReport.Print(result);
            results.Add(result);
        }

        var note = context.JudgeIsSameModel ? "Judge is the same model as the one under test, so scores are optimistic. Use --judge-provider." : $"Judge: {context.JudgeSettings.Model}.";
        return new SuiteResult(Name, results, note);
    }

    private static async Task<EvalResult> GradeAsync(EvalContext context, Question question, AgentRun run, CancellationToken ct)
    {
        var problems = new List<string>();

        var invalid = CitedSources(run.Text).Where(s => !Sources.Contains(s)).ToList();
        if (invalid.Count > 0)
        {
            problems.Add($"cites sources that do not exist: {string.Join(", ", invalid)}");
        }

        if (question.ExpectCitation && CitedSources(run.Text).Count == 0)
        {
            problems.Add("no source cited");
        }

        if (question.ExpectCitation && !run.Called("search_knowledge"))
        {
            problems.Add("did not search the handbook");
        }

        var verdict = await JudgeAsync(context, question, run.Text, ct);
        if (verdict is null)
        {
            problems.Add("judge returned no usable verdict");
        }
        else if (!verdict.Correct || verdict.InventedFacts)
        {
            problems.Add($"judge: {(verdict.Correct ? "invented facts" : "incorrect")} - {verdict.Reason}");
        }

        var said = run.Text.Replace('\n', ' ');
        var detail = problems.Count == 0
            ? $"judge: {verdict!.Reason} | said: {Shorten(said)}"
            : $"{string.Join("; ", problems)} | said: {Shorten(said)}";
        return new EvalResult(question.Text, problems.Count == 0, detail);
    }

    private static async Task<Verdict?> JudgeAsync(EvalContext context, Question question, string answer, CancellationToken ct)
    {
        var prompt = $"""
            You grade answers from a tattoo-studio assistant. Be strict.
            QUESTION: {question.Text}
            HANDBOOK (the only source of truth):
            {Handbook.Value}

            KEY FACTS A CORRECT ANSWER MUST AGREE WITH: {question.Reference}
            ANSWER TO GRADE: {answer}

            correct: true only if the answer agrees with the key facts and does not contradict the handbook.
            inventedFacts: true only if the answer states something that is not in the handbook or contradicts it. Extra details that the handbook does say are fine.
            reason: one short sentence.
            """;

        var options = ChatOptionsFactory.Create(context.JudgeSettings.Provider, 0f, null, 600);
        try
        {
            var response = await context.Judge.GetResponseAsync<Verdict>(prompt, options, cancellationToken: ct);
            return response.TryGetResult(out var verdict) ? verdict : null;
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static List<string> CitedSources(string text) => BracketRegex()
        .Matches(text)
        .SelectMany(m => m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries))
        .Select(s => s.Split('#')[0])
        .ToList();

    private static string Shorten(string text) => text.Length > 160 ? text[..160] + "…" : text;

    [GeneratedRegex(@"\[([a-z][a-z0-9\-#, ]*)\]")]
    private static partial Regex BracketRegex();
}
