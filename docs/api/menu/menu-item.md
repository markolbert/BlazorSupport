# MenuItem

A class defining a `J4JNavMenu` entry. Not publicly creatable.

You create instances via the [menu builder](menu-builder.md).

|Property|Type|Notes|
|--------|----|-----|
|Title|`string`|the menu item's text|
|IconCssClass|`string?`|optional CSS class name defining an icon to be inserted after Title|
|RequiresAuthentication|`bool`|only display the item if the user is authenticated|
|HideWhenAuthenticated|`bool`|do not display the item if the user is authenticated|
|Roles|`string?`|only display the item if the user is in one of the defined roles (comma separated; optional)|
|Policies|`string?`|only display the item if the user fits one of the defined policies (comma separated; optional)|
|IsExpanded|`bool`|flag indicating whether the item is expanded|
|IsSeparator|`bool`|flag indicating the item is a separator (all other properties ignored)|
|HRef|`string?`|hyperlink to follow if item is clicked|
|CustomContent|`RenderFragment?`|allows incorporation of custom content in lieu of following a hyperlink|
|Children|`List`&lt;`MenuItem`&gt;|the items making up a submenu|
|HasChildren|bool|flag indicating whether or not submenu items are defined|

[*return to J4JNavMenu*](menu.md)
