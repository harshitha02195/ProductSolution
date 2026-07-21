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

public class ItemServiceTests
{
    private readonly Mock<IItemRepository> _items = new();
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly IMapper _mapper;
    private readonly ItemService _sut;

    public ItemServiceTests()
    {
        var config = new MapperConfiguration(c => c.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _sut = new ItemService(_items.Object, _products.Object, _uow.Object, _mapper);
    }

    [Fact]
    public async Task CreateAsync_Throws_WhenProductNotFound()
    {
        _products.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<Product, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = async () => await _sut.CreateAsync(new CreateItemDto { ProductId = 100, Quantity = 5 });

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_Succeeds_WhenProductExists()
    {
        _products.Setup(r => r.ExistsAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<Product, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _items.Setup(r => r.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .Callback<Item, CancellationToken>((i, _) => i.Id = 1)
            .Returns(Task.CompletedTask);

        var result = await _sut.CreateAsync(new CreateItemDto { ProductId = 1, Quantity = 3 });

        result.Id.Should().Be(1);
        result.Quantity.Should().Be(3);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesQuantity()
    {
        var existing = new Item { Id = 1, ProductId = 1, Quantity = 5 };
        _items.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await _sut.UpdateAsync(1, new UpdateItemDto { Quantity = 20 });

        existing.Quantity.Should().Be(20);
    }
}
