using System;
using System.Linq;

namespace EssSharp
{
    /// <summary>
    /// Extensions for the names a caller gives to rename an object, or to name a configuration.
    /// </summary>
    internal static class NameExtensions
    {
        /// <summary>
        /// The characters the server drops from both ends of such a name: the space, and every character before it.
        /// </summary>
        private static readonly char[] Dropped = Enumerable.Range(0, ' ' + 1).Select(character => (char) character).ToArray();

        /// <summary>
        /// Returns the given name of an object as the server will have it, so that the object can take the name the server gives it.
        /// </summary>
        /// <param name="name">The name the caller gave.</param>
        /// <param name="parameterName">The name of the parameter the caller gave it as.</param>
        /// <exception cref="ArgumentException">The name has nothing but whitespace and control characters.</exception>
        /// <remarks>
        /// The server drops the space, and every control character before it in the ASCII table, from both ends of a name, and answers
        /// success. An object that took the name as it was given would have a name the server does not have, and the server answers the
        /// name as it was given in some places, so the name is as the server will have it here. What the server refuses, it refuses: a
        /// control character inside a name, and a no-break space at the end of one, are the server's to refuse.
        /// </remarks>
        internal static string ToServerName( this string name, string parameterName )
        {
            name = name.Trim(Dropped);

            if ( name.Length == 0 )
                throw new ArgumentException("A name cannot be blank, or have nothing but control characters.", parameterName);

            return name;
        }
    }
}
