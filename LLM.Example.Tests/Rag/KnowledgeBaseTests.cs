using LLM.Example.Configuration;
using LLM.Example.Rag;
using LLM.Example.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace LLM.Example.Tests.Rag;

public class KnowledgeBaseTests
{
    private static readonly AiSettings Settings = new() { Provider = AiProvider.Ollama, Model = "m", EmbeddingModel = "fake-words" };

    [Fact]
    public async Task Search_ranks_the_matching_document_first_and_caches_vectors()
    {
        var embeddings = new WordEmbeddingGenerator();
        var knowledge = new KnowledgeBase(embeddings, Settings, NullLogger<KnowledgeBase>.Instance);

        var hits = await knowledge.SearchAsync("how much notice to cancel an appointment", 3, CancellationToken.None);
        var embeddedForIndex = embeddings.TextsEmbedded;
        await knowledge.SearchAsync("aftercare for a new tattoo", 3, CancellationToken.None);

        Assert.Equal(3, hits.Count);
        Assert.StartsWith("cancellation-policy", hits[0].ChunkId);
        Assert.True(hits[0].Score >= hits[1].Score);
        Assert.Equal(embeddedForIndex + 1, embeddings.TextsEmbedded);
    }

    [Fact]
    public async Task Search_returns_at_most_top_k()
    {
        var knowledge = new KnowledgeBase(new WordEmbeddingGenerator(), Settings, NullLogger<KnowledgeBase>.Instance);

        var hits = await knowledge.SearchAsync("price", 1, CancellationToken.None);

        Assert.Single(hits);
    }
}
