using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Client;

namespace EssSharp
{
    /// <summary>
    /// The server session that a stream lives in. The server knows a stream only in the session that started it, so every request of the
    /// stream rides that session, and the session is held out of the client's pool until the stream has ended.
    /// </summary>
    internal sealed class EssStreamSession
    {
        #region Private Data

        private readonly Configuration _configuration;
        private readonly ApiClient     _shared;

        // A client of the stream's own, whose pool holds the stream's session and nothing else.
        private readonly ApiClient     _own;

        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

        // The cookies of the session, kept here because a client pools nothing after a request the server refused.
        private CookieCollection       _cookies;

        #endregion

        #region Constructors

        /// <summary />
        /// <param name="configuration">The configuration of the connection.</param>
        /// <param name="shared">The client of the connection, one of whose sessions the stream takes, when it holds one.</param>
        internal EssStreamSession( Configuration configuration, ApiClient shared )
        {
            _configuration = configuration;
            _shared        = shared;
            _own           = new ApiClient(configuration.BasePath);

            // A stream takes a session the connection already holds rather than opening another, but not one that has crossed into the grid,
            // which is kept for grid requests. Without one, its first request opens it.
            _cookies = _shared.TakeSessionCookies(forGrid: false, onlyThatSort: true);
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Waits until no other request of the stream is being made, since a session takes one request at a time.
        /// </summary>
        /// <param name="cancellationToken" />
        internal async Task<IDisposable> EnterAsync( CancellationToken cancellationToken )
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

            return new Entry(_gate);
        }

        /// <summary>
        /// Makes a request in the session of the stream.
        /// </summary>
        /// <param name="request">The request to make with the given API.</param>
        internal async Task<TResult> RequestAsync<TApi, TResult>( Func<TApi, Task<TResult>> request ) where TApi : IApiAccessor, new()
        {
            if (_own.SessionCookies.IsEmpty && _cookies is not null)
                _own.SessionCookies.Add(_cookies);

            try
            {
                return await request(ApiFactory.GetApi<TApi>(_configuration, _own)).ConfigureAwait(false);
            }
            finally
            {
                if (_own.SessionCookies.TryPeek(out var cookies))
                    _cookies = cookies;
            }
        }

        /// <summary>
        /// Gives the session back to the connection, once the stream it held has ended.
        /// </summary>
        internal void Return()
        {
            if (_cookies is not null)
                _shared.SessionCookies.Add(_cookies);

            Forget();
        }

        /// <summary>
        /// Stops holding the session without giving it back, once it has been signed out of.
        /// </summary>
        internal void Forget()
        {
            while (_own.SessionCookies.TryTake(out _)) { }

            _cookies = null;
        }

        #endregion

        #region Private Types

        /// <summary />
        private sealed class Entry : IDisposable
        {
            private readonly SemaphoreSlim _gate;

            internal Entry( SemaphoreSlim gate ) => _gate = gate;

            public void Dispose() => _gate.Release();
        }

        #endregion
    }
}
