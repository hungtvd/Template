using Template.Modules.Auth.Dtos;

namespace Template.Modules.Auth.Services;

public interface IAuthService
{
    Task<TokenResult?> LoginAsync(LoginDto dto);
    Task<TokenResult?> RefreshAsync(RefreshRequest dto);
    Task LogoutAsync(string userId);
}
