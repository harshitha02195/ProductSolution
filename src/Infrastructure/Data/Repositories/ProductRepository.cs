using System.Linq.Expressions;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<Product>> ListPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var query = _context.Products.AsNoTracking().OrderBy(p => p.Id);
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<Product>(items, total, pageNumber, pageSize);
    }

    public Task<Product?> GetByIdAsync(int id, bool includeItems = false, CancellationToken ct = default)
    {
        IQueryable<Product> query = _context.Products;
        if (includeItems)
        {
            query = query.Include(p => p.Items);
        }
        return query.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task AddAsync(Product product, CancellationToken ct = default)
        => await _context.Products.AddAsync(product, ct);

    public void Update(Product product) => _context.Products.Update(product);

    public void Remove(Product product) => _context.Products.Remove(product);

    public Task<bool> ExistsAsync(Expression<Func<Product, bool>> predicate, CancellationToken ct = default)
        => _context.Products.AsNoTracking().AnyAsync(predicate, ct);
}
