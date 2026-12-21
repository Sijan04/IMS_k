using IMS.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IMS.Api.Controllers;

// Common base for all API controllers: every endpoint needs a logged-in user unless marked [AllowAnonymous].
[ApiController]
[Authorize]
public abstract class ImsControllerBase : ControllerBase
{
    // Turns a service outcome into the matching HTTP response.
    protected ActionResult<T> ToResponse<T>(ServiceResult<T> result) => result.Kind switch
    {
        ResultKind.Ok => Ok(result.Value),
        ResultKind.NotFound => NotFound(),
        ResultKind.Forbidden => StatusCode(StatusCodes.Status403Forbidden, result.Error),
        _ => BadRequest(result.Error)
    };
}
