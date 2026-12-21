using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace IMS.Web.Services;

// Turns API problems into friendly pages instead of crashes:
//  API not running -> message; 401 (token expired) -> back to login; 403 -> "not allowed"; other -> message.
public class ApiErrorFilter : IAsyncExceptionFilter
{
    private readonly IModelMetadataProvider _metadata;
    public ApiErrorFilter(IModelMetadataProvider metadata) => _metadata = metadata;

    public async Task OnExceptionAsync(ExceptionContext context)
    {
        if (context.Exception is ApiException { StatusCode: HttpStatusCode.Unauthorized })
        {
            await context.HttpContext.SignOutAsync();
            context.Result = new RedirectToActionResult("Login", "Account",
                new { returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString });
            context.ExceptionHandled = true;
            return;
        }

        string? message = context.Exception switch
        {
            HttpRequestException => "Cannot reach the IMS API. Make sure the IMS.Api project is running (http://localhost:5100).",
            TaskCanceledException => "The IMS API did not answer in time.",
            ApiException { StatusCode: HttpStatusCode.Forbidden } api => $"You are not allowed to do this. {api.Message}",
            ApiException api => $"The API returned an error ({(int)api.StatusCode}): {api.Message}",
            _ => null
        };
        if (message is null) return;

        context.Result = new ViewResult
        {
            ViewName = "ApiError",
            ViewData = new ViewDataDictionary(_metadata, context.ModelState) { ["Message"] = message }
        };
        context.ExceptionHandled = true;
    }
}
