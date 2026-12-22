using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A streaming dimension build, started by <see cref="IEssCube.StartDimensionBuildStream(EssRestructureOption?)"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For each rules file, call <see cref="StartRuleBuild(string)"/>, send the records that the file reads with <see cref="IEssStream.Send(string)"/>,
    /// and call <see cref="EndRuleBuild"/>. One rules file is built at a time. Then call <see cref="IEssStream.End"/>, at which the server
    /// restructures the cube: the outline has nothing of the stream until then. The server refuses to end a stream while a rules file is being built.
    /// </para>
    /// <para>
    /// Always end a stream that was started. There is no way to abort one, and while it is open the server refuses another streaming dimension
    /// build of the cube. Signing out of the session of the stream does not release the cube: only stopping its application does.
    /// </para>
    /// <para>
    /// The server answers a build or a restructure that failed with success and a status that says it failed, which is thrown as an exception.
    /// </para>
    /// <para>
    /// Ending a stream restructures the cube with the option the stream was started with, even when nothing was built: a stream that was started
    /// to keep no data empties the cube when it is ended.
    /// </para>
    /// <para>
    /// When the server no longer has the stream, as after the application of the cube was stopped, <see cref="IEssStream.End"/> throws and
    /// <see cref="IEssStream.IsEnded"/> is then true.
    /// </para>
    /// </remarks>
    public interface IEssDimensionBuildStream : IEssStream
    {
        /// <summary>
        /// Returns the name of the rules file being built, or null when none is. It is also the name after a start or an end of which the outcome
        /// is not known, so that the build can still be ended.
        /// </summary>
        public string RuleFileName { get; }

        /// <summary>
        /// Starts building with a rules file of the cube.
        /// </summary>
        /// <param name="ruleFileName">The name of the rules file, with or without its extension. The server refuses a path.</param>
        /// <exception cref="System.ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request: the cube has no rules file of the name, or another one is being built.</exception>
        public void StartRuleBuild( string ruleFileName );

        /// <summary>
        /// Asynchronously starts building with a rules file of the cube.
        /// </summary>
        /// <param name="ruleFileName">The name of the rules file, with or without its extension. The server refuses a path.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="System.ArgumentException">The name is null, empty or only white space.</exception>
        /// <exception cref="System.InvalidOperationException">The stream has ended.</exception>
        /// <exception cref="System.Exception">The server refuses the request: the cube has no rules file of the name, or another one is being built.</exception>
        public Task StartRuleBuildAsync( string ruleFileName, CancellationToken cancellationToken = default );

        /// <summary>
        /// Ends the build of the rules file that <see cref="StartRuleBuild(string)"/> started.
        /// </summary>
        /// <returns>What the server says became of the build, such as <c>Dimension build completed successfully</c>.</returns>
        /// <exception cref="System.InvalidOperationException">The stream has ended, or no rules file is being built.</exception>
        /// <exception cref="System.Exception">The server refuses the request, or says that the build failed.</exception>
        public string EndRuleBuild();

        /// <summary>
        /// Asynchronously ends the build of the rules file that <see cref="StartRuleBuild(string)"/> started.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>What the server says became of the build, such as <c>Dimension build completed successfully</c>.</returns>
        /// <exception cref="System.InvalidOperationException">The stream has ended, or no rules file is being built.</exception>
        /// <exception cref="System.Exception">The server refuses the request, or says that the build failed.</exception>
        public Task<string> EndRuleBuildAsync( CancellationToken cancellationToken = default );
    }
}
