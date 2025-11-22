namespace Template.Core.Exceptions;

using Template.Core.Enums;

public class NotFoundException : DomainException
{
    public NotFoundException() : base(ResultCode.NotFound) { }
    public NotFoundException(string message) : base(ResultCode.NotFound, message) { }
    public NotFoundException(string message, Exception inner) : base(ResultCode.NotFound, message, inner) { }
}
