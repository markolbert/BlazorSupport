# J4JPager Component

`J4JPager.razor` defines a *Razor component* which displays a simple
pagination control that can be used to step through a displayed
collection.

It's called `J4JPager` to avoid name collisions.

`J4JPager` depends on certain css classes being defined. See
[pager css](pager-css.md) for details.

## Features

- Supports any type of item collection via generic parameter
- Page size (number of items displayed) is user-definable (defaults
to 5)

## How It Works

The pager component uses the Blazor `Parameter` system to communicate
with whatever page (the *host page*) it is embedded in.

### Property Parameters

There are four property parameters:

| Property Parameter  | Type | Description |
| ------------------- | ---- | ----------- |
| Items | List&lt;TItem&gt; | a list of items being displayed. Note that the actual display of those items is handled by the host page's display code|
| ItemsPerPage | int | the number of items to display at a time. Values &lt;= 0 are converted to 5 |
| PageNum | int | works with the `PageNumChanged` callback to control the page being displayed|

### Callbacks: PageNumChanged

There is one `EventCallback` parameter, `PageNumChanged`:

```csharp
    [ Parameter ]
    public EventCallback<int> PageNumChanged { get; set; }
```

It is raised whenever the user clicks one of the motion buttons:

|Control Text|Action|
|------------|------|
|&#124;&lt;|moves to the first page|
|&lt;|moves to prior page|
|&gt;|moves to next page|
|&gt;&#124;|moves to the last page|

Motion controls will be grayed out and unclickable if they would
trigger a meaningless action (e.g., trying to move to the prior page
from the first page).

## Usage

You embed the component in a page like this:

```html
   <div class="my-table">
        @for( var idx = _pageNum * SiteSettings!.ItemsPerPage; idx < _families.Count && idx < ( _pageNum + 1 ) * SiteSettings!.ItemsPerPage; idx++ )
        {
            var family = _families[ idx ];

            <div class="table-row">
                <div class="table-cell">
                    @family.Name
                </div>

                <div class="table-cell-clickable" @onclick="() => CreateNewFormModel( family )">
                    edit
                </div>

                <div class="table-cell-clickable" @onclick="async () => await DeleteFamilyAsync( family )">
                    remove
                </div>
            </div>
        }
    </div>

    <Pager Items="_families" @bind-PageNum="_pageNum" @key="@_pagerId"/>
```

```csharp
@code {
    private readonly Guid _pagerId = Guid.NewGuid();
    private readonly List<Family> _families = [];

    private int _pageNum;

```

[*return to readme*](../../README.md)
