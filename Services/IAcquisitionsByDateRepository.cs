using AtfLogBook.Models;

namespace AtfLogBook.Services;

public interface IAcquisitionsByDateRepository
{
    Task<IReadOnlyList<AcquisitionByDateRow>> GetAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken);
}
