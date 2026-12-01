using System;
using System.Linq;

namespace EssSharp
{
    /// <summary>
    /// Extensions for the names a caller gives to rename an object.
    /// </summary>
    internal static class NameExtensions
    {
        /// <summary>
        /// Returns the given new name of an object as the server will have it, so that the object can take the name the server gives it.
        /// </summary>
        /// <param name="name">The name the caller gave.</param>
        /// <param name="parameterName">The name of the parameter the caller gave it as.</param>
        /// <exception cref="ArgumentException">The name has a control character.</exception>
        /// <remarks>
        /// The server drops the space, tab and line break characters around a name, and it dropped a control character at the end of one,
        /// answering success each time. An object that took the name as it was given would have a name the server does not have. So the
        /// characters the server drops from around the name are dropped here, and a name with a control character is refused. The server
        /// alone decides what else is not a name, such as the other kinds of whitespace, which it refuses.
        /// </remarks>
        internal static string ToServerName( this string name, string parameterName )
        {
            name = name.Trim(' ', '\t', '\r', '\n');

            if ( name.Any(char.IsControl) )
                throw new ArgumentException("A name cannot contain a control character.", parameterName);

            return name;
        }
    }
}
