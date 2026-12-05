using System.Security.Claims;
using J4JSoftware.BlazorSupport.Services;
using Microsoft.AspNetCore.Authentication;

namespace J4JSoftware.BlazorSupport;

public class SuperUserClaimsTransformation<TSettings> : IClaimsTransformation, IDisposable
    where TSettings : SiteSettingsBase, ISuperUserEmail
{
    public const string PolicyName = "SuperUser";
    public const string ClaimType = "IsSuperUser";

    private readonly SiteSettingsService<TSettings> _settingsService;

    private string _superUserEmail;

    public SuperUserClaimsTransformation(SiteSettingsService<TSettings> settingsService)
    {
        _settingsService = settingsService;

        _superUserEmail = _settingsService.Current.SuperUserEmail;
        _settingsService.Changed += SettingsServiceOnChanged;
    }

    private void SettingsServiceOnChanged()
    {
        if(!_superUserEmail.Equals(_settingsService.Current.SuperUserEmail, StringComparison.OrdinalIgnoreCase))
            _superUserEmail = _settingsService.Current.SuperUserEmail;
    }

    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return Task.FromResult(principal);

        var userEmail = principal.FindFirstValue(ClaimTypes.Email);

        if( string.IsNullOrWhiteSpace( _superUserEmail )
        || !string.Equals( userEmail, _superUserEmail, StringComparison.OrdinalIgnoreCase )
        || principal.HasClaim( "IsSuperUser", "true" ) )
            return Task.FromResult( principal );

        var clone = principal.Clone();
        
        var identity = (ClaimsIdentity)clone.Identity!;
        identity.AddClaim(new Claim(ClaimType, "true"));

        return Task.FromResult(clone);
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _settingsService.Changed -= SettingsServiceOnChanged;
    }
}
