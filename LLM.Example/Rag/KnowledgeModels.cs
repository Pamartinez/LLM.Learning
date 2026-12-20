namespace LLM.Example.Rag;

public record KnowledgeChunk(string Id, string Source, string Title, string Text);

public record KnowledgeHit(string ChunkId, string Source, string Title, string Text, float Score);
