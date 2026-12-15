using System;
using System.Collections.Generic;
using System.Linq;

using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Conversions between the filter API models and EssSharp's types, and the checks of what is given to make or change a filter.
    /// </summary>
    internal static class FilterExtensions
    {
        /// <summary>
        /// Gives the body of a request that makes, changes or checks a filter: the name and the rows, which are checked first.
        /// </summary>
        /// <param name="name">The name of the filter.</param>
        /// <param name="rows">The rows of the filter.</param>
        /// <param name="what">What the filter is for, for the message of an exception that names the name.</param>
        /// <exception cref="ArgumentException">The name is blank, there are no rows, a row is null, its access is not one of <see cref="EssFilterAccess"/>,
        /// or its member specification is blank.</exception>
        /// <exception cref="ArgumentNullException">The rows are null.</exception>
        internal static FilterBean ToFilterBean( string name, IEnumerable<EssFilterRow> rows, string what )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to {what} a filter.", nameof(name));

            return new FilterBean(name: name, rows: rows.ToFilterRows());
        }

        /// <summary>
        /// Gives the rows of a request that makes, changes or checks a filter, which are checked first.
        /// </summary>
        /// <param name="rows">The rows of the filter.</param>
        /// <exception cref="ArgumentNullException">The rows are null.</exception>
        /// <exception cref="ArgumentException">There are no rows, a row is null, its access is not one of <see cref="EssFilterAccess"/>, or its member
        /// specification is blank.</exception>
        internal static List<FilterRow> ToFilterRows( this IEnumerable<EssFilterRow> rows )
        {
            if ( rows is null )
                throw new ArgumentNullException(nameof(rows), "Rows are required to make or change a filter.");

            var list = new List<FilterRow>();

            foreach ( var row in rows )
            {
                if ( row is null )
                    throw new ArgumentException("A row of a filter cannot be null.", nameof(rows));

                // The server takes an access it does not know for none, which would give the users no access to the members.
                if ( !Enum.IsDefined(typeof(EssFilterAccess), row.Access) )
                    throw new ArgumentException($@"The access {(int)row.Access} of the row for ""{row.MemberSpecification}"" is not one of {nameof(EssFilterAccess)}, which the server would take for None.", nameof(rows));

                // The server refuses a row without a member specification with the message that a filter exists, and leaves a filter that it made
                // to check the row behind.
                if ( string.IsNullOrWhiteSpace(row.MemberSpecification) )
                    throw new ArgumentException("A row of a filter needs a member specification. The server would leave a filter of its own making behind.", nameof(rows));

                list.Add(new FilterRow(access: row.Access.ToString(), mbrSpec: row.MemberSpecification));
            }

            if ( list.Count == 0 )
                throw new ArgumentException("At least one row is required to make or change a filter.", nameof(rows));

            return list;
        }

        /// <summary>
        /// Gives the row of a filter, as the server answers it.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <exception cref="Exception">The access is not the name of one of <see cref="EssFilterAccess"/>, whatever its case.</exception>
        internal static EssFilterRow ToEssSharp( this FilterRow row )
        {
            // Enum.TryParse takes more than a name: a number, a name with spaces around it, and a list of names, which it adds up, so that
            // "Read, Write" is MetaRead. The server answers only the names, so anything else is not an access it gave.
            var name = Enum.GetNames(typeof(EssFilterAccess)).FirstOrDefault(candidate => string.Equals(candidate, row.Access, StringComparison.OrdinalIgnoreCase));

            if ( name is null )
                throw new Exception($@"The server gave the access ""{row.Access}"" for ""{row.MbrSpec}"", which is not one of {string.Join(", ", Enum.GetNames(typeof(EssFilterAccess)))}.");

            return new EssFilterRow((EssFilterAccess)Enum.Parse(typeof(EssFilterAccess), name), row.MbrSpec);
        }
    }
}
