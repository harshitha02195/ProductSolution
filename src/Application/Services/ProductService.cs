using Application.Common;
using Application.DTOs;
using Application.Interfaces;
using AutoMapper;
using Domain.Entities;
using Domain.Common;
using Domain.Exceptions;

namespace Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IItemRepository _itemRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public ProductService(
        IProductRepository productRepository,
        IItemRepository itemRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ICurrentUserService currentUser)
    {
        _productRepository = productRepository;
        _itemRepository = itemRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<PagedResult<ProductDto>> GetAllAsync(PagedRequest request, CancellationToken ct = default)
    {
        var page = await _productRepository.ListPagedAsync(request.PageNumber, request.PageSize, ct);
        var items = _mapper.Map<IReadOnlyList<ProductDto>>(page.Items);
        return new PagedResult<ProductDto>(items, page.TotalCount, page.PageNumber, page.PageSize);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeItems: false, ct)
                      ?? throw new NotFoundException(nameof(Product), id);
        return _mapper.Map<ProductDto>(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto, CancellationToken ct = default)
    {
        var product = _mapper.Map<Product>(dto);
        product.CreatedBy = _currentUser.UserName ?? "system";
        product.CreatedOn = DateTime.UtcNow;

        await _productRepository.AddAsync(product, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return _mapper.Map<ProductDto>(product);
    }

    public async Task UpdateAsync(int id, UpdateProductDto dto, CancellationToken ct = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeItems: false, ct)
                      ?? throw new NotFoundException(nameof(Product), id);

        product.ProductName = dto.ProductName;
        product.ModifiedBy = _currentUser.UserName ?? "system";
        product.ModifiedOn = DateTime.UtcNow;

        _productRepository.Update(product);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await _productRepository.GetByIdAsync(id, includeItems: false, ct)
                      ?? throw new NotFoundException(nameof(Product), id);

        _productRepository.Remove(product);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ItemDto>> GetItemsForProductAsync(int productId, CancellationToken ct = default)
    {
        var exists = await _productRepository.ExistsAsync(p => p.Id == productId, ct);
        if (!exists)
        {
            throw new NotFoundException(nameof(Product), productId);
        }

        var items = await _itemRepository.ListByProductIdAsync(productId, ct);
        return _mapper.Map<IReadOnlyList<ItemDto>>(items);
    }
}
