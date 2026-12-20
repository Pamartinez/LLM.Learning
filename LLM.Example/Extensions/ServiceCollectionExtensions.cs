using LLM.Example.Agent;
using LLM.Example.Ai;
using LLM.Example.Chat;
using LLM.Example.Configuration;
using LLM.Example.Rag;
using LLM.Example.Studio;
using Microsoft.Extensions.AI;

namespace LLM.Example.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddWebApi(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options => options.OperationFilter<GlobalResponseOperationFilter>());
        return services;
    }

    public static IServiceCollection AddStudio(this IServiceCollection services) => services
        .AddSingleton<StudioRepository>()
        .AddSingleton<AppointmentService>()
        .AddSingleton<ContactService>();

    public static IServiceCollection AddAgent(this IServiceCollection services) => services
        .AddSingleton<ProposalStore>()
        .AddSingleton<ProposalExecutor>()
        .AddTransient<AgentTools>();

    public static IServiceCollection AddKnowledge(this IServiceCollection services) =>
        services.AddSingleton<KnowledgeBase>();

    public static IServiceCollection AddAi(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(AiSettings.SectionName).Get<AiSettings>() ?? new AiSettings();
        settings.EnsureValid();

        services.AddSingleton(settings);
        services.AddChatClient(AiClientFactory.CreateChatClient(settings))
            .UseFunctionInvocation(configure: client => client.MaximumIterationsPerRequest = 5)
            .UseLogging();
        services.AddSingleton(_ => AiClientFactory.CreateEmbeddingGenerator(settings));
        services.AddSingleton<ChatModelRunner>();
        return services;
    }
}
