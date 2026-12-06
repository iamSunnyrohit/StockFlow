using Microsoft.AspNetCore.Identity;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Auth;
using StockFlow.Application.Interfaces.Services;

namespace StockFlow.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IJwtTokenService _tokens;

    public AuthService(
        UserManager<ApplicationUser> users, IJwtTokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public async Task<LoginResponseDto?> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrEmpty(request.Password))
        {
            throw new ValidationException("Email and password are required.");
        }

        var user = await _users.FindByEmailAsync(request.Email.Trim());

        if (user is null || !user.IsActive)
        {
            return null;
        }

        if (await _users.IsLockedOutAsync(user))
        {
            return null;
        }

        if (!await _users.CheckPasswordAsync(user, request.Password))
        {
            await _users.AccessFailedAsync(user);
            return null;
        }

        await _users.ResetAccessFailedCountAsync(user);

        var roles = await _users.GetRolesAsync(user);
        var token = _tokens.CreateAccessToken(user, roles);

        return new LoginResponseDto
        {
            AccessToken = token.Token,
            TokenType = "Bearer",
            ExpiresAtUtc = token.ExpiresAtUtc,
            User = UserMapper.ToDto(user, roles)
        };
    }

    public async Task<UserDto?> GetCurrentUserAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId.ToString());

        if (user is null || !user.IsActive)
        {
            return null;
        }

        var roles = await _users.GetRolesAsync(user);

        return UserMapper.ToDto(user, roles);
    }
}
