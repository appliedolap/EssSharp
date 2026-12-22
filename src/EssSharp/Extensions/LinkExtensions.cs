using System;
using System.Collections.Generic;
using System.Linq;

using EssSharp.Model;

using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <summary />
    internal static class LinkExtensions
    {
        /// <summary>
        /// Returns the links that the given API models give.
        /// </summary>
        /// <param name="links">The API models, of which there may be none.</param>
        internal static List<EssLink> ToEssSharpLinks( this IEnumerable<Link> links ) =>
            links?.Where(link => link is not null).Select(link => new EssLink(link.Rel, link.Href, link.Method, link.Type)).ToList() ?? new List<EssLink>();

        /// <summary>
        /// Returns the links of an answer that the server gives in no one form: an array of links, an object with a "links" array,
        /// a single link, or an empty object, which has none.
        /// </summary>
        /// <param name="content">The deserialized answer.</param>
        /// <exception cref="Exception">The answer is none of these.</exception>
        internal static List<EssLink> ReadLinks( object content ) => content switch
        {
            JArray array                                            => array.ToObject<List<Link>>().ToEssSharpLinks(),
            JObject container when container["links"] is JArray list => list.ToObject<List<Link>>().ToEssSharpLinks(),
            JObject link when link["href"] is not null              => new[] { link.ToObject<Link>() }.ToEssSharpLinks(),
            JObject empty when !empty.HasValues                     => new List<EssLink>(),
            _                                                       => throw new Exception("Received an empty or invalid response.")
        };
    }
}
