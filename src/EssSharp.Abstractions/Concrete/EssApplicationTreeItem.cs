using System.Collections.Generic;

namespace EssSharp
{
    /// <summary>
    /// An application and the names of its cubes, as the tree view of the applications lists them.
    /// </summary>
    public class EssApplicationTreeItem
    {
        /// <summary />
        /// <param name="name">The name of the application.</param>
        /// <param name="cubes">The names of its cubes.</param>
        public EssApplicationTreeItem( string name, List<string> cubes = null )
        {
            Name  = name;
            Cubes = cubes ?? new List<string>();
        }

        /// <summary>
        /// The names of the cubes of the application.
        /// </summary>
        public List<string> Cubes { get; }

        /// <summary>
        /// The name of the application.
        /// </summary>
        public string Name { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssApplicationTreeItem)} {{ {nameof(Name)} = {Name}, {nameof(Cubes)} = {string.Join(", ", Cubes)} }}";
    }
}
