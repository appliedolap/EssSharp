using System;
using System.Collections.Generic;

using EssSharp.Model;

namespace EssSharp.Api
{
    /// <summary />
    public partial class ApplicationConfigurationApi
    {
        /// <summary>
        /// Edit the application's configurations, which already exist, in one request. The generated method describes the answer as an
        /// <see cref="ApplicationConfigList"/>, which the server does not send: it answers with a JSON array of the configurations it edited.
        /// </summary>
        /// <exception cref="EssSharp.Client.ApiException">Thrown when fails to make API call</exception>
        /// <param name="applicationName">Application name.</param>
        /// <param name="body">The configurations to edit, each with its key and its new value.</param>
        /// <param name="operationIndex">Index associated with the operation.</param>
        /// <param name="cancellationToken">Cancellation Token to cancel the request.</param>
        /// <returns>Task of the configurations the server edited</returns>
        public async System.Threading.Tasks.Task<List<ApplicationConfigEntry>> ApplicationConfigurationSetConfigurationsListAsync( string applicationName, List<ApplicationConfigEntry> body, int operationIndex = 0, System.Threading.CancellationToken cancellationToken = default )
        {
            if (applicationName == null)
                throw new EssSharp.Client.ApiException(400, "Missing required parameter 'applicationName' when calling ApplicationConfigurationApi->ApplicationConfigurationSetConfigurations");

            if (body == null)
                throw new EssSharp.Client.ApiException(400, "Missing required parameter 'body' when calling ApplicationConfigurationApi->ApplicationConfigurationSetConfigurations");

            EssSharp.Client.RequestOptions localVarRequestOptions = new EssSharp.Client.RequestOptions();

            localVarRequestOptions.HeaderParameters.Add("Content-Type", "application/json");
            localVarRequestOptions.HeaderParameters.Add("Accept", "application/json");

            localVarRequestOptions.PathParameters.Add("applicationName", EssSharp.Client.ClientUtils.ParameterToString(applicationName)); // path parameter
            localVarRequestOptions.Data = body;

            localVarRequestOptions.Operation = "ApplicationConfigurationApi.ApplicationConfigurationSetConfigurations";
            localVarRequestOptions.OperationIndex = operationIndex;

            // authentication (OAuth2) required
            // oauth required
            if (!localVarRequestOptions.HeaderParameters.ContainsKey("Authorization"))
            {
                if (!string.IsNullOrEmpty(this.Configuration.AccessToken))
                {
                    localVarRequestOptions.HeaderParameters.Add("Authorization", "Bearer " + this.Configuration.AccessToken);
                }
                else if (!string.IsNullOrEmpty(this.Configuration.OAuthTokenUrl) &&
                          !string.IsNullOrEmpty(this.Configuration.OAuthClientId) &&
                          !string.IsNullOrEmpty(this.Configuration.OAuthClientSecret) &&
                          this.Configuration.OAuthFlow != null)
                {
                    localVarRequestOptions.OAuth = true;
                }
            }
            // authentication (basicAuth) required
            // http basic authentication required
            if (!string.IsNullOrEmpty(this.Configuration.Username) || !string.IsNullOrEmpty(this.Configuration.Password) && !localVarRequestOptions.HeaderParameters.ContainsKey("Authorization"))
            {
                localVarRequestOptions.HeaderParameters.Add("Authorization", "Basic " + EssSharp.Client.ClientUtils.Base64Encode(this.Configuration.Username + ":" + this.Configuration.Password));
            }

            // make the HTTP request. The answer is read as JSON of any shape, because the server answers a refusal with an object, which cannot
            // be read as the list of a success, and a failure to read it would hide the server's message.
            var localVarResponse = await this.AsynchronousClient.PutAsync<Newtonsoft.Json.Linq.JToken>("/applications/{applicationName}/configurations", localVarRequestOptions, this.Configuration, cancellationToken).ConfigureAwait(false);

            if (this.ExceptionFactory != null)
            {
                Exception _exception = this.ExceptionFactory("ApplicationConfigurationSetConfigurations", localVarResponse);
                if (_exception != null)
                {
                    throw _exception;
                }
            }

            return localVarResponse.Data?.ToObject<List<ApplicationConfigEntry>>();
        }
    }
}
