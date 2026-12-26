// AI-generated change (Claude, Anthropic): clear message when linked records block a delete. Not part of the CI7250 submission.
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
    private readonly ILogger<ApiErrorFilter> _logger;

    public ApiErrorFilter(IModelMetadataProvider metadata, ILogger<ApiErrorFilter> logger)
    {
        _metadata = metadata;
        _logger = logger;
    }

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
            // Server errors: the body can hold a stack trace and request headers (token, API key),
            // so it goes to the log only and the user sees a short message.
            ApiException { StatusCode: >= HttpStatusCode.InternalServerError } api => LogServerError(api, context),
            ApiException api => api.Message,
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

    private string LogServerError(ApiException api, ExceptionContext context)
    {
        _logger.LogError("IMS API returned {Status} for {Method} {Path}: {Details}",
            (int)api.StatusCode, context.HttpContext.Request.Method, context.HttpContext.Request.Path, api.Message);
        return "The IMS API had an unexpected problem and nothing was changed. The details are in the log.";
    }
}
