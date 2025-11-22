using Template.Modules.Users.Dtos;

namespace Template.Modules.Users.Services;

public interface IUserService
{
    Task<UserDto> CreateAsync(CreateUserDto dto);
    Task AssignRoleAsync(string userId, string role);
    Task<UserDto> UpdateAsync(string userId, UpdateUserDto dto);
    Task DeleteAsync(string userId);
    Task<UserDto?> GetByIdAsync(string id);
    Task<List<UserDto>> GetAllAsync();
}
