using System.Linq.Expressions;
using Domain.Common;
using Domain.Entities;

namespace Application.Interfaces;

public interface IItemRepository
{
    Task<PagedResult<Item>> ListPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<Item>> ListByProductIdAsync(int productId, CancellationToken ct = default);
    Task<Item?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(Item item, CancellationToken ct = default);
    void Update(Item item);
    void Remove(Item item);
    Task<bool> ExistsAsync(Expression<Func<Item, bool>> predicate, CancellationToken ct = default);
}
