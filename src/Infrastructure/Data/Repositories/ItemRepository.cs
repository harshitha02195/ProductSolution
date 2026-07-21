using System.Linq.Expressions;
using Application.Interfaces;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Repositories;

public class ItemRepository : IItemRepository
{
    private readonly ApplicationDbContext _context;

    public ItemRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<Item>> ListPagedAsync(int pageNumber, int pageSize, CancellationToken ct = default)
    {
        var query = _context.Items.AsNoTracking().OrderBy(i => i.Id);
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<Item>(items, total, pageNumber, pageSize);
    }

    public async Task<IReadOnlyList<Item>> ListByProductIdAsync(int productId, CancellationToken ct = default)
        => await _context.Items.AsNoTracking().Where(i => i.ProductId == productId).ToListAsync(ct);

    public Task<Item?> GetByIdAsync(int id, CancellationToken ct = default)
        => _context.Items.FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task AddAsync(Item item, CancellationToken ct = default)
        => await _context.Items.AddAsync(item, ct);

    public void Update(Item item) => _context.Items.Update(item);

    public void Remove(Item item) => _context.Items.Remove(item);

    public Task<bool> ExistsAsync(Expression<Func<Item, bool>> predicate, CancellationToken ct = default)
        => _context.Items.AsNoTracking().AnyAsync(predicate, ct);
}
