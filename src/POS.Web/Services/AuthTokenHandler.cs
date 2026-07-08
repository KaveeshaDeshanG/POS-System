using System.Net.Http.Headers;

namespace POS.Web.Services;

public class AuthTokenHandler : DelegatingHandler
{
    private readonly AuthStateService _authState;

    public AuthTokenHandler(AuthStateService authState) => _authState = authState;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = _authState.Session?.AccessToken;
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, cancellationToken);
    }
}
