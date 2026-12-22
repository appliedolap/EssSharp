using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Client;

namespace EssSharp
{
    /// <inheritdoc cref="IEssStream" />
    public abstract class EssStream : EssObject, IEssStream
    {
        #region Private Data

        private readonly EssCube _cube;

        private volatile bool _isEnded;

        #endregion

        #region Constructors

        /// <summary />
        internal EssStream( string streamId, EssStreamSession session, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"An {nameof(EssCube)} {nameof(cube)} is required to create an {nameof(EssStream)}.");

            Session  = session;
            StreamId = streamId;
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => StreamId;

        #endregion

        #region IEssStream Members

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public string StreamId { get; }

        /// <inheritdoc />
        public bool IsEnded
        {
            get => _isEnded;
            private protected set => _isEnded = value;
        }

        /// <inheritdoc />
        public void Send( string data ) => SendAsync(data).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task SendAsync( string data, CancellationToken cancellationToken = default )
        {
            if (string.IsNullOrEmpty(data))
                throw new ArgumentException($@"Data is required to send to a stream.", nameof(data));

            using (await Session.EnterAsync(cancellationToken).ConfigureAwait(false))
            {
                ThrowIfEnded();

                try
                {
                    await SendDataAsync(data, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    throw new Exception($@"Unable to send data to the {Kind} stream ""{StreamId}"" of the cube ""{_cube.Name}"". {e.Message}", e);
                }
            }
        }

        /// <inheritdoc />
        public string End() => EndAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public abstract Task<string> EndAsync( CancellationToken cancellationToken = default );

        #endregion

        #region Internal and Protected Members

        /// <summary>
        /// The server session the stream lives in.
        /// </summary>
        private protected EssStreamSession Session { get; }

        /// <summary>
        /// What the stream is called in a message.
        /// </summary>
        private protected abstract string Kind { get; }

        /// <summary>
        /// The name of the application of the cube.
        /// </summary>
        private protected string ApplicationName => _cube.Application.Name;

        /// <summary>
        /// Makes the request that sends data to the stream.
        /// </summary>
        /// <param name="data">The data to send.</param>
        /// <param name="cancellationToken" />
        private protected abstract Task SendDataAsync( string data, CancellationToken cancellationToken );

        /// <summary />
        private protected void ThrowIfEnded()
        {
            if (IsEnded)
                throw new InvalidOperationException($@"The {Kind} stream ""{StreamId}"" has ended.");
        }

        /// <summary>
        /// Returns the status the server gave, unless it says that what was asked failed, which the server answers with success.
        /// </summary>
        /// <param name="status">The status the server gave.</param>
        private protected static string ThrowIfFailed( string status )
        {
            if (status?.IndexOf(@"failed", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new Exception(status);

            return status;
        }

        /// <summary>
        /// Returns whether the server answered a request by refusing it, which it does with a bad request.
        /// </summary>
        /// <param name="exception">The exception the request threw.</param>
        private protected static bool IsRefusal( Exception exception )
        {
            for (; exception is not null; exception = exception.InnerException)
            {
                if (exception is ApiException { ErrorCode: 400 } ||
                    exception is WebException { Response: WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } })
                    return true;
            }

            return false;
        }

        #endregion
    }
}
