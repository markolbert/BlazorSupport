using System.Globalization;
using System.Text;


using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace J4JSoftware.BlazorSupport.Components;

public partial class J4JCalendar
{
    [ Parameter ]
    public bool DisplayOnly { get; set; }

    [ Parameter ]
    public bool CanChangeMonth { get; set; } = true;

    [ Parameter ]
    public bool DaysOfWeekClickable { get; set; }

    [ Parameter ]
    public EventCallback<CalendarArgs> UpdateCalendarInfo { get; set; }

    [ Parameter ]
    public EventCallback<DowClickedArgs> DayOfWeekClicked { get; set; }

    [ Parameter ]
    public EventCallback<CalendarDay> DayClicked { get; set; }

    [ Parameter ]
    public RenderFragment<DateOnly>? CellTemplate { get; set; }

    private readonly List<CalendarDay> _calendarDays = [];
    private DateTime _firstOfMonth = DateTime.Today.AddDays( -DateTime.Today.Day + 1 );

    private string CurrentMonthName =>
        _firstOfMonth.ToString( "MMMM", CultureInfo.CurrentCulture );

    private int CurrentYear => _firstOfMonth.Year;

    public async Task Regenerate()
    {
        await GetCalendarDaysAsync();
    }

    protected override async Task OnInitializedAsync()
    {
        await GetCalendarDaysAsync();
    }

    private async Task GetCalendarDaysAsync()
    {
        _calendarDays.Clear();

        var startDayOfWeek = (int) _firstOfMonth.DayOfWeek;
        var totalDaysInMonth =
            DateTime.DaysInMonth( _firstOfMonth.Year, _firstOfMonth.Month );

        // Padding days from previous month
        for( var i = startDayOfWeek - 1; i >= 0; i-- )
        {
            _calendarDays.Add( new CalendarDay( DateOnly.FromDateTime( _firstOfMonth
                                                   .AddDays( -i - 1 ) ) ) );
        }

        // Current month days
        for( var i = 1; i <= totalDaysInMonth; i++ )
        {
            var date = new DateTime( _firstOfMonth.Year, _firstOfMonth.Month, i );
            _calendarDays.Add( new CalendarDay( DateOnly.FromDateTime( date ) ) );
        }

        await UpdateCalendarInfo.InvokeAsync( new CalendarArgs( _firstOfMonth,
                                                  _calendarDays ) );

        StateHasChanged();
    }

    private async Task PreviousMonthAsync( MouseEventArgs args )
    {
        _firstOfMonth = _firstOfMonth.AddMonths( -1 );

        await GetCalendarDaysAsync();
    }

    private async Task NextMonthAsync( MouseEventArgs args )
    {
        _firstOfMonth = _firstOfMonth.AddMonths( 1 );

        await GetCalendarDaysAsync();
    }

    private async Task ToggleDateExclusionAsync( CalendarDay calDay )
    {
        await DayClicked.InvokeAsync( calDay );
    }

    private async Task ToggleDowExclusionAsync( DayOfWeek dow )
    {
        var firstDayDisplayed =
            DateOnly.FromDateTime( _firstOfMonth.AddDays( -(int) _firstOfMonth
                                                             .DayOfWeek ) );
        var curDow = firstDayDisplayed.AddDays( (int) dow );

        var dowDisplayed = new List<CalendarDay>();

        while( curDow.Month == _firstOfMonth.Month )
        {
            // have to grab CalendarDay from the current display
            // list so when its display parameters get adjusted the display
            // will update to reflect the changes
            dowDisplayed.Add( _calendarDays.First( cd => cd.Date == curDow ) );

            curDow = curDow.AddDays( 7 );
        }

        var args = new DowClickedArgs( dow, dowDisplayed );

        await DayOfWeekClicked.InvokeAsync( args );
    }

    private static string GetDayCellClass( CalendarDay calDay )
    {
        var sb = new StringBuilder();

        if( calDay.State.HasFlag( DayState.Inactive ) )
            sb.Append( "inactive " );

        sb.Append( calDay.State.HasFlag( DayState.Clickable )
                       ? "calendar-day"
                       : "calendar-day-unclickable" );

        return sb.ToString();
    }

    private static bool IsDayCellClickable( CalendarDay calDay ) =>
        calDay.State.HasFlag( DayState.Clickable );
}
