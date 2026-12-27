using Microsoft.AspNetCore.Components;

namespace J4JSoftware.BlazorSupport;

public static class MenuItemExtensions
{
    extension( MenuBuilder builder )
    {
        public MenuBuilder AuthenticatedUserRequired()
        {
            builder.RequiresAuthorization = true;
            return builder;
        }

        public MenuBuilder AuthenticatedUserNotRequired()
        {
            builder.RequiresAuthorization = false;
            return builder;
        }

        public MenuBuilder HideFromAuthenticatedUsers()
        {
            builder.HideWhenAuthenticated = true;
            return builder;
        }

        public MenuBuilder VisibleToAuthenticatedUsers()
        {
            builder.HideWhenAuthenticated = false;
            return builder;
        }

        public MenuBuilder RequireRoles( string roles )
        {
            builder.Roles = roles;
            return builder;
        }

        public MenuBuilder ClearRoles()
        {
            builder.Roles = null;
            return builder;
        }

        public MenuBuilder RequirePolicies(string policies)
        {
            builder.Policies = policies;
            return builder;
        }

        public MenuBuilder ClearPolicies()
        {
            builder.Policies = null;
            return builder;
        }

        public MenuBuilder AppendSeparator()
        {
            var toAdd = new MenuItem { IsSeparator = true };
            builder.AddItem( toAdd );

            return builder;
        }

        public MenuBuilder AppendMenuItem(
            string title,
            string? href = null,
            string? iconCssClass = null,
            bool isExpanded = false
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                Href = href,
                IconCssClass = iconCssClass,
                IsExpanded = isExpanded
            };

            builder.AddItem(toAdd);

            return builder;
        }

        public MenuBuilder AppendMenuItem(
            string title,
            RenderFragment customContent,
            string? iconCssClass = null,
            bool isExpanded = false
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                CustomContent = customContent,
                IconCssClass = iconCssClass,
                IsExpanded = isExpanded
            };

            builder.AddItem(toAdd);

            return builder;
        }

        public MenuBuilder StartSubMenu(
            string title,
            string? iconCssClass = null,
            bool isExpanded = false
        )
        {
            var toAdd = new MenuItem
            {
                Title = title,
                IconCssClass = iconCssClass
            };

            builder.StartSubMenu(toAdd);

            return builder;
        }

        public MenuBuilder EndSubMenu()
        {
            builder.EndSubMenu();
            return builder;
        }
    }
}
