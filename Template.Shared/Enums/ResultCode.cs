using System.ComponentModel;

namespace Template.Shared.Enums;

public enum ResultCode
{
    [Description("Success")]
    Success = 0,

    // Client errors
    [Description("Validation error")]
    ValidationError = 1000,

    [Description("Resource not found")]
    NotFound = 1001,

    [Description("Unauthorized")]
    Unauthorized = 1002,

    [Description("Forbidden")]
    Forbidden = 1003,

    [Description("Conflict")]
    Conflict = 1004,

    // Server errors
    [Description("Internal server error")]
    InternalError = 5000
}
