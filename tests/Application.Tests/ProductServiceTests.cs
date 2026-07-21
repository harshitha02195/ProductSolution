using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using Application.Mapping;
using Application.Services;
using AutoMapper;
using Domain.Common;
using Domain.Entities;
using Domain.Exceptions;
using FluentAssertions;
using Moq;

namespace Application.Tests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IItemRepository> _items = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly IMapper _mapper;
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        var config = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _currentUser.SetupGet(u => u.UserName).Returns("test-user");
        _sut = new ProductService(_products.Object, _items.Object, _uow.Object, _mapper, _currentUser.Object);
    }

    [Fact]
    public async Task GetAllAsync_MapsAndReturnsPagedResult()
    {
        var page = new PagedResult<Product>(new List<Product>
        {
            new() { Id = 1, ProductName = "A", CreatedBy = "u", CreatedOn = DateTime.UtcNow }
        }, totalCount: 1, pageNumber: 1, pageSize: 10);
        _products.Setup(r => r.ListPagedAsync(1, 10, It.IsAny<CancellationToken>())).ReturnsAsync(page);

        var result = await _sut.GetAllAsync(new PagedRequest { PageNumber = 1, PageSize = 10 });

        result.Items.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
        result.Items[0].ProductName.Should().Be("A");
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsDto_WhenFound()
    {
        _products.Setup(r => r.GetByIdAsync(5, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Product { Id = 5, ProductName = "X", CreatedBy = "u", CreatedOn = DateTime.UtcNow });

        var result = await _sut.GetByIdAsync(5);

        result.Id.Should().Be(5);
        result.ProductName.Should().Be("X");
    }

    [Fact]
    public async Task GetByIdAsync_Throws_WhenNotFound()
    {
        _products.Setup(r => r.GetByIdAsync(99, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Product?)null);

        var act = async () => await _sut.GetByIdAsync(99);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_SetsAuditFields_AndPersists()
    {
        Product? captured = null;
        _products.Setup(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()))
            .Callback<Product, CancellationToken>((p, _) => { captured = p; p.Id = 42; })
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var result = await _sut.CreateAsync(new CreateProductDto { ProductName = "New" });

        captured.Should().NotBeNull();
        captured!.CreatedBy.Should().Be("test-user");
        captured.CreatedOn.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        result.Id.Should().Be(42);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_SetsModifiedFields()
    {
        var existing = new Product { Id = 1, ProductName = "Old", CreatedBy = "u", CreatedOn = DateTime.UtcNow };
        _products.Setup(r => r.GetByIdAsync(1, false, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await _sut.UpdateAsync(1, new UpdateProductDto { ProductName = "New" });

        existing.ProductName.Should().Be("New");
        existing.ModifiedBy.Should().Be("test-user");
        existing.ModifiedOn.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_Throws_WhenNotFound()
    {
        _products.Setup(r => r.GetByIdAsync(1, false, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        var act = async () => await _sut.DeleteAsync(1);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
