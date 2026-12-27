# J4JCalendar Component

`J4JCalendar.razor` defines a *Razor component* which displays a simple
calendar that can be used to select dates.

Note that, as implemented, the calendar only picks *days*, not *dates and
times*. That's because my use case was for events that always occur
at the same time.

It's called `J4JCalendar` to avoid name collisions.

`J4JCalendar` depends on certain CSS classes being defined. See
[calendar css](calendar-css.md) for details.

## Features

- Clicking a day toggles whether it is selected
- (optional) Clicking a day of the week column header selects that
day of the week in perpetuity. However, users can click a specific
day of the week to unselect it.

## How It Works

The calendar component uses the Blazor `Parameter` system to communicate
with whatever page (the *host page*) it is embedded in.

### Property Parameters

There are four property parameters:

| Property Parameter  | Type | Description |
| ------------------- | ---- | ----------- |
| DisplayOnly | bool | **true** disables all user selection<br/>**false** enables user selection |
| CanChangeMonth | bool | **true** user can change months<br/>**false** user can't change month |
| DaysOfWeekClickable | bool | **true** makes day of week headers clickable<br/>**false** disables|
| CellTemplate | RenderFragment&lt;DateOnly&gt;?| if set, overrides the default rendering for each cell in the calendar|

### Callbacks

The remaining parameters are `EventCallback` parameters which are raised
to tell the host page that something has happened, and to request
information about how the calendar should be displayed on update.

#### UpdateCalendarInfo

```csharp
[ Parameter ]
public EventCallback<CalendarArgs> UpdateCalendarInfo { get; set; }
```

Raised when:

- the calendar is first initialized
- the calendar's `Regenerate()` method was called
- the calendar was moved to a different month

The callback gives the host page a chance
to define what the calendar should look like given its current state. It
does this by passing an instance of [CalendarArgs](calendar-args.md),
which lets the host page define things like background colors for
selected or unselected days in the current month.

#### DayOfWeekClicked

```csharp
[ Parameter ]
public EventCallback<DowClickedArgs> DayOfWeekClicked { get; set; }
```

Raised when a day of the week header cell is clicked.

The callback gives the host page a chance to update whatever records it
is keeping about the clicked days in the current month, and to define
how they should appear. It does this by passing an instance of
[DowClickedArgs](dow-clicked-args.md).

#### DayClicked

```csharp
[ Parameter ]
public EventCallback<CalendarDay> DayClicked { get; set; }
```

Raised when a day within the displayed calendar is clicked.

The callback gives the host page a chance to update whatever records it
is keeping about the clicked day, and to define how the clicked day
should appear. It does this by passing an instance of
[CalendarDay](calendar-day.md).

## Usage

### Using Default Cell Template

If you don't need to use a custom cell template, you embed the component
in a page like this:

```html
<J4JCalendar UpdateCalendarInfo="OnUpdateCalendarInfo"
             Display="false"
             DayClicked="ToggleDay"
             @key="@_calIdToken"/>
```

```csharp
@code {
    private readonly Guid _calIdToken = Guid.NewGuid();

    private void OnUpdateCalendarInfo()
    {
        ...
    }

    private void ToggleDay(CalendarDay day)
    {
        ...
    }

    ...other code
```

Note also how `@key` is set. This is needed to identify the unique
instance of the component in the running Blazor server app. FWIW,
assigning the GUID directly within the `@key` parameter like this:

```html
<J4JCalendar UpdateCalendarInfo="OnUpdateCalendarInfo"
             DayClicked="ToggleDay"
             @key="@(Guid.NewGuid())"/>
```

doesn't work...and I don't know why.

### Using a Custom Cell Template

If you have a custom cell template, you use the component like this:

```html
<J4JCalendar CanChangeMonth="true" DisplayOnly="true" UpdateCalendarInfo="OnUpdateCalendarInfo" @key="@_calId">
    <CellTemplate Context="date ">
        @if( _blockColors.TryGetValue( date, out var curColors ) )
        {
            <div class="squares">
                @foreach( var color in curColors )
                {
                    <div class="square" style="background-color: @color">&nbsp;</div>
                }
            </div>
        }
    </CellTemplate>
</J4JCalendar>
```

```csharp
@code {
    private readonly Guid _calId = Guid.NewGuid();

    private void OnUpdateCalendarInfo()
    {
        ...
    }

    private void ToggleDay(CalendarDay day)
    {
        ...
    }

    ...other code
```

[*return to readme*](../../README.md)
