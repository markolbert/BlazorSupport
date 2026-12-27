# J4JNavMenu Component

`J4JNavMenu.razor` defines a *Razor component* which displays a
navigation menu on the left, right or top edges of a container
(usually a page).

It's called `J4JNavMenu` to avoid name collisions.

`J4JNavMenu` depends on certain css classes being defined. See
[nav menu css](navmenu-css.md) for details.

## Features

- supports nested submenus to an arbitrary depth (in practice
essentially limited to two or three levels)
- allows menu to be placed on the left, right or top side of
a containing element (usually a page)
- has a fluent builder for configuring instances
- supports including an icon class to display embedded icons
- allows items and collections of items to be:
  - hidden from anonymous users
  - only be visible to anonymous users
  - only be visible to users in defined roles
  - only be visible to users meeting defined policies
- supports defining horizontal line separators

## How It Works

The pager component uses the Blazor `Parameter` system to communicate
with whatever page (the *host page*) it is embedded in.

### Property Parameters

There are two property parameters:

| Property Parameter  | Type | Description |
| ------------------- | ---- | ----------- |
| Items | List&lt;MenuItem&gt; | a list of [MenuItems](menu-item.md) to display. Entries are defined sequentially, but the easiest configuration method is to use [MenuBuilder and its extensions](menu-builder.md)|
| Position | [MenuPosition](menu-position.md) | the location of the menu within its container |

