using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;

using EssSharp.Model;

using Microsoft.Extensions.Logging;
using RestSharp;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Offline tests for the masking of secrets in the bodies of logged requests and responses. They require no Essbase server
    /// or container.
    /// </summary>
    [Collection(nameof(LibraryCollection))]
    public class LogMaskingTests
    {
        private const string Secret = @"hunter2-\""quoted\""-secret";

        [Theory(DisplayName = "LogMaskingTests - LoggedBodies_DoNotCarryASecret")]
        [InlineData("password")]
        [InlineData("Password")]
        [InlineData("oldPassword")]
        [InlineData("newPassword")]
        [InlineData("restEncryPassword")]
        [InlineData("passphrase")]
        [InlineData("keyContents")]
        [InlineData("privateKey")]
        [InlineData("private_key")]
        [InlineData("token")]
        public void LoggedBodies_DoNotCarryASecret( string property )
        {
            var body = $@"{{""items"":[{{""{property}"":""{Secret}"",""name"":""retained""}}]}}";

            foreach ( var message in new[] { RequestMessage(body), ResponseMessage(body) } )
            {
                Assert.DoesNotContain("hunter2", message);
                Assert.DoesNotContain("quoted", message);
                Assert.Contains($@"""{property}"": ""********""", message);
                Assert.Contains(@"""name"": ""retained""", message);
            }
        }

        [Theory(DisplayName = "LogMaskingTests - LoggedBodies_ThatCannotBeRead_DoNotCarryASecret")]
        [InlineData(@"{""password"":""hunter2")]
        [InlineData(@"{""password"":""hunter2\")]
        [InlineData(@"{""password"" : ""hunter2"",")]
        [InlineData(@"Refused: ""password"":""hunter2""")]
        public void LoggedBodies_ThatCannotBeRead_DoNotCarryASecret( string body )
        {
            foreach ( var message in new[] { RequestMessage(body), ResponseMessage(body) } )
            {
                Assert.DoesNotContain("hunter2", message);
                Assert.Contains("********", message);
            }
        }

        [Fact(DisplayName = "LogMaskingTests - LoggedBodies_KeepWhatIsNoSecret")]
        public void LoggedBodies_KeepWhatIsNoSecret()
        {
            var body = @"{""resetPasswordSupported"":true,""password"":null,""tokens"":[""comma""],""tokensCombineOption"":""left"",""passwordPolicy"":""strict""}";

            foreach ( var message in new[] { RequestMessage(body), ResponseMessage(body) } )
            {
                Assert.DoesNotContain("********", message);
                Assert.Contains("comma", message);
                Assert.Contains("strict", message);
            }
        }

        [Fact(DisplayName = "LogMaskingTests - ARequestThatIsSent_IsLoggedWithoutTheSecretsOfItsModel")]
        public async Task ARequestThatIsSent_IsLoggedWithoutTheSecretsOfItsModel()
        {
            using var stub = new LoopbackEssbaseStub() { ResponseProvider = _ => (HttpStatusCode.OK, @"{""token"":""hunter2-token""}") };

            var logger = new CapturingLogger();
            var server = new EssServer(stub.BasePath, "admin", "password") { Logger = logger };

            await server.CreateUserAsync(new EssUserCreationOptions("somebody", "hunter2-password", EssServerRole.User), TestContext.Current.CancellationToken);

            // The server is sent the password, and only the log goes without it.
            Assert.Contains(stub.Requests, request => request.Contains("hunter2-password"));
            Assert.Contains(logger.Messages, message => message.Contains(@"""password"": ""********"""));
            Assert.DoesNotContain(logger.Messages, message => message.Contains("hunter2"));
        }

        /// <summary />
        private static object Format( string method, params object[] arguments ) => typeof(EssServer).Assembly
            .GetType("EssSharp.Extensions")
            .GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Single(candidate => candidate.Name == method)
            .Invoke(null, arguments);

        /// <summary />
        private static string RequestMessage( string body )
        {
            var request = new RestRequest("resource", Method.Post);
            request.AddStringBody(body, ContentType.Json);

            return (string)Format("GetFormattedRequestMessage", request, new EssSharp.Client.Configuration { BasePath = "https://example.test/api/" });
        }

        /// <summary />
        private static string ResponseMessage( string body ) => (string)Format("GetFormattedResponseMessage", new RestResponse(new RestRequest("resource"))
        {
            ResponseUri = new Uri("https://example.test/api/resource"),
            StatusCode  = HttpStatusCode.OK,
            ContentType = "application/json",
            Content     = body
        });

        /// <summary />
        private sealed class CapturingLogger : ILogger
        {
            public List<string> Messages { get; } = new List<string>();

            public IDisposable BeginScope<TState>( TState state ) => null;

            public bool IsEnabled( LogLevel logLevel ) => true;

            public void Log<TState>( LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter )
            {
                lock ( Messages )
                    Messages.Add(formatter(state, exception));
            }
        }
    }
}
