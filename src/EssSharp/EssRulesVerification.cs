using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;

using EssSharp.Api;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <summary>
    /// Reads what the server finds wrong with a rules file, which it answers as a bad request that lists the errors.
    /// </summary>
    internal static class EssRulesVerification
    {
        /// <summary>
        /// Returns the errors the server lists for the rules file that a request verifies, or an empty list when it finds none.
        /// </summary>
        /// <param name="request">The request that verifies the rules file.</param>
        internal static async Task<List<EssRuleError>> RunAsync( Func<Task> request )
        {
            try
            {
                await request().ConfigureAwait(false);

                return new List<EssRuleError>();
            }
            catch (WebException e) when (ReadErrors(e) is { } errors)
            {
                return errors;
            }
        }

        /// <summary>
        /// Returns the errors a refusal lists, or null when it lists none and so is a refusal of the request itself.
        /// </summary>
        /// <param name="exception">The refusal.</param>
        private static List<EssRuleError> ReadErrors( WebException exception )
        {
            if (exception.Response is not WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest, Content: { Length: > 0 } content })
                return null;

            try
            {
                if (JObject.Parse(content)[@"items"] is not JArray { Count: > 0 } items)
                    return null;

                return items.Select(item => item is JObject error
                    ? new EssRuleError((string)error[@"field"], (string)error[@"error"])
                    : new EssRuleError(null, item.ToString())).ToList();
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
