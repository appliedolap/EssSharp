using System.Threading.Tasks;
using System.Threading;

namespace EssSharp
{
    /// <summary />
    public interface IEssServerVariable : IEssObject
    {
        /// <summary>
        /// Deletes this variable.
        /// </summary>
        /// <param name="cancellationToken" />
        public void Delete();

        /// <summary>
        /// Asynchronously deletes this variable.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Edits the value of this variable. The variable then reports the value the server stored.
        /// </summary>
        /// <param name="value">The new value. An empty value clears the variable's value, which the server then reports as none (null).</param>
        /// <returns>This variable, as edited.</returns>
        /// <exception cref="System.ArgumentNullException">The value is null.</exception>
        /// <remarks>The server refuses a value of more than 256 characters. It accepts a value of nothing but whitespace, and an empty one, which <see cref="IEssServer.CreateVariable(string, string)"/> refuses.</remarks>
        public IEssServerVariable Edit( string value );

        /// <summary>
        /// Asynchronously edits the value of this variable. The variable then reports the value the server stored.
        /// </summary>
        /// <param name="value">The new value. An empty value clears the variable's value, which the server then reports as none (null).</param>
        /// <param name="cancellationToken" />
        /// <returns>This variable, as edited.</returns>
        /// <exception cref="System.ArgumentNullException">The value is null.</exception>
        /// <remarks>The server refuses a value of more than 256 characters. It accepts a value of nothing but whitespace, and an empty one, which <see cref="IEssServer.CreateVariable(string, string)"/> refuses.</remarks>
        public Task<IEssServerVariable> EditAsync( string value, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the scope of this variable.
        /// </summary>
        public VariableScope Scope { get; }

        /// <summary>
        /// Returns the value of this variable.
        /// </summary>
        public string Value { get; }

    }

    /// <summary>
    /// The <see cref="IEssServerVariable" /> scope.
    /// </summary>
    public enum VariableScope
    {
        /// <summary />
        Server,
        /// <summary />
        Application,
        /// <summary />
        Cube
    }
}
