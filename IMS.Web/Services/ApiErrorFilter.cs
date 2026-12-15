using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace IMS.Web.Services;

// Shows a friendly page instead of a crash when the API is not running or rejects a request.
public class ApiErrorFilter : IExceptionFilter
{
    private readonly IModelMetadataProvider _metadata;
    public ApiErrorFilter(IModelMetadataProvider metadata) => _metadata = metadata;

    public void OnException(ExceptionContext context)
    {
        string? message = context.Exception switch
        {
            HttpRequestException => "Cannot reach the IMS API. Make sure the IMS.Api project is running (http://localhost:5100).",
            TaskCanceledException => "The IMS API did not answer in time.",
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
