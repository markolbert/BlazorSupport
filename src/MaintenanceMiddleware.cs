#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// MaintenanceMiddleware.cs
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

using J4JSoftware.BlazorSupport.Services;
using Microsoft.AspNetCore.Http;

namespace J4JSoftware.BlazorSupport.Middleware;

public sealed class MaintenanceMiddleware(
    RequestDelegate next,
    IMaintenanceModeSettings settings)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (settings.Enabled)
        {
            // Block SignalR connections to drop active users and prevent reconnections
            if (context.Request.Path.StartsWithSegments("/_blazor"))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            // Allow the static maintenance page to load
            if (context.Request.Path.Equals(settings.MaintenancePagePath, StringComparison.OrdinalIgnoreCase))
            {
                await next(context);
                return;
            }

            // Allow MapStaticAssets() endpoints (CSS, JS, fonts, etc.) to execute at the end of the pipeline
            var endpoint = context.GetEndpoint();

            var isStaticAsset = (endpoint?.DisplayName?.StartsWith("StaticAsset", StringComparison.OrdinalIgnoreCase) ?? false)
                                || Path.HasExtension(context.Request.Path.Value);

            if (isStaticAsset)
            {
                await next(context);
                return;
            }

            // Redirect all other traffic to the static page
            context.Response.Redirect(settings.MaintenancePagePath);
            return;
        }

        await next(context);
    }
}

public class MaintenanceMiddleware<TSettings> : IDisposable
where TSettings: SiteSettingsBase, IMaintenanceModeSupported
{
    private readonly SiteSettingsService<TSettings> _siteSettingsService;
    private readonly RequestDelegate _next;
    private readonly string _maintenanceLink;

    private bool _maintenanceModeEnabled;

    public MaintenanceMiddleware(
        RequestDelegate next,
        SiteSettingsService<TSettings> siteSettingsService,
        string maintenanceLink
    )
    {
        _next = next;
        _siteSettingsService = siteSettingsService;
        _maintenanceLink = maintenanceLink;

        _maintenanceModeEnabled = _siteSettingsService.Current.MaintenanceModeEnabled;

        _siteSettingsService.Changed += SiteSettingsServiceOnChanged;
    }

    private void SiteSettingsServiceOnChanged()
    {
        // ReSharper disable once RedundantCheckBeforeAssignment
        if( _siteSettingsService.Current.MaintenanceModeEnabled == _maintenanceModeEnabled )
            return;

        _maintenanceModeEnabled = _siteSettingsService.Current.MaintenanceModeEnabled;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_maintenanceModeEnabled)
        {
            // Block SignalR connections to drop active users and prevent reconnections
            if (context.Request.Path.StartsWithSegments("/_blazor"))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            // Allow the static maintenance page to load
            if (context.Request.Path.Equals(_maintenanceLink, StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            // Allow MapStaticAssets() endpoints (CSS, JS, fonts, etc.) to execute at the end of the pipeline
            var endpoint = context.GetEndpoint();

            var isStaticAsset = (endpoint?.DisplayName?.StartsWith("StaticAsset", StringComparison.OrdinalIgnoreCase) ?? false)
                                || Path.HasExtension(context.Request.Path.Value);

            if (isStaticAsset)
            {
                await _next(context);
                return;
            }

            // Redirect all other traffic to the static page
            context.Response.Redirect(_maintenanceLink);
            return;
        }

        await _next(context);
    }
    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _siteSettingsService.Changed -= SiteSettingsServiceOnChanged;
    }
}
