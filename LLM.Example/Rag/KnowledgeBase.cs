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
    private List<IndexedChunk>? _index;

    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(string query, int topK, CancellationToken ct)
    {
        var index = await GetIndexAsync(ct);

        var queryEmbeddings = await embeddings.GenerateAsync([query], cancellationToken: ct);
        var queryVector = queryEmbeddings[0].Vector.ToArray();

        var hits = new List<KnowledgeHit>();
        foreach (var item in index)
        {
            var score = VectorMath.CosineSimilarity(queryVector, item.Vector);
            hits.Add(new KnowledgeHit(item.Chunk.Id, item.Chunk.Source, item.Chunk.Title, item.Chunk.Text, score));
        }

        return hits.OrderByDescending(hit => hit.Score).Take(topK).ToList();
    }

    private async Task<List<IndexedChunk>> GetIndexAsync(CancellationToken ct)
    {
        if (_index is not null)
        {
            return _index;
        }

        await _loading.WaitAsync(ct);
        try
        {
            _index ??= await BuildIndexAsync(ct);
            return _index;
        }
        finally
        {
            _loading.Release();
        }
    }

    private async Task<List<IndexedChunk>> BuildIndexAsync(CancellationToken ct)
    {
        var chunks = LoadChunks();
        var cache = new EmbeddingCache(CachePath);
        var model = $"{settings.Provider}:{settings.EmbeddingModel}";

        var keys = chunks.Select(chunk => EmbeddingCache.KeyFor(model, chunk.Text)).ToList();

        var missing = new List<int>();
        for (var i = 0; i < chunks.Count; i++)
        {
            if (!cache.TryGet(keys[i], out _))
            {
                missing.Add(i);
            }
        }

        foreach (var batch in missing.Chunk(EmbedBatchSize))
        {
            var texts = batch.Select(i => chunks[i].Text).ToList();
            var result = await embeddings.GenerateAsync(texts, cancellationToken: ct);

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

        var index = new List<IndexedChunk>();
        for (var i = 0; i < chunks.Count; i++)
        {
            cache.TryGet(keys[i], out var vector);
            index.Add(new IndexedChunk(chunks[i], vector));
        }

        return index;
    }

    private static List<KnowledgeChunk> LoadChunks()
    {
        var chunks = new List<KnowledgeChunk>();
        foreach (var file in Directory.EnumerateFiles(KnowledgeDirectory, "*.md").Order())
        {
            var source = Path.GetFileNameWithoutExtension(file);
            chunks.AddRange(Chunker.Split(source, File.ReadAllText(file)));
        }

        return chunks;
    }

    private record IndexedChunk(KnowledgeChunk Chunk, float[] Vector);
}
