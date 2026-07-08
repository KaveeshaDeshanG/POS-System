using POS.Application.DTOs;

namespace POS.Web.Services;

public class AuthStateService
{
    private AuthResponseDto? _session;
    public event Action? OnChange;

    public AuthResponseDto? Session => _session;
    public bool IsAuthenticated => _session is not null && _session.AccessTokenExpires > DateTime.UtcNow;
    public bool IsAdmin => _session?.Roles.Contains("Admin") == true;
    public bool IsCashier => _session?.Roles.Contains("Cashier") == true;
    public string UserName => _session?.FullName ?? string.Empty;
    public string UserEmail => _session?.Email ?? string.Empty;
    public string UserId => _session?.UserId ?? string.Empty;
    public DateTime? AccessTokenExpires => _session?.AccessTokenExpires;
    public string? RefreshToken => _session?.RefreshToken;

    public void SetSession(AuthResponseDto session)
    {
        _session = session;
        OnChange?.Invoke();
    }

    public void UpdateTokens(TokenResponseDto tokens)
    {
        if (_session is null) return;
        _session = _session with
        {
            AccessToken = tokens.AccessToken,
            RefreshToken = tokens.RefreshToken,
            AccessTokenExpires = tokens.AccessTokenExpires,
            RefreshTokenExpires = tokens.RefreshTokenExpires
        };
        OnChange?.Invoke();
    }

    public void Logout()
    {
        _session = null;
        OnChange?.Invoke();
    }

    public bool NeedsRefresh()
    {
        if (_session is null) return false;
        return _session.AccessTokenExpires <= DateTime.UtcNow.AddMinutes(2);
    }
}
