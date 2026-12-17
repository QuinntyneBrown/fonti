using Fonti.Application.Imports;
using Fonti.Domain.Events;

namespace Fonti.Testing;

/// <summary>
/// Import targets kept in memory, by target name. Each file's changes reach the table only when it
/// commits, as in a database transaction.
/// </summary>
public sealed class FakeImportTargets : IImportTargets
{
    private readonly Dictionary<string, Dictionary<string, OggioEvent>> tables = [];

    /// <summary>The connection string each target was opened with.</summary>
    public Dictionary<string, string?> Connections { get; } = [];

    /// <summary>Fail on the write after this many, to stand for a failure part way through a file.</summary>
    public int? FailAfter { get; set; }

    public IReadOnlyDictionary<string, OggioEvent> Table(string target) => tables.GetValueOrDefault(target) ?? [];

    public Task<IEventTable> OpenAsync(ImportTarget target, string? connection, CancellationToken cancellationToken)
    {
        Connections[target.Name] = connection;
        if (!tables.TryGetValue(target.Name, out var table))
        {
            tables[target.Name] = table = [];
        }

        return Task.FromResult<IEventTable>(new Transaction(table, this));
    }

    private sealed class Transaction(Dictionary<string, OggioEvent> table, FakeImportTargets targets) : IEventTable
    {
        private readonly Dictionary<string, OggioEvent> pending = [];
        private int writes;

        public Task<OggioEvent?> FindAsync(string externalId, CancellationToken cancellationToken) =>
            Task.FromResult(pending.GetValueOrDefault(externalId) ?? table.GetValueOrDefault(externalId));

        public Task InsertAsync(OggioEvent found, CancellationToken cancellationToken) => Write(found);

        public Task UpdateAsync(OggioEvent found, CancellationToken cancellationToken) => Write(found);

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            foreach (var (id, found) in pending)
            {
                table[id] = found;
            }

            pending.Clear();
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        private Task Write(OggioEvent found)
        {
            if (++writes > targets.FailAfter)
            {
                throw new InvalidOperationException("The database closed the connection.");
            }

            pending[found.ExternalId] = found;
            return Task.CompletedTask;
        }
    }
}
