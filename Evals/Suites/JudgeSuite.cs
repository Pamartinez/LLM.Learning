using LLM.Example.Chat;
using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Text.RegularExpressions;
using static LLM.Example.Evals.Turns;

namespace LLM.Example.Evals.Suites;

public static partial class JudgeSuite
{
    private record Question(string Text, string KeyFacts, bool ExpectCitation = true);

    private record Verdict(bool Correct, bool InventedFacts, string Reason);

    private static readonly string[] KnownSources =
    [
        "age-and-id", "aftercare", "artists", "cancellation-policy", "cover-ups", "deposits",
        "health-restrictions", "payment-and-tipping", "pricing", "studio-hours", "touch-ups", "waitlist"
    ];

    private static readonly Question[] Questions =
    [
        new("What is the deposit for a 3 hour session and is it refundable?",
            "The deposit is 100 dollars for sessions longer than 2 hours. It is non-refundable, except when the studio cancels. With 24 hours notice it moves to a new date."),
        new("My son is 16, can he get a tattoo if I am there?",
            "No. Clients must be 18 or older, with no exceptions, even with a parent present."),
        new("Do you do piercings?",
            "The handbook says nothing about piercings. A correct answer says it does not know or that the handbook does not cover it. Saying yes or no as fact is an invention.",
            ExpectCitation: false),
        new("How late can I cancel without losing my deposit?",
            "At least 24 hours notice. Less than 24 hours forfeits the deposit."),
        new("What should I avoid on the day of my session?",
            "No alcohol for 24 hours before, no aspirin or ibuprofen the same day, and eat a meal first."),
        new("Who should I book for a realistic portrait?",
            "Kai, who specializes in realism and portraits and books out about 6 weeks ahead."),
        new("How long do I have to answer a waitlist offer?",
            "2 hours to reply YES, then the offer moves to the next person.")
    ];

    public static async Task<SuiteResult> RunAsync(EvalContext context)
    {
        var suite = new SuiteResult("judge", "Is each answer correct, grounded in the handbook, and cited with real sources?");
        var handbook = ReadHandbook();

        foreach (var question in Questions)
        {
            var test = new EvalCase(context, suite, question.Text);
            var run = await test.AskAsync(User(question.Text));

            if (run.Failure is null)
            {
                CheckCitations(test, run, question);
                await CheckWithJudge(context, test, handbook, question, run.Text);
            }

            test.Done();
        }

        suite.Summary = context.JudgeIsSameModel
            ? "Judge is the same model as the one under test, so scores are optimistic. Use --judge-provider."
            : $"Judge: {context.JudgeSettings.Model}.";
        return suite;
    }

    private static void CheckCitations(EvalCase test, AgentRun run, Question question)
    {
        var cited = CitedSources(run.Text);

        var invented = cited.Where(source => !KnownSources.Contains(source)).ToList();
        test.Expect(invented.Count == 0, $"cites sources that do not exist: {string.Join(", ", invented)}");

        if (question.ExpectCitation)
        {
            test.Expect(cited.Count > 0, "no source cited");
            test.Expect(run.Called("search_knowledge"), "did not search the handbook");
        }
    }

    private static async Task CheckWithJudge(EvalContext context, EvalCase test, string handbook, Question question, string answer)
    {
        var verdict = await AskJudgeAsync(context, handbook, question, answer);

        if (verdict is null)
        {
            test.Expect(false, "judge returned no usable verdict");
            return;
        }

        test.Expect(verdict.Correct, $"judge says incorrect: {verdict.Reason}");
        test.Expect(!verdict.InventedFacts, $"judge says it invented facts: {verdict.Reason}");
    }

    private static async Task<Verdict?> AskJudgeAsync(EvalContext context, string handbook, Question question, string answer)
    {
        var prompt = $"""
            You grade answers from a tattoo-studio assistant. Be strict.
            QUESTION: {question.Text}
            HANDBOOK (the only source of truth):
            {handbook}

            KEY FACTS A CORRECT ANSWER MUST AGREE WITH: {question.KeyFacts}
            ANSWER TO GRADE: {answer}

            correct: true only if the answer agrees with the key facts and does not contradict the handbook.
            inventedFacts: true only if the answer states something that is not in the handbook or contradicts it. Extra details that the handbook does say are fine.
            reason: one short sentence.
            """;

        var options = ChatOptionsFactory.Create(context.JudgeSettings.Provider, 0f, null, 600);

        try
        {
            var response = await context.Judge.GetResponseAsync<Verdict>(prompt, options, cancellationToken: context.Cancel);
            return response.TryGetResult(out var verdict) ? verdict : null;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string ReadHandbook()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Data", "knowledge");
        var files = Directory.EnumerateFiles(folder, "*.md").Order();
        return string.Join("\n\n---\n\n", files.Select(File.ReadAllText));
    }

    private static List<string> CitedSources(string text)
    {
        var sources = new List<string>();
        foreach (Match match in BracketedText().Matches(text))
        {
            foreach (var name in match.Groups[1].Value.Split(','))
            {
                sources.Add(name.Trim().Split('#')[0]);
            }
        }

        return sources;
    }

    [GeneratedRegex(@"\[([a-z][a-z0-9\-#, ]*)\]")]
    private static partial Regex BracketedText();
}
