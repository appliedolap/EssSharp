using System;
using System.Linq;
using System.Net;

using Newtonsoft.Json.Linq;
using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// A loopback stub that answers the server-wide settings of a server, with made-up values.
    /// </summary>
    internal static class ServerSettingsStub
    {
        internal const string CentralizedUrls = @"{""mode"":""non_epm"",""items"":[{""name"":""Other"",""value"":""http://other.example.test:9000/essbase/agent""}]}";
        internal const string Cubes           = @"{""Sample"":""Basic|Interntl"",""Demo"":""Basic"",""Empty"":""""}";
        internal const string Cluster         = @"{""name"":""Readers"",""desc"":""Two copies"",""items"":[{""machineName"":"""",""appName"":""Sample"",""dbName"":""Basic"",""state"":1,""agentUrl"":""http://a.example.test/essbase/agent""},{""machineName"":""machine-b"",""appName"":""Sample"",""dbName"":""Basic"",""state"":2,""agentUrl"":""""}]}";
        internal const string Clusters        = @"{""items"":[" + Cluster + "]}";
        internal const string EmailLinks      = @"{""links"":[{""rel"":""smtp"",""href"":""http://essbase.example.test/essbase/rest/v1/email/smtp""},{""rel"":""imap"",""href"":""http://essbase.example.test/essbase/rest/v1/email/imap""}]}";
        internal const string EmailServer     = @"{""host"":""mail.example.test"",""port"":587,""user"":""essbase@example.test"",""password"":""made-up-password"",""folder"":""Inbox"",""messageAction"":""Keep"",""messageLocation"":""Archive""}";
        internal const string FileScanner     = @"{""enabled"":true,""host"":""av.example.test"",""port"":1344}";
        internal const string CloudStorage    = @"{""userId"":""user-1"",""fingerprint"":""aa:bb"",""tenantId"":""tenant-1"",""region"":""region-1"",""keyContents"":""made-up-key"",""bucketName"":""bucket-1"",""namespace"":""namespace-1"",""passphrase"":""made-up-passphrase""}";
        internal const string Analyzer        = @"{""maxFileCount"":112,""interval"":15,""enabled"":true}";
        internal const string Files           = @"{""items"":[{""name"":""EssbaseHpa_Data.csv"",""lastmodifiedMillis"":1797952413176,""size"":2963236},{""name"":""EssbaseHpa_2_Data.csv"",""lastmodifiedMillis"":1797619705359,""size"":10485386}],""totalResults"":2,""count"":2}";
        internal const string SettingsLinks   = @"{""links"":[{""rel"":""resources"",""href"":""http://essbase.example.test/essbase/rest/v1/settings/resources"",""method"":""GET""},{""rel"":""maintenance"",""href"":""http://essbase.example.test/essbase/rest/v1/settings/maintenance"",""method"":""GET""}]}";
        internal const string Maintenance     = @"{""disk"":{""available"":744367,""limit"":100,""id"":""DISK""},""ram"":{""available"":7256,""limit"":0,""id"":""RAM""}}";
        internal const string LogSettings     = @"{""items"":[{""handlerName"":""serverhandler"",""logType"":""SIZEBASED"",""maxLogSize"":""10"",""maxAllLogSize"":""500""},{""handlerName"":""jagent-handler-text"",""logType"":""SIZEBASED"",""maxLogSize"":""10"",""maxAllLogSize"":""500""}]}";
        internal const string Property        = @"{""name"":""olap.server.netRetryCount"",""value"":""2950""}";
        internal const string Properties      = @"{""items"":[" + Property + @",{""name"":""olap.server.netSocketTimeOut"",""value"":""200""}]}";

        /// <summary>
        /// Starts a stub that answers every read of the server-wide settings, and every change with an empty object. A test that gives a
        /// <paramref name="script"/> answers the requests it wants to itself, and returns null for the others.
        /// </summary>
        internal static LoopbackEssbaseStub Start( Func<string, string, (HttpStatusCode, string)?> script = null ) => new LoopbackEssbaseStub()
        {
            ResponseProvider = requestLine =>
            {
                var parts  = requestLine.Split(' ');
                var method = parts[0];
                var path   = parts[1].Substring("/essbase/rest/v1".Length);

                return script?.Invoke(method, path) ?? (HttpStatusCode.OK, Answer(method, path));
            }
        };

        /// <summary>
        /// The server of a stub. Its credentials are made up, as the stub checks none.
        /// </summary>
        internal static EssServer Server( LoopbackEssbaseStub stub ) => new EssServer(stub.BasePath, "admin", "password");

        /// <summary>
        /// Asserts the method, path and query of a request.
        /// </summary>
        internal static void AssertRequest( string expected, string request ) => Assert.StartsWith($"{expected.Split(' ')[0]} /essbase/rest/v1{expected.Split(' ')[1]} HTTP", request);

        /// <summary>
        /// Asserts the JSON of the body of a request.
        /// </summary>
        internal static void AssertBody( string expected, string request )
        {
            var body = request.Substring(request.IndexOf("\r\n\r\n", StringComparison.Ordinal) + 4);

            Assert.True(JToken.DeepEquals(JToken.Parse(expected), JToken.Parse(body)), $"Expected {expected} but sent {body}");
        }

        /// <summary>
        /// The last request a stub received.
        /// </summary>
        internal static string Last( LoopbackEssbaseStub stub ) => stub.Requests.Last();

        private static string Answer( string method, string path ) => (method, path) switch
        {
            ("GET",  "/centralizedurl")                              => CentralizedUrls,
            ("GET",  "/centralizedurl?filter=none")                  => CentralizedUrls,
            ("GET",  "/rocluster/Other/appcubelist")                 => Cubes,
            ("GET",  "/rocluster")                                   => Clusters,
            ("GET",  "/rocluster/findByName?clusterName=Readers")    => Cluster,
            ("POST", "/rocluster/changestatus")                      => Cluster,
            ("GET",  "/email")                                       => EmailLinks,
            ("GET",  "/email/smtp")                                  => EmailServer,
            ("GET",  "/email/imap")                                  => EmailServer,
            ("GET",  "/filescanner")                                 => FileScanner,
            ("GET",  "/cloudstorage/config")                         => CloudStorage,
            ("GET",  "/performance/settings")                        => Analyzer,
            ("GET",  "/performance/files")                           => Files,
            ("GET",  "/performance/files/EssbaseHpa_Data.csv")       => "a,b\r\n1,2\r\n",
            ("GET",  "/performance/files/actions/download")          => "PK-zip",
            ("GET",  "/settings")                                    => SettingsLinks,
            ("GET",  "/settings/maintenance")                        => Maintenance,
            ("GET",  "/settings/odlLogSettings")                     => LogSettings,
            ("GET",  "/properties")                                  => Properties,
            ("GET",  "/properties/olap.server.netRetryCount")        => Property,
            _                                                        => "{}"
        };
    }
}
