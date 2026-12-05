#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// SiteSettingsService.cs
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

using Microsoft.Extensions.Options;

namespace J4JSoftware.BlazorSupport.Services;

public sealed class SiteSettingsService<TSettings> : IDisposable
where TSettings: SiteSettingsBase
{
    public event Action? Changed;

    private readonly IDisposable? _subscription;

    public SiteSettingsService( IOptionsMonitor<TSettings> monitor )
    {
        Current = monitor.CurrentValue;

        _subscription = monitor.OnChange( updated =>
        {
            // Ignore duplicate file-watcher fires if values didn't actually change
            if( updated == Current ) return;

            Current = updated;
            Changed?.Invoke();
        } );
    }

    public TSettings Current { get; private set; }

    public void Dispose() => _subscription?.Dispose();
}