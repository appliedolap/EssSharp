using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A location alias of a cube: a name for the location of another cube (the target), which the calculation scripts of the cube refer to it
    /// by. The cube that holds the alias is the one that the scripts that use it are run from.
    /// </summary>
    public interface IEssLocationAlias : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the name of the location alias, as the server answers it. When an alias is made its name is trimmed of the characters up to the space
        /// (spaces, tabs and line breaks), but not of a no-break space or of any other white space beyond them. The server matches the name of an alias
        /// without regard to case, and answers the name that the alias was made with.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the cube that holds the location alias.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the server that the target cube is on, as the server answers it: the address of the agent of the server that holds the alias, for
        /// an alias made without a connection, and the host and port of the connection, for one made with a connection.
        /// </summary>
        public string ServerName { get; }

        /// <summary>
        /// Returns the name of the application of the target cube, as it was given, which the server does not check.
        /// </summary>
        public string TargetApplicationName { get; }

        /// <summary>
        /// Returns the name of the target cube, as it was given, which the server does not check.
        /// </summary>
        public string TargetCubeName { get; }

        /// <summary>
        /// Returns the user that the alias connects to the target cube as: the user of the connection, for an alias made with a connection, and
        /// empty for one that was not.
        /// </summary>
        public string UserName { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Deletes this location alias from the cube.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no alias of this name (HTTP 400, "Location alias x not found -- delete
        /// failed").</exception>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this location alias from the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no alias of this name (HTTP 400, "Location alias x not found -- delete
        /// failed").</exception>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Points this location alias at another cube.
        /// </summary>
        /// <param name="targetApplicationName">The name of the application of the target cube, which is at most 30 characters, as a string's length counts them.</param>
        /// <param name="targetCubeName">The name of the target cube, which is at most 30 characters, as a string's length counts them.</param>
        /// <exception cref="ArgumentException">A name is blank, or is more than 30 characters.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no alias of this name, or the alias was made with a connection.</exception>
        /// <remarks>
        /// <para>
        /// The alias keeps its name and its server. The server does not look for the cube that it is pointed at, and takes the name of an application
        /// or a cube that it does not have. It refuses (HTTP 400, "Alias name defined across Essbase instances cannot be updated") an alias that was
        /// made with a connection, and (HTTP 400, "Alias name does not exist") one that it has no alias of, and changes neither.
        /// </para>
        /// <para>
        /// The server makes the change by deleting the alias and making it again, so it lists the alias first afterwards, as it does the newest, and
        /// an alias that it fails to make again is gone: it is, for a name of more than 30 characters (HTTP 400, "Name too long"), and for a request
        /// with no name for the application or for the cube (HTTP 400, "NULL argument"). It takes a name that is empty or only spaces, though it
        /// refuses an empty one when an alias is made. So the library refuses a blank name and a name of more than 30 characters, and asks the server
        /// nothing.
        /// </para>
        /// <para>
        /// The server answers the change with nothing, so the alias is read back, and an exception that says that it was unable to get the alias is
        /// thrown after the change was made, and the alias has the target that it was given.
        /// </para>
        /// <para>
        /// After a failure that is not one of the two refusals that change nothing, the server may have deleted the alias without making it again, so
        /// read it again with <see cref="IEssCube.GetLocationAlias(string)"/> to see whether it is there.
        /// </para>
        /// </remarks>
        public void Update( string targetApplicationName, string targetCubeName );

        /// <summary>
        /// Asynchronously points this location alias at another cube.
        /// </summary>
        /// <param name="targetApplicationName">The name of the application of the target cube, which is at most 30 characters, as a string's length counts them.</param>
        /// <param name="targetCubeName">The name of the target cube, which is at most 30 characters, as a string's length counts them.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentException">A name is blank, or is more than 30 characters.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no alias of this name, or the alias was made with a connection.</exception>
        /// <remarks>
        /// <para>
        /// The alias keeps its name and its server. The server does not look for the cube that it is pointed at, and takes the name of an application
        /// or a cube that it does not have. It refuses (HTTP 400, "Alias name defined across Essbase instances cannot be updated") an alias that was
        /// made with a connection, and (HTTP 400, "Alias name does not exist") one that it has no alias of, and changes neither.
        /// </para>
        /// <para>
        /// The server makes the change by deleting the alias and making it again, so it lists the alias first afterwards, as it does the newest, and
        /// an alias that it fails to make again is gone: it is, for a name of more than 30 characters (HTTP 400, "Name too long"), and for a request
        /// with no name for the application or for the cube (HTTP 400, "NULL argument"). It takes a name that is empty or only spaces, though it
        /// refuses an empty one when an alias is made. So the library refuses a blank name and a name of more than 30 characters, and asks the server
        /// nothing.
        /// </para>
        /// <para>
        /// The server answers the change with nothing, so the alias is read back, and an exception that says that it was unable to get the alias is
        /// thrown after the change was made, and the alias has the target that it was given.
        /// </para>
        /// <para>
        /// After a failure that is not one of the two refusals that change nothing, the server may have deleted the alias without making it again, so
        /// read it again with <see cref="IEssCube.GetLocationAlias(string)"/> to see whether it is there.
        /// </para>
        /// </remarks>
        public Task UpdateAsync( string targetApplicationName, string targetCubeName, CancellationToken cancellationToken = default );

        #endregion
    }
}
