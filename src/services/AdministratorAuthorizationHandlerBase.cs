#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// AdministratorAuthorizationHandler.cs
//
// This file is part of JumpForJoy Software's BlazorEmailBased package.
// 
// BlazorEmailBased is free software: you can redistribute it and/or modify it 
// under the terms of the GNU General Public License as published by the 
// Free Software Foundation, either version 3 of the License, or 
// (at your option) any later version.
// 
// BlazorEmailBased is distributed in the hope that it will be useful, but 
// WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY 
// or FITNESS FOR A PARTICULAR PURPOSE. See the GNU General Public License 
// for more details.
// 
// You should have received a copy of the GNU General Public License along 
// with BlazorEmailBased. If not, see <https://www.gnu.org/licenses/>.
#endregion

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace J4JSoftware.BlazorSupport.Services;

public abstract class AdministratorAuthorizationHandlerBase<TUser, TUserKey, TSettings> : AuthorizationHandler<AdministratorRequirement>,
    IDisposable
    where TUser : IdentityUser<TUserKey>, IAdministrator
    where TUserKey : struct, IEquatable<TUserKey>
    where TSettings : SiteSettingsBase
{
    private readonly UserManager<TUser> _userManager;
    private readonly SiteSettingsService<TSettings> _siteSettingsService;

    protected AdministratorAuthorizationHandlerBase(
        UserManager<TUser> userManager,
        SiteSettingsService<TSettings> siteSettingsService
    )
    {
        _userManager = userManager;
        _siteSettingsService = siteSettingsService;

        _siteSettingsService.Changed += SiteSettingsServiceOnChanged;
    }

    protected virtual void SiteSettingsServiceOnChanged()
    {
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        AdministratorRequirement requirement
    )
    {
        if( context.User.Identity?.IsAuthenticated != true )
            return;

        var member = await _userManager.GetUserAsync( context.User );

        if( member != null && MeetsAdministratorRequirement( member ) )
            context.Succeed( requirement );
    }

    protected virtual bool MeetsAdministratorRequirement(TUser member) => member.IsAdministrator;

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _userManager.Dispose();
        _siteSettingsService.Dispose();
    }
}
