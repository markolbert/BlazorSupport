#region copyright
// Copyright (c) 2026 Mark A. Olbert 
// https://www.JumpForJoySoftware.com
// CalendarArgs.cs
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

namespace J4JSoftware.BlazorSupport;

public record CalendarArgs( DateOnly FirstOfMonth, List<CalendarDay> CalendarDays )
{
    public CalendarArgs(
        DateTime firstOfMonth,
        List<CalendarDay> calendarDays
    )
        : this( DateOnly.FromDateTime( firstOfMonth ), calendarDays )
    {
    }
}
