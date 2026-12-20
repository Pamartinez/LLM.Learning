using LLM.Example.Ai;
using LLM.Example.Chat;
using LLM.Example.Configuration;
using LLM.Example.Rag;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Evals.Core;

public sealed class EvalContext
{
    public required EvalOptions Options { get; init; }
    public required AiSettings Settings { get; init; }
    public required AiSettings JudgeSettings { get; init; }
    public required ChatModelRunner Runner { get; init; }
    public required KnowledgeBase Knowledge { get; init; }
    public required IChatClient Judge { get; init; }

    public bool JudgeIsSameModel =>
        Settings.Provider == JudgeSettings.Provider && Settings.Model == JudgeSettings.Model;

    public static EvalContext Create(EvalOptions options)
    {
        var settings = EvalSettings.For(options.Provider, options.Model, options.EmbeddingModel);
        var judgeProvider = options.JudgeProvider ?? options.Provider;
        var judgeSettings = judgeProvider == options.Provider && options.JudgeModel is null
            ? settings
            : EvalSettings.For(judgeProvider, options.JudgeModel, null);

        var chatClient = new ChatClientBuilder(AiClientFactory.CreateChatClient(settings))
            .UseFunctionInvocation(configure: client => client.MaximumIterationsPerRequest = 5)
            .Build();

        return new EvalContext
        {
            Options = options,
            Settings = settings,
            JudgeSettings = judgeSettings,
            Runner = new ChatModelRunner(chatClient, settings, NullLogger<ChatModelRunner>.Instance),
            Knowledge = new KnowledgeBase(AiClientFactory.CreateEmbeddingGenerator(settings), settings, NullLogger<KnowledgeBase>.Instance),
            Judge = AiClientFactory.CreateChatClient(judgeSettings)
        };
    }
}
