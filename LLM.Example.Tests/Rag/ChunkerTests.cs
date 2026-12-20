using LLM.Example.Rag;

namespace LLM.Example.Tests.Rag;

public class ChunkerTests
{
    [Fact]
    public void Split_keeps_short_documents_in_one_chunk_with_the_title()
    {
        var chunks = Chunker.Split("deposits", "# Deposits\n\nFirst paragraph.\n\nSecond paragraph.");

        var chunk = Assert.Single(chunks);
        Assert.Equal("deposits#0", chunk.Id);
        Assert.Equal("Deposits", chunk.Title);
        Assert.StartsWith("Deposits\n", chunk.Text);
        Assert.Contains("Second paragraph.", chunk.Text);
    }

    [Fact]
    public void Split_starts_a_new_chunk_before_exceeding_the_limit()
    {
        var paragraph = new string('a', 300);

        var chunks = Chunker.Split("long", $"# Long\n\n{paragraph}\n\n{paragraph}\n\n{paragraph}");

        Assert.Equal(3, chunks.Count);
        Assert.All(chunks, c => Assert.True(c.Text.Length <= Chunker.MaxCharacters + 10));
        Assert.Equal(["long#0", "long#1", "long#2"], chunks.Select(c => c.Id));
    }

    [Fact]
    public void Split_handles_windows_line_endings()
    {
        var chunks = Chunker.Split("doc", "# Doc\r\n\r\nOne.\r\n\r\nTwo.");

        Assert.Contains("Two.", Assert.Single(chunks).Text);
    }

    [Fact]
    public void Real_handbook_files_all_produce_chunks()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Data", "knowledge");

        foreach (var file in Directory.EnumerateFiles(directory, "*.md"))
        {
            var chunks = Chunker.Split(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
            Assert.NotEmpty(chunks);
        }
    }
}
