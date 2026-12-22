using System.IO;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Client;

namespace EssSharp.Api
{
    public partial class ApplicationRoleProvisioningApi
    {
        /// <summary>
        /// Asynchronously imports the roles of users and groups in an application from a CSV.
        /// </summary>
        /// <remarks>The generated import sends no body, so it cannot send the file.</remarks>
        /// <param name="applicationName">The name of the application.</param>
        /// <param name="file">The CSV.</param>
        /// <param name="operationIndex">Index associated with the operation.</param>
        /// <param name="cancellationToken" />
        public Task<ApiResponse<byte[]>> ApplicationRoleProvisioningImportProvisionFileWithHttpInfoAsync( string applicationName, Stream file, int operationIndex = 0, CancellationToken cancellationToken = default ) =>
            UserGroupFileRequests.PostAsync(AsynchronousClient, Configuration, ExceptionFactory, "/applications/{applicationName}/permissions", "ApplicationRoleProvisioningApi.ApplicationRoleProvisioningImportProvision",
                file, operationIndex, cancellationToken, ("applicationName", applicationName));
    }
}
