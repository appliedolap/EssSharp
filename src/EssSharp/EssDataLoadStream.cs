using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <inheritdoc cref="IEssDataLoadStream" />
    public class EssDataLoadStream : EssStream, IEssDataLoadStream
    {
        #region Constructors

        /// <summary />
        internal EssDataLoadStream( string streamId, EssStreamSession session, EssCube cube ) : base(streamId, session, cube)
        {
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override EssType Type => EssType.DataLoadStream;

        #endregion

        #region IEssDataLoadStream Members

        /// <inheritdoc />
        public override async Task<string> EndAsync( CancellationToken cancellationToken = default )
        {
            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                try
                {
                    var response = await Session.RequestAsync<StreamingDataLoadApi, StreamProcessEndResponse>(api => api.DataloadEndAsync(ApplicationName, Cube.Name, StreamId, cancellationToken: cancellationToken)).ConfigureAwait(false);

                    IsEnded = true;
                    Session.Return();

                    return ThrowIfFailed(response?.Status);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    // The server drops a data load stream when it refuses to end it, so there is nothing left to end.
                    if (!IsEnded && IsRefusal(e))
                    {
                        IsEnded = true;
                        Session.Forget();
                    }

                    throw new Exception($@"Unable to end the data load stream ""{StreamId}"" of the cube ""{Cube.Name}"". {e.Message}", e);
                }
            }
        }

        /// <inheritdoc />
        public void Abort() => AbortAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task AbortAsync( CancellationToken cancellationToken = default )
        {
            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                try
                {
                    await Session.RequestAsync<UserSessionApi, bool>(async api =>
                    {
                        await api.UserSessionSignoffAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                        return true;
                    }).ConfigureAwait(false);

                    IsEnded = true;
                    Session.Forget();
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    throw new Exception($@"Unable to abort the data load stream ""{StreamId}"" of the cube ""{Cube.Name}"". {e.Message}", e);
                }
            }
        }

        #endregion

        #region Protected Members

        /// <inheritdoc />
        private protected override string Kind => @"data load";

        /// <inheritdoc />
        private protected override Task SendDataAsync( string data, CancellationToken cancellationToken ) =>
            Session.RequestAsync<StreamingDataLoadApi, StreamProcessStartResponse>(api => api.DataloadStreamDataAsync(ApplicationName, Cube.Name, StreamId, data, cancellationToken: cancellationToken));

        #endregion
    }
}
