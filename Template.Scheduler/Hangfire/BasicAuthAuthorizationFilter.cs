using Hangfire.Dashboard;
using System.Text;

namespace Template.Scheduler.Hangfire;

public class BasicAuthAuthorizationFilter : IDashboardAuthorizationFilter
{
    private readonly string _user;
    private readonly string _pass;

    public BasicAuthAuthorizationFilter(string user, string pass)
    {
        _user = user;
        _pass = pass;
    }

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        if (httpContext.User?.Identity?.IsAuthenticated == true) return true;

        var authHeader = httpContext.Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader)) { Challenge(httpContext); return false; }
        if (!authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase)) { Challenge(httpContext); return false; }

        var token = authHeader.Substring("Basic ".Length).Trim();
        string? credentialString;
        try { credentialString = Encoding.UTF8.GetString(Convert.FromBase64String(token)); }
        catch { Challenge(httpContext); return false; }

        var parts = credentialString.Split(':', 2);
        if (parts.Length != 2) { Challenge(httpContext); return false; }

        var user = parts[0];
        var pass = parts[1];
        if (user == _user && pass == _pass) return true;

        Challenge(httpContext);
        return false;
    }

    private static void Challenge(Microsoft.AspNetCore.Http.HttpContext httpContext)
    {
        httpContext.Response.Headers["WWW-Authenticate"] = "Basic realm=\"Hangfire\"";
        httpContext.Response.StatusCode = 401;
    }
}
