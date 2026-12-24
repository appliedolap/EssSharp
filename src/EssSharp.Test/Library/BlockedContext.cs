using System;
using System.Threading;
using System.Threading.Tasks;

using Xunit;

namespace EssSharp.Test.Library
{
    /// <summary>
    /// Runs code as a caller on a window's thread would, to show that the synchronous members of the library do not deadlock it.
    /// </summary>
    internal static class BlockedContext
    {
        /// <summary>
        /// Runs the action on a thread whose synchronization context never runs what is posted to it, as the context of a window's
        /// thread does not while the thread is blocked. An action that blocks on a task whose continuation was posted there never
        /// finishes, so it times out and fails the test.
        /// </summary>
        /// <remarks>
        /// It catches the first await of a call that does not use ConfigureAwait(false), which is the one that continues on the thread's
        /// context. Once an await with ConfigureAwait(false) has continued off it, the awaits after it have no context to continue on, so
        /// one of them that does not use it cannot be told from one that does, and cannot hang a caller.
        /// </remarks>
        /// <param name="action">The action to run.</param>
        public static async Task RunAsync( Action action )
        {
            var completion = new TaskCompletionSource();

            var thread = new Thread(() =>
            {
                SynchronizationContext.SetSynchronizationContext(new NeverRunsSynchronizationContext());

                try
                {
                    action();
                    completion.SetResult();
                }
                catch ( Exception e )
                {
                    completion.SetException(e);
                }
            }) { IsBackground = true };

            thread.Start();

            await completion.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        }

        /// <summary>
        /// A synchronization context that accepts what is posted to it and never runs it.
        /// </summary>
        private sealed class NeverRunsSynchronizationContext : SynchronizationContext
        {
            /// <inheritdoc />
            public override void Post( SendOrPostCallback d, object state ) { }
        }
    }
}
