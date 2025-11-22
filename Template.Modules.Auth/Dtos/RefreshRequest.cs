namespace Template.Modules.Auth.Dtos;

public class RefreshRequest
{
    public string UserName { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}
