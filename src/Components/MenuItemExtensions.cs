using Microsoft.AspNetCore.Components;

namespace J4JSoftware.BlazorSupport;

public static class MenuItemExtensions
{
    extension( MenuItems menuItems )
    {
        public MenuItems AppendSeparator()
        {
            var toAdd = new MenuItem { IsSeparator = true };
            menuItems.Add( toAdd );

            return menuItems;
        }

        public MenuItems AppendMenuItem(
            string title,
            string? href = null,
            string? iconCssClass = null,
            bool isExpanded = false,
            bool reqAuth = false,
            bool hideAuth = false,
            string? roles = null,
            string? policy = null
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                Href = href,
                IconCssClass = iconCssClass,
                IsExpanded = isExpanded,
                RequiresAuthentication = reqAuth,
                HideWhenAuthenticated = hideAuth,
                Roles = roles,
                Policy = policy
            };

            menuItems.Add(toAdd);

            return menuItems;
        }

        public MenuItems AppendMenuItem(
            string title,
            RenderFragment customContent,
            string? iconCssClass = null,
            bool isExpanded = false,
            bool reqAuth = false,
            bool hideAuth = false,
            string? roles = null,
            string? policy = null
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                CustomContent = customContent,
                IconCssClass = iconCssClass,
                IsExpanded = isExpanded,
                RequiresAuthentication = reqAuth,
                HideWhenAuthenticated = hideAuth,
                Roles = roles,
                Policy = policy
            };

            menuItems.Add(toAdd);

            return menuItems;
        }

        public MenuItems CreateSubMenu(
            string title,
            string? iconCssClass = null,
            bool isExpanded = false,
            bool reqAuth = false,
            bool hideAuth = false,
            string? roles = null,
            string? policy = null
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                IconCssClass = iconCssClass,
                IsExpanded = isExpanded,
                RequiresAuthentication = reqAuth,
                HideWhenAuthenticated = hideAuth,
                Roles = roles,
                Policy = policy
            };

            menuItems.Add(toAdd);

            var childMenuItems = new MenuItems { Parent = menuItems };

            return childMenuItems;
        }

        public MenuItems ToRoot()
        {
            var curMenuItems = menuItems;

            while( curMenuItems.Parent != null )
            {
                curMenuItems = curMenuItems.Parent;
            }

            return curMenuItems;
        }
    }
}
