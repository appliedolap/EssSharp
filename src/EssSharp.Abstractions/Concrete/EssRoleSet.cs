using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// The roles that the server has of one type.
    /// </summary>
    public class EssRoleSet
    {
        /// <summary />
        /// <param name="type">What the roles are given for.</param>
        /// <param name="roles">The names of the roles.</param>
        /// <param name="defaultRole">The role that is given when none is named, if the type has one.</param>
        public EssRoleSet( EssRoleType type, List<string> roles, string defaultRole = null )
        {
            Type        = type;
            Roles       = roles ?? new List<string>();
            DefaultRole = defaultRole;
        }

        /// <summary>
        /// What the roles are given for.
        /// </summary>
        public EssRoleType Type { get; }

        /// <summary>
        /// The names of the roles, as the server shows them.
        /// </summary>
        public List<string> Roles { get; }

        /// <summary>
        /// The role that is given when none is named, or null if the type has no such role.
        /// </summary>
        public string DefaultRole { get; }
    }
}
