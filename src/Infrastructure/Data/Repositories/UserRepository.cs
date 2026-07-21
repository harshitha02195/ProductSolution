using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct = default)
        => _context.Users.Include(u => u.RefreshTokens)
                         .FirstOrDefaultAsync(u => u.Username == username, ct);

    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _context.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<AppUser?> GetByRefreshTokenAsync(string refreshToken, CancellationToken ct = default)
        => _context.Users.Include(u => u.RefreshTokens)
                         .FirstOrDefaultAsync(u => u.RefreshTokens.Any(rt => rt.Token == refreshToken), ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default)
        => await _context.Users.AddAsync(user, ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default)
        => _context.Users.AsNoTracking().AnyAsync(u => u.Username == username, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        => _context.Users.AsNoTracking().AnyAsync(u => u.Email == email, ct);
}
