using Application.Common;
using Application.DTOs;
using Domain.Common;

namespace Application.Interfaces;

public interface IItemService
{
    Task<PagedResult<ItemDto>> GetAllAsync(PagedRequest request, CancellationToken ct = default);
    Task<ItemDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ItemDto> CreateAsync(CreateItemDto dto, CancellationToken ct = default);
    Task UpdateAsync(int id, UpdateItemDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
