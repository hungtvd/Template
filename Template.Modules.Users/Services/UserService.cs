using Microsoft.AspNetCore.Identity;
using System.Text.Json;
using Template.Core.Entities;
using Template.Core.Services;
using Template.Modules.Users.Dtos;

namespace Template.Modules.Users.Services;

public class UserService : IUserService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAuditService _auditService;
    private readonly ICurrentUserService _currentUserService;

    public UserService(UserManager<IdentityUser> userManager, IAuditService auditService, ICurrentUserService currentUserService)
    {
        _userManager = userManager;
        _auditService = auditService;
        _currentUserService = currentUserService;
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        var user = new IdentityUser { UserName = dto.UserName, Email = dto.Email };
        var res = await _userManager.CreateAsync(user, dto.Password);
        if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));
        if (!string.IsNullOrEmpty(dto.Role)) await _userManager.AddToRoleAsync(user, dto.Role);
        var created = new UserDto { Id = user.Id, UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty };

        // Audit: Added
        var newValues = JsonSerializer.Serialize(new { created.Id, created.UserName, created.Email, Role = dto.Role });
        await _auditService.AddAsync(new AuditLog
        {
            EntityName = "User",
            EntityId = user.Id,
            Action = "Added",
            ChangedBy = _currentUserService.GetUserId(),
            NewValues = newValues
        });

        return created;
    }

    public async Task AssignRoleAsync(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId) ?? throw new Exception("User not found");
        var oldRoles = await _userManager.GetRolesAsync(user);
        await _userManager.AddToRoleAsync(user, role);
        var newRoles = await _userManager.GetRolesAsync(user);

        // Audit: role assignment
        await _auditService.AddAsync(new AuditLog
        {
            EntityName = "User",
            EntityId = user.Id,
            Action = "Modified",
            ChangedBy = _currentUserService.GetUserId(),
            OldValues = JsonSerializer.Serialize(new { Roles = oldRoles }),
            NewValues = JsonSerializer.Serialize(new { Roles = newRoles })
        });
    }

    public async Task<UserDto?> GetByIdAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return null;
        return new UserDto { Id = user.Id, UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty };
    }

    public async Task<List<UserDto>> GetAllAsync()
    {
        var users = _userManager.Users.ToList();
        return users.Select(u => new UserDto { Id = u.Id, UserName = u.UserName ?? string.Empty, Email = u.Email ?? string.Empty }).ToList();
    }

    public async Task<UserDto> UpdateAsync(string userId, UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(userId) ?? throw new Exception("User not found");
        var oldSnapshot = new { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = await _userManager.GetRolesAsync(user) };

        if (!string.IsNullOrEmpty(dto.UserName)) user.UserName = dto.UserName;
        if (!string.IsNullOrEmpty(dto.Email)) user.Email = dto.Email;

        var res = await _userManager.UpdateAsync(user);
        if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));

        if (!string.IsNullOrEmpty(dto.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var pres = await _userManager.ResetPasswordAsync(user, token, dto.Password);
            if (!pres.Succeeded) throw new Exception(string.Join(";", pres.Errors.Select(e => e.Description)));
        }

        if (!string.IsNullOrEmpty(dto.Role))
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(dto.Role))
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, dto.Role);
            }
        }

        var updated = new UserDto { Id = user.Id, UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty };

        await _auditService.AddAsync(new AuditLog
        {
            EntityName = "User",
            EntityId = user.Id,
            Action = "Modified",
            ChangedBy = _currentUserService.GetUserId(),
            OldValues = JsonSerializer.Serialize(oldSnapshot),
            NewValues = JsonSerializer.Serialize(updated)
        });

        return updated;
    }

    public async Task DeleteAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId) ?? throw new Exception("User not found");
        var oldSnapshot = new { Id = user.Id, UserName = user.UserName, Email = user.Email, Roles = await _userManager.GetRolesAsync(user) };

        var res = await _userManager.DeleteAsync(user);
        if (!res.Succeeded) throw new Exception(string.Join(";", res.Errors.Select(e => e.Description)));

        await _auditService.AddAsync(new AuditLog
        {
            EntityName = "User",
            EntityId = user.Id,
            Action = "Deleted",
            ChangedBy = _currentUserService.GetUserId(),
            OldValues = JsonSerializer.Serialize(oldSnapshot)
        });
    }
}
