using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace LLM.Example.Rag;

internal sealed class EmbeddingCache(string path)
{
    private readonly Dictionary<string, float[]> _vectors = Load(path);

    public static string KeyFor(string model, string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{model}\n{text}")));

    public bool TryGet(string key, out float[] vector) => _vectors.TryGetValue(key, out vector!);

    public void Set(string key, float[] vector) => _vectors[key] = vector;

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(_vectors));
    }

    private static Dictionary<string, float[]> Load(string path)
    {
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(path)) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
