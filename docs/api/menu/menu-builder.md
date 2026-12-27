|# MenuBuilder|

A class used to define a menu by generating the approprirate [MenuItem](menu-item.md)
entries.

## Usage

Create an instance and call the appropriate extension methods on it.
When you've completed your menu definition, call the `Build()` method
and assign it's return value to the `Items` property of your `J4JNavMenu`
instance.

## Extension Methods

### Sticky Binary Configuration Values

The following extension methods set values that persist until their
complement method is called.

|Method|Complement Method|
|------|-----------------|
|AuthenticatedUserRequired|AuthenticatedUserNotRequired|
|AuthenticatedUserNotRequired|AuthenticatedUserRequired|
|HideFromAuthenticatedUsers|VisibleToAuthenticatedUsers|
|VisibleToAuthenticatedUsers|HideFromAuthenticatedUsers|

### Sticky Multi-value Configuration Values

The following extension methods set values that persist until either
the setting method is called with new values or the clearing method
is called to delete all currently-defined values.

|Setting Method|Arguments|Notes|Clearing Method|
|--------------|---------|-----|---------------|
|RequireRoles|comma-separated list of roles|user must meet at least one of the roles|ClearRoles|
|RequirePolicies|comma-separated list of policies|user must meet at least one of the policies|ClearPolicies|

### Menu Definition Extension Methods

The following methods append specific types of [menu items](menu-item.md)
to the collection of items maintained by the builder.

|Method|Argument|Type|Notes|
|------|--------|----|-----|
|AppendSeparator|*none*||adds a horizontal separator line|
|AppendMenuItem|title|string|the item's text|
||href|string|the item's hyperlink target|
||iconCssClass|string?|an optional icon-defining CSS class appended to *title*|
|AppendMenuItem|title|string|the item's text|
||customContent|RenderFragment|the item's custom Razor content|
||iconCssClass|string?|an optional icon-defining CSS class appended to *title*|
|StartSubMenu|title|string|the item's text<br/>changes build context to a new [menu item](menu-item.md) collection|
||iconCssClass|string?|an optional icon-defining CSS class appended to *title*|
||isExpanded|bool|flag indicating if the item should be initially displayed open (default: false)|
|EndSubMenu|*none*||closes the submenu<br/>ascends to the previous menu level|

### Build Method

Build() locks the menu configuration (i.e., you can't modify the menu structure
after calling Build) and returns a `List<MenuItem>` collection properly
sequenced and ready to be assigned to the `J4JNavMenu.Items` property.

## Example

```html
@using J4JSoftware.BlazorSupport.Components

<J4JNavMenu Items="_menuItems!" Position="MenuPosition" />
```

```csharp
[CascadingParameter]
private Task<AuthenticationState> AuthenticationStateTask { get; set; } = null!;

[ Parameter ]
public MenuPosition MenuPosition { get; set; } = MenuPosition.Left;

private List<MenuItem>? _menuItems;

protected override async Task OnInitializedAsync()
{
    var authState = await AuthenticationStateTask;
    var user = authState.User;

    var externallyAuthenticated = false;

    if( user.Identity?.IsAuthenticated == true )
    {
        var provider = user.FindFirst( ClaimTypes.AuthenticationMethod )?.Value;
        externallyAuthenticated = !string.IsNullOrEmpty( provider );
    }

        menuBuilder = menuBuilder
                     .AppendMenuItem( "Home", href: "/" )
                     .AuthenticatedUserRequired()
                     .AppendMenuItem( "Counter", href: "/counter" )
                     
                     .StartSubMenu( "Account" )
                     .StartSubMenu( "Profile" )
                     .AppendMenuItem( "Change Email", href: "/account/manage/email" );

        if( !externallyAuthenticated )
            menuBuilder = menuBuilder
               .AppendMenuItem( "Change Password", href: "/account/manage/ChangePassword" );

        menuBuilder = menuBuilder
                     .AppendMenuItem( "Two-factor Authentication",
                                      href: "/account/manage/TwoFactorAuthentication" )
                     .AppendMenuItem( "Passkeys", href: "/account/manage/passkeys" )
                     .AppendMenuItem( "Personal data", href: "/account/manage/PersonalData" )
                     .EndSubMenu()
                     .AppendMenuItem( "Passkeys", href: "/account/manage/passkeys" )
                     .AppendMenuItem( "Authenticator App",
                                      href: "/account/manage/TwoFactorAuthentication" )
                     .EndSubMenu()

                     .AuthenticatedUserNotRequired()
                     .HideFromAuthenticatedUsers()
                     
                     .StartSubMenu( "Login" )
                     .AppendMenuItem( "By Email",
                                      href: "/account/login",
                                      iconCssClass: "bi bi-envelope-nav-menu" )
                     .AppendMenuItem( "Via Google",
                                      customContent: builder =>
                                      {
                                          builder.OpenComponent<SignInViaGoogle>( 0 );
                                          builder.AddAttribute( 1,
                                                                nameof( SignInViaGoogle.ReturnUrl ),
                                                                SafeReturnUrl );
                                          builder.CloseComponent();
                                      } )
                     .AppendMenuItem( "Via Passkey",
                                      builder =>
                                      {
                                          builder.OpenComponent<SignInViaPasskey>( 0 );
                                          builder.AddAttribute( 1,
                                                                nameof( SignInViaPasskey.ReturnUrl ),
                                                                SafeReturnUrl );
                                          builder.CloseComponent();
                                      } )
                     .AppendSeparator()
                     .AppendMenuItem( "Register via Email",
                                      href: "/account/register",
                                      iconCssClass: "bi bi-envelope-nav-menu" )
                     .AppendMenuItem( "Register via Google",
                                      customContent: builder =>
                                      {
                                          builder.OpenComponent<RegisterViaGoogle>( 0 );
                                          builder.AddAttribute( 1,
                                                                nameof( RegisterViaGoogle.ReturnUrl ),
                                                                SafeReturnUrl );
                                          builder.CloseComponent();
                                      },
                                      iconCssClass: "bi bi-envelope-nav-menu" )
                     .EndSubMenu()
                     
                     .VisibleToAuthenticatedUsers()
                     .AuthenticatedUserRequired()
                     .AppendMenuItem( "Logout",
                                      builder =>
                                      {
                                          builder.OpenComponent<LogoutMenuItem>( 0 );
                                          builder.CloseComponent();
                                      } );

        _menuItems = menuBuilder.Build();
}
```

[*return to J4JNavMenu*](menu.md)