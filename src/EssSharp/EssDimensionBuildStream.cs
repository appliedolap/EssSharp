using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <inheritdoc cref="IEssDimensionBuildStream" />
    public class EssDimensionBuildStream : EssStream, IEssDimensionBuildStream
    {
        #region Constructors

        /// <summary />
        internal EssDimensionBuildStream( string streamId, EssStreamSession session, EssCube cube ) : base(streamId, session, cube)
        {
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override EssType Type => EssType.DimensionBuildStream;

        #endregion

        #region IEssDimensionBuildStream Members

        /// <inheritdoc />
        public string RuleFileName { get; private set; }

        /// <inheritdoc />
        public void StartRuleBuild( string ruleFileName ) => StartRuleBuildAsync(ruleFileName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task StartRuleBuildAsync( string ruleFileName, CancellationToken cancellationToken = default )
        {
            if (string.IsNullOrWhiteSpace(ruleFileName))
                throw new ArgumentException($@"A rules file name is required to build a dimension.", nameof(ruleFileName));

            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                var refused = false;
                var started = false;

                try
                {
                    await Session.RequestAsync<StreamingDimensionBuildApi, StreamProcessStartResponse>(api => api.DimensionBuildStartDimBuildAsync(ApplicationName, Cube.Name, StreamId, ruleFileName, cancellationToken: cancellationToken)).ConfigureAwait(false);

                    started = true;
                    RuleFileName = ruleFileName;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    refused = IsRefusal(e);

                    throw new Exception($@"Unable to start a build with the rules file ""{ruleFileName}"" in the dimension build stream ""{StreamId}"" of the cube ""{Cube.Name}"". {e.Message}", e);
                }
                finally
                {
                    // When the server did not answer, it may be building, and the build can only be ended by name.
                    if (!started && !refused)
                        RuleFileName ??= ruleFileName;
                }
            }
        }

        /// <inheritdoc />
        public string EndRuleBuild() => EndRuleBuildAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<string> EndRuleBuildAsync( CancellationToken cancellationToken = default )
        {
            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                if (RuleFileName is not { } ruleFileName)
                    throw new InvalidOperationException($@"The dimension build stream ""{StreamId}"" is not building with a rules file.");

                try
                {
                    var response = await Session.RequestAsync<StreamingDimensionBuildApi, StreamProcessEndResponse>(api => api.DimensionBuildEndDimBuildAsync(ApplicationName, Cube.Name, StreamId, ruleFileName, cancellationToken: cancellationToken)).ConfigureAwait(false);

                    RuleFileName = null;

                    return ThrowIfFailed(response?.Status);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    throw new Exception($@"Unable to end the build with the rules file ""{ruleFileName}"" in the dimension build stream ""{StreamId}"" of the cube ""{Cube.Name}"". {e.Message}", e);
                }
            }
        }

        /// <inheritdoc />
        public override async Task<string> EndAsync( CancellationToken cancellationToken = default )
        {
            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                try
                {
                    var response = await Session.RequestAsync<StreamingDimensionBuildApi, StreamProcessEndResponse>(api => api.DimensionBuildEndAsync(ApplicationName, Cube.Name, StreamId, cancellationToken: cancellationToken)).ConfigureAwait(false);

                    // The stream is gone once the server has answered, whether or not the restructure succeeded. A refusal, such as one
                    // while a rules file is being built, leaves it open.
                    IsEnded = true;
                    RuleFileName = null;
                    Session.Return();

                    return ThrowIfFailed(response?.Status);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    // A stream that the server no longer has, as after the application was stopped, can never be ended.
                    if (IsRefusal(e) && e.Message.IndexOf(@"Stream id does not exist", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        IsEnded = true;
                        RuleFileName = null;
                        Session.Forget();
                    }

                    throw new Exception($@"Unable to end the dimension build stream ""{StreamId}"" of the cube ""{Cube.Name}"". {e.Message}", e);
                }
            }
        }

        #endregion

        #region Protected Members

        /// <inheritdoc />
        private protected override string Kind => @"dimension build";

        /// <inheritdoc />
        private protected override Task SendDataAsync( string data, CancellationToken cancellationToken ) =>
            Session.RequestAsync<StreamingDimensionBuildApi, StreamProcessStartResponse>(api => api.DimensionBuildStreamDimBuildDataAsync(ApplicationName, Cube.Name, StreamId, data, cancellationToken: cancellationToken));

        #endregion
    }
}
