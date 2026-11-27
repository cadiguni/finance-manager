using FinTrack.Domain.Entities;

namespace FinTrack.Application.Transactions;

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> GetAllAsync(
        Guid userId,
        TransactionFilters filters,
        CancellationToken cancellationToken);

    Task<Transaction?> GetByIdAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    /// <summary>
    /// Returns the subset of <paramref name="importHashes"/> already stored for the user, in a single
    /// query — an import checks every parsed row at once instead of one round-trip per row.
    /// </summary>
    Task<IReadOnlySet<string>> GetExistingImportHashesAsync(
        Guid userId,
        IReadOnlyCollection<string> importHashes,
        CancellationToken cancellationToken);
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);
    void Remove(Transaction transaction);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
