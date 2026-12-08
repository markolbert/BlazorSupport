#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// SuperUserClaimsTransformation.cs
//
// This file is part of JumpForJoy Software's BlazorSupport package.
// 
// BlazorSupport is free software: you can redistribute it and/or modify it 
// under the terms of the GNU General Public License as published by the 
// Free Software Foundation, either version 3 of the License, or 
// (at your option) any later version.
// 
// BlazorSupport is distributed in the hope that it will be useful, but 
// WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY 
// or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License 
// for more details.
// 
// You should have received a copy of the GNU General Public License along 
// with BlazorSupport. If not, see <https://www.gnu.org/licenses/>.
#endregion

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
