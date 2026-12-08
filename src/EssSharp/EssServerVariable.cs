using System;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents a variable that is specific to a particular server.
    /// </summary>
    public class EssServerVariable : EssObject, IEssServerVariable
    {
        private Variable _variable;

        #region Constructors

        /// <summary />
        internal EssServerVariable( Variable variable, EssServer server ) : base(server?.Configuration, server?.Client)
        {
            _variable = variable ??
                throw new ArgumentNullException(nameof(variable), $"An API model {nameof(variable)} is required to create an {nameof(EssServerVariable)}.");

            if ( server is null )
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssServerVariable)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _variable.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Variable;

        #endregion

        #region IEssVariable Members

        /// <inheritdoc />
        public virtual VariableScope Scope => VariableScope.Server;

        /// <inheritdoc />
        public virtual string Value => _variable.Value;

        /// <inheritdoc />
        public virtual void Delete() => DeleteAsync()?.GetAwaiter().GetResult();

        /// <inheritdoc />
        public virtual Task DeleteAsync( CancellationToken cancellationToken = default ) =>
            GetApi<ServerVariablesApi>().VariablesDeleteServerVariableAsync(Name, 0, cancellationToken);

        /// <inheritdoc />
        /// <returns>This <see cref="IEssServerVariable"/>, as edited.</returns>
        public IEssServerVariable Edit( string value ) => EditAsync(value).GetAwaiter().GetResult();

        /// <inheritdoc />
        /// <returns>This <see cref="IEssServerVariable"/>, as edited.</returns>
        public async Task<IEssServerVariable> EditAsync( string value, CancellationToken cancellationToken = default )
        {
            if ( value is null )
                throw new ArgumentNullException(nameof(value), $@"A value is required to edit the variable ""{Name}"".");

            try
            {
                // The variable is named in the path. The server takes the name from there, and ignores any other the body gives.
                var body = new Variable(name: Name, value: value);

                if ( await EditVariableAsync(body, cancellationToken).ConfigureAwait(false) is not { } variable )
                    throw new Exception("The server did not return the edited variable.");

                // The server names the variable it returns, but this variable keeps its name should an answer leave it out.
                if ( string.IsNullOrEmpty(variable.Name) )
                    variable.Name = _variable.Name;

                _variable = variable;

                return this;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to edit the variable ""{Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Protected Methods

        /// <summary>
        /// Sends the edited variable to the server, through the endpoint of this variable's scope.
        /// </summary>
        /// <param name="body">The variable, with the value to store.</param>
        /// <param name="cancellationToken" />
        protected virtual Task<Variable> EditVariableAsync( Variable body, CancellationToken cancellationToken ) =>
            GetApi<ServerVariablesApi>().VariablesEditServerVariableAsync(Name, body, 0, cancellationToken);

        #endregion

        /// <summary>
        /// Returns a textual description of this variable.
        /// </summary>
        public override string ToString() =>
            $"{nameof(EssServerVariable)} {{ {nameof(Name)} = {Name}, {nameof(Value)} = {Value} }}";

    }
}
