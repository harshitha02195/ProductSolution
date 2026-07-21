using Domain.Entities;
using FluentAssertions;
using Infrastructure.Data;
using Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

public class ProductRepositoryTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task AddAsync_And_ListPaged_Works()
    {
        using var ctx = CreateContext();
        var repo = new ProductRepository(ctx);

        for (int i = 1; i <= 15; i++)
        {
            await repo.AddAsync(new Product
            {
                ProductName = $"P{i}",
                CreatedBy = "u",
                CreatedOn = DateTime.UtcNow
            });
        }
        await ctx.SaveChangesAsync();

        var page1 = await repo.ListPagedAsync(1, 10);
        var page2 = await repo.ListPagedAsync(2, 10);

        page1.TotalCount.Should().Be(15);
        page1.Items.Should().HaveCount(10);
        page2.Items.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetByIdAsync_Returns_Null_When_Missing()
    {
        using var ctx = CreateContext();
        var repo = new ProductRepository(ctx);

        var result = await repo.GetByIdAsync(999);

        result.Should().BeNull();
    }

    [Fact]
    public async Task ExistsAsync_ReturnsTrue_When_Exists()
    {
        using var ctx = CreateContext();
        var repo = new ProductRepository(ctx);

        await repo.AddAsync(new Product { ProductName = "X", CreatedBy = "u", CreatedOn = DateTime.UtcNow });
        await ctx.SaveChangesAsync();

        var exists = await repo.ExistsAsync(p => p.ProductName == "X");

        exists.Should().BeTrue();
    }
}
