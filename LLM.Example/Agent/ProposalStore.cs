using System.Collections.Concurrent;

namespace LLM.Example.Agent;

public sealed class ProposalStore
{
    private readonly ConcurrentDictionary<string, Proposal> _pending = new();

    public string NewId() => $"PR-{Guid.NewGuid():N}"[..11];

    public void Add(Proposal proposal) => _pending[proposal.Id] = proposal;

    public bool TryTake(string id, out Proposal proposal) => _pending.TryRemove(id, out proposal!);
}
