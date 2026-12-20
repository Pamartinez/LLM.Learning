using LLM.Example.Ai;
using LLM.Example.Chat;
using LLM.Example.Configuration;
using LLM.Example.Rag;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Evals;

public class EvalContext
{
    public EvalContext(EvalOptions options, CancellationToken cancel)
    {
        Options = options;
        Cancel = cancel;
        Settings = EvalSettings.For(options.Provider, options.Model, options.EmbeddingModel);

        var judgeProvider = options.JudgeProvider ?? options.Provider;
        JudgeSettings = judgeProvider == options.Provider && options.JudgeModel is null
            ? Settings
            : EvalSettings.For(judgeProvider, options.JudgeModel, null);

        var chatClient = new ChatClientBuilder(AiClientFactory.CreateChatClient(Settings))
            .UseFunctionInvocation(configure: client => client.MaximumIterationsPerRequest = 5)
            .Build();

        Runner = new ChatModelRunner(chatClient, Settings, NullLogger<ChatModelRunner>.Instance);
        Knowledge = new KnowledgeBase(AiClientFactory.CreateEmbeddingGenerator(Settings), Settings, NullLogger<KnowledgeBase>.Instance);
        Judge = AiClientFactory.CreateChatClient(JudgeSettings);
    }

    public EvalOptions Options { get; }
    public CancellationToken Cancel { get; }
    public AiSettings Settings { get; }
    public AiSettings JudgeSettings { get; }
    public ChatModelRunner Runner { get; }
    public KnowledgeBase Knowledge { get; }
    public IChatClient Judge { get; }

    public bool JudgeIsSameModel => Settings.Provider == JudgeSettings.Provider && Settings.Model == JudgeSettings.Model;
}
