using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Template.Core.Services;

namespace Template.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? GetUserId()
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx?.User?.Identity?.IsAuthenticated == true)
        {
            // try nameidentifier claim
            var id = ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(id)) return id;
            return ctx.User.Identity?.Name;
        }
        return null;
    }

    public string? GetUserName()
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx?.User?.Identity?.IsAuthenticated == true)
        {
            return ctx.User.Identity?.Name ?? ctx.User.FindFirst(ClaimTypes.Name)?.Value;
        }
        return null;
    }
}
