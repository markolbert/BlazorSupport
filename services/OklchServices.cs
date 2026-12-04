#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// OklchServices.cs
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

using Microsoft.AspNetCore.Hosting;

namespace J4JSoftware.BlazorEmailBased.Services;

public class OklchServices : IDisposable
{
    private readonly SiteSettingsService<EmailBasedSettings> _siteSettingsService;
    private readonly IWebHostEnvironment _webHostEnv;
    private readonly Dictionary<int, string> _idColors = [];

    private double? _chromaOverride;

    public OklchServices(
        SiteSettingsService<EmailBasedSettings> siteSettingsService,
        IWebHostEnvironment webHostEnv
        )
    {
        _webHostEnv = webHostEnv;
        _siteSettingsService = siteSettingsService;

        var globalsPath = Path.Combine(_webHostEnv.WebRootPath,
                                       _siteSettingsService.Current.IdColorSettings.CssGlobalsPath);

        _siteSettingsService.Current.OnBackgroundColorChanged(globalsPath);
        _chromaOverride = _siteSettingsService.Current.IdColorSettings.BackgroundColorChromaOverride;

        _siteSettingsService.Changed += SiteSettingsServiceOnChanged;
    }

    private void SiteSettingsServiceOnChanged()
    {
        var path = Path.Combine( _webHostEnv.WebRootPath, _siteSettingsService.Current.IdColorSettings.CssGlobalsPath );
        _siteSettingsService.Current.OnBackgroundColorChanged( path );

        // ReSharper disable once RedundantCheckBeforeAssignment
        var curChroma = _chromaOverride ?? 0.0;
        var settingsChroma = _siteSettingsService.Current.IdColorSettings.BackgroundColorChromaOverride ?? 0.0;
        var chromaChanged = Math.Abs( curChroma - settingsChroma ) <= IdColorSettings.ChromaTolerance;

        if( chromaChanged )
            _chromaOverride = _siteSettingsService.Current.IdColorSettings.BackgroundColorChromaOverride;
    }

    public bool ColorsDefined => _idColors.Count > 0;

    public void GenerateIdComplements( List<int> memberIds, bool forceRegeneration = false )
    {
        // if we've never created complements, make sure we do
        if( _idColors.Count == 0 )
            forceRegeneration = true;

        // if complements exist, make sure their member ids match what
        // we were given
        if( !forceRegeneration )
        {
            var existingIds = _idColors.Select( kvp => kvp.Key ).ToHashSet();
            existingIds.ExceptWith( memberIds );

            if( existingIds.Count > 0 )
                forceRegeneration = true;
        }

        if( !forceRegeneration )
            return;

        var colors =
            _siteSettingsService.Current.FirstIdComplement!.GetHexRgbComplements( memberIds.Count, _chromaOverride );

        _idColors.Clear();

        var idx = 0;

        foreach( var memberId in memberIds )
        {
            _idColors.Add( memberId, colors[ idx ] );

            idx++;
        }
    }

    public string this[ int id, bool inclHash = true ]
    {
        get
        {
            if( _idColors.TryGetValue( id, out var hexRgb ) )
                return inclHash ? hexRgb : hexRgb[ 1.. ];

            return "#000000";
        }
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _siteSettingsService.Changed -= SiteSettingsServiceOnChanged;
    }
}
