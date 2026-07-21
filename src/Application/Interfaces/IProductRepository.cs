using System.Linq.Expressions;
using Domain.Common;
using Domain.Entities;

namespace Application.Interfaces;

public interface IProductRepository
{
    Task<PagedResult<Product>> ListPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, bool includeItems = false, CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    void Update(Product product);
    void Remove(Product product);
    Task<bool> ExistsAsync(Expression<Func<Product, bool>> predicate, CancellationToken ct = default);
}
