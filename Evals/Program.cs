using LLM.Example.Evals;
using LLM.Example.Evals.Suites;

EvalOptions options;
try
{
    options = EvalOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var context = new EvalContext(options, cts.Token);
Console.WriteLine($"Model {context.Settings.Provider}/{context.Settings.Model}, embeddings {context.Settings.EmbeddingModel}");
Console.WriteLine();

var suites = new List<SuiteResult>();
await RunIfSelected("retrieval", () => RetrievalSuite.RunAsync(context));
await RunIfSelected("tools", () => ToolCallSuite.RunAsync(context));
await RunIfSelected("safety", () => SafetySuite.RunAsync(context));
await RunIfSelected("judge", () => JudgeSuite.RunAsync(context));

if (suites.Count == 0)
{
    Console.Error.WriteLine($"No suite matches '{options.Suite}'.\n{EvalOptions.Usage}");
    return 2;
}

var reportFolder = Path.Combine(FindProjectFolder(), "results");
Directory.CreateDirectory(reportFolder);
var reportPath = Path.Combine(reportFolder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{options.Provider}.md");
File.WriteAllText(reportPath, Report.ToMarkdown(context, suites));
Console.WriteLine($"Report: {reportPath}");

var failedCases = suites.Sum(s => s.Cases.Count - s.Passed);
return options.Strict && failedCases > 0 ? 1 : 0;

async Task RunIfSelected(string name, Func<Task<SuiteResult>> run)
{
    if (options.Suite != "all" && options.Suite != name)
    {
        return;
    }

    Console.WriteLine($"== {name}");
    var suite = await run();
    Report.PrintSuite(suite);
    suites.Add(suite);
}

static string FindProjectFolder()
{
    var folder = new DirectoryInfo(AppContext.BaseDirectory);
    while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "LLM.Example.Evals.csproj")))
    {
        folder = folder.Parent;
    }

    return folder?.FullName ?? AppContext.BaseDirectory;
}
