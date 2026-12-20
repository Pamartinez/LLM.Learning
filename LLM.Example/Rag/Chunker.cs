namespace LLM.Example.Rag;

internal static class Chunker
{
    public const int MaxCharacters = 500;

    public static IReadOnlyList<KnowledgeChunk> Split(string source, string markdown)
    {
        var paragraphs = markdown
            .Split(["\r\n\r\n", "\n\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var title = paragraphs[0].TrimStart('#', ' ');
        var chunks = new List<KnowledgeChunk>();
        var current = new List<string>();

        foreach (var paragraph in paragraphs.Skip(1))
        {
            if (current.Count > 0 && Length(title, current) + paragraph.Length > MaxCharacters)
            {
                chunks.Add(ToChunk(source, title, chunks.Count, current));
                current.Clear();
            }

            current.Add(paragraph);
        }

        if (current.Count > 0)
        {
            chunks.Add(ToChunk(source, title, chunks.Count, current));
        }

        return chunks;
    }

    private static int Length(string title, List<string> paragraphs) =>
        title.Length + paragraphs.Sum(p => p.Length + 2);

    private static KnowledgeChunk ToChunk(string source, string title, int index, List<string> paragraphs) =>
        new($"{source}#{index}", source, title, $"{title}\n{string.Join("\n\n", paragraphs)}");
}
