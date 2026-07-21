using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Domain.Exceptions;
using Microsoft.Extensions.Options;

namespace Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly JwtTokenGenerator _tokens;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        JwtTokenGenerator tokens,
        IOptions<JwtOptions> jwtOptions)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _tokens = tokens;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<TokenResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (await _users.UsernameExistsAsync(request.Username, ct))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [nameof(request.Username)] = new[] { "Username already exists." }
            });
        }

        if (await _users.EmailExistsAsync(request.Email, ct))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                [nameof(request.Email)] = new[] { "Email already exists." }
            });
        }

        var user = new AppUser
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = "User",
            CreatedOn = DateTime.UtcNow
        };

        await _users.AddAsync(user, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return await IssueTokensAsync(user, ct);
    }

    public async Task<TokenResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await _users.GetByUsernameAsync(request.Username, ct);
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        return await IssueTokensAsync(user, ct);
    }

    public async Task<TokenResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var user = await _users.GetByRefreshTokenAsync(request.RefreshToken, ct)
                   ?? throw new UnauthorizedAccessException("Invalid refresh token.");

        var existing = user.RefreshTokens.First(rt => rt.Token == request.RefreshToken);
        if (!existing.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token is no longer valid.");
        }

        existing.RevokedOn = DateTime.UtcNow;
        return await IssueTokensAsync(user, ct);
    }

    private async Task<TokenResponse> IssueTokensAsync(AppUser user, CancellationToken ct)
    {
        var (access, expires) = _tokens.CreateAccessToken(user);
        var refresh = _tokens.CreateRefreshToken();

        user.RefreshTokens.Add(new RefreshToken
        {
            Token = refresh,
            CreatedOn = DateTime.UtcNow,
            ExpiresOn = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        });

        await _unitOfWork.SaveChangesAsync(ct);

        return new TokenResponse
        {
            AccessToken = access,
            RefreshToken = refresh,
            ExpiresAt = expires
        };
    }
}
