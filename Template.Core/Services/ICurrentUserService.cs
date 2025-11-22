namespace Template.Core.Services;

public interface ICurrentUserService
{
    /// <summary>
    /// Trả về user id hoặc null nếu không có
    /// </summary>
    string? GetUserId();

    /// <summary>
    /// Trả về user name hoặc null
    /// </summary>
    string? GetUserName();
}
