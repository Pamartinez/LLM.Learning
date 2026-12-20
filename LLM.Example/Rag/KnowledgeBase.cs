using LLM.Example.Configuration;
using Microsoft.Extensions.AI;

namespace LLM.Example.Rag;

public sealed class KnowledgeBase(
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    AiSettings settings,
    ILogger<KnowledgeBase> logger)
{
    private const int EmbedBatchSize = 32;
    private static readonly string KnowledgeDirectory = Path.Combine(AppContext.BaseDirectory, "Data", "knowledge");
    private static readonly string CachePath = Path.Combine(AppContext.BaseDirectory, ".cache", "embeddings.json");

    private readonly SemaphoreSlim _loading = new(1, 1);
    private List<(KnowledgeChunk Chunk, float[] Vector)>? _index;

    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(string query, int topK, CancellationToken ct)
    {
        var index = await GetIndexAsync(ct);
        var queryVector = (await embeddings.GenerateAsync([query], cancellationToken: ct))[0].Vector.ToArray();

        return index
            .Select(entry => new KnowledgeHit(
                entry.Chunk.Id, entry.Chunk.Source, entry.Chunk.Title, entry.Chunk.Text,
                VectorMath.CosineSimilarity(queryVector, entry.Vector)))
            .OrderByDescending(hit => hit.Score)
            .Take(topK)
            .ToList();
    }

    private async Task<List<(KnowledgeChunk Chunk, float[] Vector)>> GetIndexAsync(CancellationToken ct)
    {
        if (_index is not null)
        {
            return _index;
        }

        await _loading.WaitAsync(ct);
        try
        {
            return _index ??= await BuildIndexAsync(ct);
        }
        finally
        {
            _loading.Release();
        }
    }

    private async Task<List<(KnowledgeChunk, float[])>> BuildIndexAsync(CancellationToken ct)
    {
        var chunks = LoadChunks();
        var cache = new EmbeddingCache(CachePath);
        var model = $"{settings.Provider}:{settings.EmbeddingModel}";
        var keys = chunks.Select(c => EmbeddingCache.KeyFor(model, c.Text)).ToList();

        var missing = Enumerable.Range(0, chunks.Count).Where(i => !cache.TryGet(keys[i], out _)).ToList();
        foreach (var batch in missing.Chunk(EmbedBatchSize))
        {
            var result = await embeddings.GenerateAsync(batch.Select(i => chunks[i].Text).ToList(), cancellationToken: ct);
            for (var n = 0; n < batch.Length; n++)
            {
                cache.Set(keys[batch[n]], result[n].Vector.ToArray());
            }
        }

        if (missing.Count > 0)
        {
            cache.Save();
        }

        logger.LogInformation("Knowledge index ready: {Chunks} chunks, {Embedded} newly embedded.", chunks.Count, missing.Count);

        return chunks.Select((chunk, i) => (chunk, cache.TryGet(keys[i], out var vector) ? vector : throw new InvalidOperationException("Missing vector."))).ToList();
    }

    private static List<KnowledgeChunk> LoadChunks() => Directory
        .EnumerateFiles(KnowledgeDirectory, "*.md")
        .Order()
        .SelectMany(file => Chunker.Split(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file)))
        .ToList();
}
