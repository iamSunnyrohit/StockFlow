using StockFlow.Application.DTOs.Auth;

namespace StockFlow.Application.Interfaces.Services;

public interface IAuthService
{
    // Returns null for ANY failure (unknown email, wrong password, inactive
    // or locked account) so the response never reveals which one it was.
    Task<LoginResponseDto?> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken = default);

    Task<UserDto?> GetCurrentUserAsync(
        Guid userId, CancellationToken cancellationToken = default);
}
