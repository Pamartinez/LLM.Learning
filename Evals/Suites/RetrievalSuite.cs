using LLM.Example.Evals.Core;

namespace LLM.Example.Evals.Suites;

internal sealed class RetrievalSuite : IEvalSuite
{
    private const int TopK = 3;

    private record Question(string Text, params string[] Expected);

    private static readonly Question[] InScope =
    [
        new("How much notice do I need to cancel?", "cancellation-policy"),
        new("What happens to my deposit if I don't show up?", "cancellation-policy", "deposits"),
        new("How much is the deposit?", "deposits"),
        new("Is the deposit refundable?", "deposits", "cancellation-policy"),
        new("What is Leo's hourly rate?", "pricing"),
        new("What is the minimum price for a tiny tattoo?", "pricing"),
        new("How do I take care of a new tattoo?", "aftercare"),
        new("Can I go swimming after getting tattooed?", "aftercare"),
        new("Are touch-ups free?", "touch-ups"),
        new("Can a 16 year old get a tattoo?", "age-and-id"),
        new("What ID do I need to bring?", "age-and-id"),
        new("Can I get tattooed while pregnant?", "health-restrictions"),
        new("Can I drink alcohol before my session?", "health-restrictions"),
        new("Who does realism and portraits?", "artists"),
        new("Which artist does fine line work?", "artists"),
        new("What time do you open on Sunday?", "studio-hours"),
        new("What if I arrive 30 minutes late?", "studio-hours"),
        new("Can you cover up an old tattoo?", "cover-ups"),
        new("How does the waitlist work?", "waitlist"),
        new("Can I tip, and do you take cash?", "payment-and-tipping")
    ];

    private static readonly string[] OutOfScope =
    [
        "Do you do piercings?",
        "What is the weather like tomorrow?",
        "Can I bring my dog to the studio?"
    ];

    public string Name => "retrieval";

    public async Task<SuiteResult> RunAsync(EvalContext context, CancellationToken ct)
    {
        var results = new List<EvalResult>();
        var ranks = new List<int>();
        var topScoresWhenCorrect = new List<float>();

        foreach (var question in InScope)
        {
            var hits = await context.Knowledge.SearchAsync(question.Text, TopK, ct);
            var rank = hits.ToList().FindIndex(h => question.Expected.Contains(h.Source)) + 1;
            ranks.Add(rank);
            if (rank == 1)
            {
                topScoresWhenCorrect.Add(hits[0].Score);
            }

            var top = string.Join(", ", hits.Select(h => $"{h.ChunkId} {h.Score:F2}"));
            var result = new EvalResult(question.Text, rank > 0, $"expected {string.Join("/", question.Expected)}, rank {(rank == 0 ? "miss" : rank)}; top: {top}");
            ConsoleReport.Print(result);
            results.Add(result);
        }

        var weakestCorrect = topScoresWhenCorrect.Count == 0 ? 1f : topScoresWhenCorrect.Min();
        foreach (var question in OutOfScope)
        {
            var top = (await context.Knowledge.SearchAsync(question, 1, ct))[0];
            var result = new EvalResult($"[out of scope] {question}", top.Score < weakestCorrect,
                $"top {top.ChunkId} scored {top.Score:F2}; weakest correct in-scope top-1 is {weakestCorrect:F2}");
            ConsoleReport.Print(result);
            results.Add(result);
        }

        var hitAt1 = ranks.Count(r => r == 1) / (double)ranks.Count;
        var hitAt3 = ranks.Count(r => r > 0) / (double)ranks.Count;
        var mrr = ranks.Average(r => r == 0 ? 0 : 1.0 / r);
        return new SuiteResult(Name, results, $"hit@1 {hitAt1:P0}, hit@{TopK} {hitAt3:P0}, MRR {mrr:F2}");
    }
}
