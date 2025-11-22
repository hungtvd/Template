namespace Template.Core.Exceptions;

using Template.Core.Enums;
using Template.Core.Extensions;

public class DomainException : Exception
{
    public ResultCode Code { get; }

    public DomainException(ResultCode code) : base(code.GetDescription())
    {
        Code = code;
    }

    public DomainException(ResultCode code, string? message) : base(message ?? code.GetDescription())
    {
        Code = code;
    }

    public DomainException(ResultCode code, string? message, Exception inner) : base(message ?? code.GetDescription(), inner)
    {
        Code = code;
    }
}
