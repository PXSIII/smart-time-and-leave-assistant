using Microsoft.AspNetCore.Mvc;

namespace SmartTime.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int CurrentUserId => int.Parse(User.FindFirst("uid")!.Value);

    /// <summary>Employee id of the logged-in user, or null if the account has no employee record.</summary>
    protected int? CurrentEmployeeId =>
        int.TryParse(User.FindFirst("eid")?.Value, out var id) ? id : null;

    protected bool HasRole(string role) => User.IsInRole(role);

    /// <summary>Uniform error body: { "message": "..." } so the frontend can show it directly.</summary>
    protected ObjectResult Error(int status, string message, object? extra = null) =>
        StatusCode(status, extra == null ? new { message } : new { message, details = extra });

    protected static bool Blank(string? s) => string.IsNullOrWhiteSpace(s);
}
