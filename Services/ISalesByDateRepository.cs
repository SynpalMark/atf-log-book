using AtfLogBook.Models;

namespace AtfLogBook.Services;

public interface ISalesByDateRepository
{
    Task<IReadOnlyList<SalesByDateRow>> GetAsync(DateOnly start, DateOnly end, CancellationToken cancellationToken);
}
