using Microsoft.Extensions.AI;

namespace LLM.Example.Tests.Support;

internal sealed class WordEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private const int Dimensions = 128;

    public int TextsEmbedded { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var embeddings = new GeneratedEmbeddings<Embedding<float>>(values.Select(Embed).ToList());
        return Task.FromResult(embeddings);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }

    private Embedding<float> Embed(string text)
    {
        TextsEmbedded++;
        var vector = new float[Dimensions];
        foreach (var word in text.ToLowerInvariant().Split([' ', '\n', '.', ',', '?', '#', '[', ']'], StringSplitOptions.RemoveEmptyEntries))
        {
            vector[(uint)StableHash(word) % Dimensions] += 1;
        }

        return new Embedding<float>(vector);
    }

    private static int StableHash(string word) => word.Aggregate(17, (hash, c) => hash * 31 + c);
}
