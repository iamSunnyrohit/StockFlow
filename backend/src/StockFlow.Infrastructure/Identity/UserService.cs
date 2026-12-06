using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Common;
using StockFlow.Application.Common.Exceptions;
using StockFlow.Application.DTOs.Auth;
using StockFlow.Application.Interfaces.Services;

namespace StockFlow.Infrastructure.Identity;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _users;

    public UserService(UserManager<ApplicationUser> users)
    {
        _users = users;
    }

    public async Task<IReadOnlyList<UserDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _users.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync(cancellationToken);

        var result = new List<UserDto>(users.Count);

        foreach (var user in users)
        {
            // One query per user: fine for the handful of staff accounts
            // an inventory system has.
            var roles = await _users.GetRolesAsync(user);
            result.Add(UserMapper.ToDto(user, roles));
        }

        return result;
    }

    public async Task<UserDto?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(id.ToString());

        if (user is null)
        {
            return null;
        }

        var roles = await _users.GetRolesAsync(user);

        return UserMapper.ToDto(user, roles);
    }

    public async Task<UserDto> CreateAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        var fullName = request.FullName?.Trim() ?? string.Empty;

        if (email.Length == 0 || email.Length > 254
            || !MailAddress.TryCreate(email, out var parsed)
            || parsed.Address != email)
        {
            throw new ValidationException("A valid email address is required.");
        }

        if (fullName.Length == 0)
            throw new ValidationException("Full name is required.");

        if (fullName.Length > 150)
            throw new ValidationException(
                "Full name cannot exceed 150 characters.");

        var role = Roles.All.FirstOrDefault(r => string.Equals(
            r, request.Role?.Trim(), StringComparison.OrdinalIgnoreCase));

        if (role is null)
        {
            throw new ValidationException(
                $"Role must be one of: {string.Join(", ", Roles.All)}.");
        }

        if (await _users.FindByEmailAsync(email) is not null)
        {
            throw new ConflictException(
                $"A user with email '{email}' already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var created = await _users.CreateAsync(user, request.Password ?? string.Empty);

        if (!created.Succeeded)
        {
            throw new ValidationException(string.Join(
                " ", created.Errors.Select(e => e.Description)));
        }

        var assigned = await _users.AddToRoleAsync(user, role);

        if (!assigned.Succeeded)
        {
            await _users.DeleteAsync(user);
            throw new ValidationException("The role could not be assigned.");
        }

        return UserMapper.ToDto(user, new[] { role });
    }
}
