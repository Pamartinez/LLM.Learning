using LLM.Example.Evals.Core;
using LLM.Example.Evals.Suites;

EvalOptions options;
try
{
    options = EvalOptions.Parse(args);
}
catch (Exception ex) when (ex is ArgumentException)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

var context = EvalContext.Create(options);
IEvalSuite[] allSuites = [new RetrievalSuite(), new ToolCallSuite(), new SafetySuite(), new JudgeSuite()];
var selected = allSuites.Where(s => options.Suite is "all" || s.Name.StartsWith(options.Suite, StringComparison.OrdinalIgnoreCase)).ToList();

if (selected.Count == 0)
{
    Console.Error.WriteLine($"No suite matches '{options.Suite}'.\n{EvalOptions.Usage}");
    return 2;
}

Console.WriteLine($"Model {context.Settings.Provider}/{context.Settings.Model}, embeddings {context.Settings.EmbeddingModel}");
Console.WriteLine();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

var results = new List<SuiteResult>();
foreach (var suite in selected)
{
    Console.WriteLine($"== {suite.Name}");
    var result = await suite.RunAsync(context, cts.Token);
    ConsoleReport.PrintSuite(result);
    results.Add(result);
}

var reportDirectory = Path.Combine(FindProjectDirectory(), "results");
Directory.CreateDirectory(reportDirectory);
var reportPath = Path.Combine(reportDirectory, $"{DateTime.Now:yyyyMMdd-HHmmss}-{options.Provider}.md");
await File.WriteAllTextAsync(reportPath, ConsoleReport.ToMarkdown(context, results));
Console.WriteLine($"Report: {reportPath}");

var failed = results.Sum(r => r.Cases.Count - r.Passed);
return options.Strict && failed > 0 ? 1 : 0;

static string FindProjectDirectory()
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LLM.Example.Evals.csproj")))
    {
        directory = directory.Parent;
    }

    return directory?.FullName ?? AppContext.BaseDirectory;
}
