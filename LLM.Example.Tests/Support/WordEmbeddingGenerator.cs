using Microsoft.Extensions.AI;

namespace LLM.Example.Tests.Support;

internal sealed class WordEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    private const int Dimensions = 128;
    private static readonly char[] Separators = [' ', '\n', '.', ',', '?', '#', '[', ']'];

    public int TextsEmbedded { get; private set; }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var embeddings = new GeneratedEmbeddings<Embedding<float>>();
        foreach (var text in values)
        {
            embeddings.Add(Embed(text));
        }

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
        foreach (var word in text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            vector[BucketFor(word)] += 1;
        }

        return new Embedding<float>(vector);
    }

    private static int BucketFor(string word)
    {
        var hash = 17;
        foreach (var letter in word)
        {
            hash = hash * 31 + letter;
        }

        return (int)((uint)hash % Dimensions);
    }
}
