using StockFlow.Application.DTOs.Auth;

namespace StockFlow.Infrastructure.Identity;

internal static class UserMapper
{
    public static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles)
    {
        return new UserDto
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles.OrderBy(r => r).ToList(),
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc
        };
    }
}
