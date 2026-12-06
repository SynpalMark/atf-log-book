using AtfLogBook.Models;

namespace AtfLogBook.Services;

public interface IAtfLogRepository
{
    Task<IReadOnlyList<LogBookRow>> GetLogBookAsync(CancellationToken cancellationToken);
    Task<LogBookEntry?> GetEntryAsync(long inventoryId, CancellationToken cancellationToken);
    Task UpdateEntryAsync(LogBookEntry entry, CancellationToken cancellationToken);
}
