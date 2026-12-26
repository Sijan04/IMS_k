using System.Net.Http.Headers;

namespace IMS.Web.Services;

public class BearerTokenHandler : DelegatingHandler
{
    public const string TokenClaim = "access_token";
    private readonly IHttpContextAccessor _http;

    public BearerTokenHandler(IHttpContextAccessor http) => _http = http;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = _http.HttpContext?.User.FindFirst(TokenClaim)?.Value;
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, cancellationToken);
    }
}
