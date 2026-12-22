using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;
using EssSharp.Model;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <summary>
    /// What the members that call the AI endpoints share.
    /// </summary>
    /// <remarks>
    /// The server's OpenAPI document does not describe the bodies that the AI endpoints answer, so most of them are given to the
    /// caller as the server sent them, read from the text of the response.
    /// </remarks>
    internal static class EssAiRequests
    {
        /// <summary>
        /// Returns the exception to throw for an AI request that failed: a <see cref="NotSupportedException"/> when the endpoint is
        /// unavailable, which keeps what the server said, and otherwise an <see cref="Exception"/> with the given message.
        /// </summary>
        /// <param name="exception">The exception the request threw.</param>
        /// <param name="message">What could not be done.</param>
        /// <param name="feature">The name of what a server without the endpoint does not support.</param>
        internal static Exception Failure( Exception exception, string message, string feature = "AI" ) => IsUnsupported(exception)
            ? new NotSupportedException($"{feature} is not supported by this Essbase server. {exception.Message}".TrimEnd(), exception)
            : new Exception($"{message} {exception.Message}", exception);

        /// <summary>
        /// Returns the text of the response, or an empty string when it has none.
        /// </summary>
        /// <param name="response">The response.</param>
        internal static string ReadText( IApiResponse response ) => response?.RawContent ?? string.Empty;

        /// <summary>
        /// Returns the items of a response that is a JSON array: a string as it is, and anything else as its JSON text. A response
        /// that is empty, null or an empty object has none.
        /// </summary>
        /// <param name="response">The response.</param>
        /// <exception cref="InvalidOperationException">The response is something else.</exception>
        internal static List<string> ReadList( IApiResponse response )
        {
            var text  = ReadText(response);
            var items = new List<string>();

            if ( string.IsNullOrWhiteSpace(text) )
                return items;

            JToken token;

            try
            {
                // Dates are left as the server wrote them.
                using var reader = new JsonTextReader(new StringReader(text)) { DateParseHandling = DateParseHandling.None };
                token = JToken.ReadFrom(reader);
            }
            catch ( JsonReaderException e )
            {
                throw new InvalidOperationException($"Received an unrecognized response. {text}", e);
            }

            if ( token is JArray array )
            {
                foreach ( var item in array )
                    items.Add(item.Type is JTokenType.String ? item.Value<string>() : item.ToString(Formatting.None));
            }
            else if ( token.Type is not JTokenType.Null && token is not JObject { Count: 0 } )
            {
                throw new InvalidOperationException($"Received an unrecognized response. {text}");
            }

            return items;
        }

        /// <summary>
        /// Returns the time in a response that is a number of milliseconds since 1970, in UTC, or null when the number is negative,
        /// which the server answers when it has no time to give.
        /// </summary>
        /// <param name="response">The response.</param>
        /// <exception cref="InvalidOperationException">The response is not a number.</exception>
        internal static DateTime? ReadTime( IApiResponse response )
        {
            var text = ReadText(response);

            if ( !long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var milliseconds) )
                throw new InvalidOperationException($"Received an unrecognized response. {text}".TrimEnd());

            return milliseconds < 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime;
        }

        /// <summary>
        /// Reads the job that the server started from the response, and waits for it to finish.
        /// </summary>
        /// <param name="response">The response to the request that started the job.</param>
        /// <param name="server">The server that runs the job.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="InvalidOperationException">The response does not report a job.</exception>
        internal static Task<IEssJob> WaitForJobAsync( IApiResponse response, EssServer server, CancellationToken cancellationToken )
        {
            var text = ReadText(response);

            // The rest of the answer is not the record of the job, which the wait reads from the job itself.
            if ( ApiClient.ReadJobId(text) is not { } jobId )
                throw new InvalidOperationException($"The server did not report the job it started. {text}".TrimEnd());

            return EssJob.WaitForStartedJobAsync(new JobRecordBean { JobID = jobId }, server, cancellationToken);
        }

        /// <summary>
        /// Returns whether an AI request failed because the endpoint is unavailable.
        /// </summary>
        /// <param name="exception">The exception the request threw.</param>
        private static bool IsUnsupported( Exception exception )
        {
            while ( exception is not null )
            {
                if ( exception is ApiException { ErrorCode: 404 or 405 } )
                    return true;

                if ( exception is WebException
                     {
                         Response: WebExceptionRestResponse
                         {
                             StatusCode: HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed
                         }
                     } )
                    return true;

                exception = exception.InnerException;
            }

            return false;
        }
    }
}
