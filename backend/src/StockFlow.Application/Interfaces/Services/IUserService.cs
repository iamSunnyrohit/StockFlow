using StockFlow.Application.DTOs.Auth;

namespace StockFlow.Application.Interfaces.Services;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default);

    Task<UserDto> CreateAsync(
        CreateUserRequest request, CancellationToken cancellationToken = default);
}
