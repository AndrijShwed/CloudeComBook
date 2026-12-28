using System.Net.Http.Headers;

namespace CloudComBook.Web.Services;

public class JwtAuthorizationHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<JwtAuthorizationHandler> _logger;

    public JwtAuthorizationHandler(
        IHttpContextAccessor httpContextAccessor,
        ILogger<JwtAuthorizationHandler> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var context = _httpContextAccessor.HttpContext;
        var user = context?.User;

        var token = user?.FindFirst("AccessToken")?.Value;

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }
        else
        {
            _logger.LogWarning(
                "JWT DEBUG: Token not found. ContextAvailable={ContextAvailable}, Authenticated={Authenticated}",
                context != null,
                user?.Identity?.IsAuthenticated);
        }

        var isSuperAdmin = user?.IsInRole("superadmin") == true;
        var communityCookie = context?.Request.Cookies["community_id"];


        if (isSuperAdmin
            && int.TryParse(communityCookie, out var communityId)
            && communityId > 0)
        {
            request.Headers.Remove("X-Community-Id");
            request.Headers.Add("X-Community-Id", communityId.ToString());
        }

        var outgoingCommunityId =
            request.Headers.TryGetValues("X-Community-Id", out var values)
                ? values.FirstOrDefault()
                : "NOT SET";

        return base.SendAsync(request, cancellationToken);
    }
}