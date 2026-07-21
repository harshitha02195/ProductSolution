using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using AutoMapper;
using Domain.Common;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

public class ItemService : IItemService
{
    private readonly IItemRepository _itemRepository;
    private readonly IProductRepository _productRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public ItemService(
        IItemRepository itemRepository,
        IProductRepository productRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _itemRepository = itemRepository;
        _productRepository = productRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<ItemDto>> GetAllAsync(PagedRequest request, CancellationToken ct = default)
    {
        var page = await _itemRepository.ListPagedAsync(request.PageNumber, request.PageSize, ct);
        var items = _mapper.Map<IReadOnlyList<ItemDto>>(page.Items);
        return new PagedResult<ItemDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }

    public async Task<ItemDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var item = await _itemRepository.GetByIdAsync(id, ct)
                   ?? throw new NotFoundException(nameof(Item), id);
        return _mapper.Map<ItemDto>(item);
    }

    public async Task<ItemDto> CreateAsync(CreateItemDto dto, CancellationToken ct = default)
    {
        var productExists = await _productRepository.ExistsAsync(p => p.Id == dto.ProductId, ct);
        if (!productExists)
        {
            throw new NotFoundException(nameof(Product), dto.ProductId);
        }

        var item = _mapper.Map<Item>(dto);
        await _itemRepository.AddAsync(item, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return _mapper.Map<ItemDto>(item);
    }

    public async Task UpdateAsync(int id, UpdateItemDto dto, CancellationToken ct = default)
    {
        var item = await _itemRepository.GetByIdAsync(id, ct)
                   ?? throw new NotFoundException(nameof(Item), id);

        item.Quantity = dto.Quantity;
        _itemRepository.Update(item);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var item = await _itemRepository.GetByIdAsync(id, ct)
                   ?? throw new NotFoundException(nameof(Item), id);

        _itemRepository.Remove(item);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
