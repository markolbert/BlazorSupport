# J4JNavMenu CSS

`J4JNavMenu` depends on certain CSS styles:

```css
/* Top-level horizontal dropdown opens directly below the button */
.dropdown > .dropdown-menu {
    position: absolute;
    top: 100%;
    left: 0;
    z-index: 1030;
    margin-top: 0.125rem;
}

.dropdown-divider {
    border-top: 1px solid oklch(from var(--brand-primary) 0.95 calc(c * 0.2) h / 0.25);
    margin: 0.35rem 0;
}

/* Nested horizontal submenus (level 2+) fly out to the right */
.dropdown-submenu > .dropdown-menu {
    position: absolute;
    top: 0;
    left: 100%;
    z-index: 1040;
    margin-top: -0.25rem;
}

/* Ensure top-level links and dropdown trigger buttons share readable light text on --app-nav-bg */
.nav-link,
::deep a.nav-link {
    color: oklch(from var(--brand-primary) 0.98 calc(c * 0.05) h);
    display: flex;
    align-items: center;
    gap: 0.5rem;
    white-space: nowrap;
}

/* Style dropdown menus to match the old NavMenuTop.razor.css OKLCH surface */
.dropdown-menu {
    min-width: 220px;
    width: max-content;
    background-color: oklch(from var(--brand-primary) calc(l - 0.30) calc(c * 0.85) calc(h + 15));
    border: 1px solid oklch(from var(--brand-primary) 0.95 calc(c * 0.2) h / 0.22);
    border-radius: 0.375rem;
    box-shadow: 0 0.5rem 1rem oklch(from var(--brand-primary) 0.12 calc(c * 0.5) h / 0.45);
    padding: 0.4rem;
}

::deep .dropdown-menu form > button.nav-link {
    width: 100%;
    padding: var(--bs-dropdown-item-padding-y, 0.25rem) var(--bs-dropdown-item-padding-x, 1rem);
    gap: 0.5rem;
    border-radius: 0.25rem;
}

::deep .dropdown-menu span.bi {
    padding: 0;
    margin-right: 0;
    width: 1rem;
    height: 1rem;
    background-size: contain;
    background-position: center;
    background-repeat: no-repeat;
    flex-shrink: 0;
}

.dropdown-item,
::deep a.dropdown-item,
::deep button.dropdown-item {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    white-space: nowrap;
    color: oklch(from var(--brand-primary) 0.96 calc(c * 0.05) h);
    border-radius: 0.25rem;
}

.dropdown-item:hover,
.dropdown-item:focus,
::deep a.dropdown-item:hover,
::deep a.dropdown-item:focus,
::deep button.dropdown-item:hover,
::deep button.dropdown-item:focus {
    color: #fff;
    background-color: oklch(from var(--brand-primary) 0.95 calc(c * 0.2) h / 0.15);
}

.dropdown-item > svg,
.dropdown-item > span.bi,
::deep .dropdown-item > svg,
::deep .dropdown-item > span.bi {
    flex-shrink: 0;
}

/* Let Bootstrap's nav-pills / dropdown active colors apply to Blazor's <NavLink> */
::deep a.nav-link.active {
    color: var(--bs-nav-pills-link-active-color, #fff);
    background-color: var(--bs-nav-pills-link-active-bg, var(--bs-primary));
}

::deep a.dropdown-item.active {
    color: var(--bs-dropdown-link-active-color, #fff);
    background-color: var(--bs-dropdown-link-active-bg, var(--bs-primary));
}

/* Smooth chevron indicator for vertical accordion buttons */
.nav-link:not(.dropdown-toggle)::after {
    display: none;
}

.nav-pills button.nav-link::after {
    content: "";
    display: inline-block;
    width: 0.45rem;
    height: 0.45rem;
    margin-left: auto;
    border-right: 2px solid currentColor;
    border-bottom: 2px solid currentColor;
    transform: rotate(-45deg);
    transition: transform 0.15s ease-in-out;
}

.nav-pills button.nav-link.show::after {
    transform: rotate(45deg);
}

/* Subtle highlight for parent buttons containing the active route */
.nav-link.active-parent {
    color: var(--bs-primary);
    font-weight: 600;
}

.dropdown-item.active-parent {
    color: var(--bs-primary);
    font-weight: 600;
    background-color: var(--bs-tertiary-bg);
}
```

[*return to J4JNavMenu*](menu.md)