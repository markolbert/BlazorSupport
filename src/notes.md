In the consuming app, make sure
builder.Services.AddCascadingAuthenticationState(); is registered in
Program.cs (or wrap the root layout in <CascadingAuthenticationState>),
otherwise AuthStateTask will be null and auth-restricted items will stay
hidden.

When opening a submenu with ArrowDown or ArrowRight, openAndFocusFirst
triggers a click() on the button so Blazor's Toggle() runs normally,
then polls with requestAnimationFrame (up to ~250ms) until the child ul
appears in the DOM over SignalR before moving focus to its first item.