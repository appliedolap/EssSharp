using System;
using System.Collections.Generic;
using System.Linq;

using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Conversions between the connection and datasource API models and EssSharp's types, and the checks of what is given to make,
    /// test or change a connection or a datasource.
    /// </summary>
    internal static class ConnectionExtensions
    {
        /// <summary>
        /// Gives the body of a request that makes, tests or changes a connection, after checking the options.
        /// </summary>
        /// <param name="options">The options of the connection.</param>
        /// <param name="what">What the request does with the connection, for the message of an exception.</param>
        /// <param name="existingName">The name of the connection that is changed, which the options may leave out, or null to make or to test one.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name is blank, or is not the name of the connection that is changed, or the type or the subtype is not one of the
        /// values of its enumeration.</exception>
        internal static Connection ToConnection( this EssDatasourceConnectionOptions options, string what, string existingName = null )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), $"Options are required to {what} a connection.");

            var name = options.Name;

            if ( existingName is not null )
            {
                // The server takes the name of the connection from the path and ignores the one in the body, so a name that differs would quietly change nothing.
                if ( !string.IsNullOrWhiteSpace(name) && name != existingName )
                    throw new ArgumentException($@"The name ""{name}"" of the options is not the name of connection ""{existingName}"". The server never renames a connection when it changes one.", nameof(options));

                name = existingName;
            }

            // The server takes a name of spaces for the empty name and makes a connection by it, which it cannot be asked for again by the name.
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to {what} a connection.", nameof(options));

            if ( !Enum.IsDefined(typeof(EssDatasourceConnectionType), options.Type) || options.Type == EssDatasourceConnectionType.UNKNOWN )
                throw new ArgumentException($@"The type {options.Type} of connection ""{name}"" is not a type that the server makes a connection of, which is one of {nameof(EssDatasourceConnectionType)} but {nameof(EssDatasourceConnectionType.UNKNOWN)}.", nameof(options));

            if ( !Enum.IsDefined(typeof(EssDatasourceConnectionSubtype), options.Subtype) )
                throw new ArgumentException($@"The subtype {(int)options.Subtype} of connection ""{name}"" is not one of {nameof(EssDatasourceConnectionSubtype)}.", nameof(options));

            return new Connection(
                name:        name,
                type:        ToModel<Connection.TypeEnum>(options.Type),
                subtype:     options.Subtype == EssDatasourceConnectionSubtype.UNKNOWN ? (Connection.SubtypeEnum?) null : ToModel<Connection.SubtypeEnum>(options.Subtype),
                description: options.Description,
                path:        options.Path,
                host:        options.Host,
                port:        options.Port,
                user:        options.User,
                password:    options.Password,
                token:       options.Token,
                sid:         options.Sid,
                service:     options.Service,
                schema:      options.Schema,
                dbURL:       options.DbURL,
                dbDriver:    options.DbDriver,
                walletPath:  options.WalletPath,
                repoWallet:  options.RepoWallet);
        }

        /// <summary>
        /// Gives the body of a request that makes or changes a datasource, after checking the options.
        /// </summary>
        /// <param name="options">The options of the datasource.</param>
        /// <param name="what">What the request does with the datasource, for the message of an exception.</param>
        /// <param name="existingName">The name of the datasource that is changed, which the options may leave out, or null to make one.</param>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        /// <exception cref="ArgumentException">The name or the name of the connection is blank, the name is not that of the datasource that is changed, the type is not one of <see cref="EssDatasourceType"/>, or a column or
        /// a parameter is null, has a blank name, or has a type that is not one of <see cref="EssDatasourceColumnType"/>.</exception>
        internal static Datasource ToDatasource( this EssDatasourceOptions options, string what, string existingName = null )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), $"Options are required to {what} a datasource.");

            var name = options.Name;

            if ( existingName is not null )
            {
                // The server takes the name of the datasource from the path and ignores the one in the body, so a name that differs would quietly change nothing.
                if ( !string.IsNullOrWhiteSpace(name) && name != existingName )
                    throw new ArgumentException($@"The name ""{name}"" of the options is not the name of datasource ""{existingName}"". The server never renames a datasource when it changes one.", nameof(options));

                name = existingName;
            }

            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to {what} a datasource.", nameof(options));

            if ( string.IsNullOrWhiteSpace(options.ConnectionName) )
                throw new ArgumentException($@"The name of a connection is required to {what} datasource ""{name}"".", nameof(options));

            if ( !Enum.IsDefined(typeof(EssDatasourceType), options.Type) || options.Type == EssDatasourceType.UNKNOWN )
                throw new ArgumentException($@"The type {options.Type} of datasource ""{name}"" is not a type that the server makes a datasource of, which is one of {nameof(EssDatasourceType)} but {nameof(EssDatasourceType.UNKNOWN)}.", nameof(options));

            var columns = new List<ColumnType>();

            foreach ( var column in options.Columns ?? Enumerable.Empty<EssDatasourceColumn>() )
            {
                if ( column is null )
                    throw new ArgumentException($@"A column of datasource ""{name}"" cannot be null.", nameof(options));

                if ( string.IsNullOrWhiteSpace(column.Name) )
                    throw new ArgumentException($@"A column of datasource ""{name}"" needs a name.", nameof(options));

                columns.Add(new ColumnType(name: column.Name, type: ToColumnType(column.Type, $@"column ""{column.Name}"" of datasource ""{name}"""), format: column.Format, index: column.Index));
            }

            var parameters = new List<QueryParamsInfo>();

            foreach ( var parameter in options.QueryParameters ?? Enumerable.Empty<EssDatasourceQueryParameter>() )
            {
                if ( parameter is null )
                    throw new ArgumentException($@"A parameter of the query of datasource ""{name}"" cannot be null.", nameof(options));

                if ( string.IsNullOrWhiteSpace(parameter.Name) )
                    throw new ArgumentException($@"A parameter of the query of datasource ""{name}"" needs a name.", nameof(options));

                parameters.Add(new QueryParamsInfo(
                    index:        parameter.Index,
                    name:         parameter.Name,
                    defaultValue: parameter.DefaultValue,
                    required:     parameter.Required,
                    useSubVariable:  parameter.UseSubVariable,
                    subVariableName: parameter.SubVariableName,
                    type:         ToQueryParameterType(parameter.Type, $@"parameter ""{parameter.Name}"" of the query of datasource ""{name}""")));
            }

            return new Datasource(
                type:            ToModel<Datasource.TypeEnum>(options.Type),
                connection:      options.ConnectionName,
                description:     options.Description,
                columns:         columns.Count > 0 ? new ColumnsType(columns) : null,
                name:            name,
                delimiter:       options.Delimiter,
                query:           options.QueryText,
                application:     options.ApplicationName,
                cube:            options.CubeName,
                startRow:        options.StartRow ?? 0,
                endRow:          options.EndRow ?? 0,
                headerRow:       options.HeaderRow,
                sheet:           options.Sheet,
                queryParameters: parameters.Count > 0 ? parameters : null);
        }

        /// <summary>
        /// Gives the columns of a datasource as EssSharp's.
        /// </summary>
        /// <param name="columns">The columns of the model of the datasource.</param>
        internal static List<EssDatasourceColumn> ToEssSharpColumns( this ColumnsType columns ) =>
            columns?.Column?
                .Where(column => column is not null)
                .Select(column => new EssDatasourceColumn(column.Name, FromModel(column.Type, EssDatasourceColumnType.UNKNOWN), column.Index, column.Format))
                .ToList() ?? new List<EssDatasourceColumn>();

        /// <summary>
        /// Gives the parameters of the query of a datasource as EssSharp's.
        /// </summary>
        /// <param name="parameters">The parameters of the model of the datasource.</param>
        internal static List<EssDatasourceQueryParameter> ToEssSharpQueryParameters( this List<QueryParamsInfo> parameters ) =>
            parameters?
                .Where(parameter => parameter is not null)
                .Select(parameter => new EssDatasourceQueryParameter(parameter.Name, FromModel(parameter.Type, EssDatasourceColumnType.UNKNOWN), parameter.DefaultValue, parameter.Required, parameter.Index, parameter.SubVariableName) { UseSubVariable = parameter.UseSubVariable })
                .ToList() ?? new List<EssDatasourceQueryParameter>();

        /// <summary>
        /// Gives the model type of a column, by the name that the server knows it by.
        /// </summary>
        private static ColumnType.TypeEnum ToColumnType( EssDatasourceColumnType type, string whose ) =>
            type != EssDatasourceColumnType.UNKNOWN && Enum.IsDefined(typeof(EssDatasourceColumnType), type) ? ToModel<ColumnType.TypeEnum>(type) :
                throw new ArgumentException($"The type {(int)type} of {whose} is not one of {nameof(EssDatasourceColumnType)}.", "options");

        /// <summary>
        /// Gives the model type of a parameter of a query, by the name that the server knows it by.
        /// </summary>
        private static QueryParamsInfo.TypeEnum ToQueryParameterType( EssDatasourceColumnType type, string whose ) =>
            type != EssDatasourceColumnType.UNKNOWN && Enum.IsDefined(typeof(EssDatasourceColumnType), type) ? ToModel<QueryParamsInfo.TypeEnum>(type) :
                throw new ArgumentException($"The type {(int)type} of {whose} is not one of {nameof(EssDatasourceColumnType)}.", "options");

        /// <summary>
        /// Gives the value of a model enumeration that has the name of a value of EssSharp's, so that neither enumeration has to keep the order of the other.
        /// </summary>
        /// <typeparam name="TModel">The model enumeration.</typeparam>
        /// <param name="value">The value of EssSharp's enumeration.</param>
        internal static TModel ToModel<TModel>( Enum value ) where TModel : struct, Enum =>
            Enum.TryParse<TModel>(value.ToString(), out var model) && Enum.IsDefined(typeof(TModel), model) ? model :
                throw new ArgumentException($@"The value {value} of {value.GetType().Name} has no counterpart in {typeof(TModel).Name}.", nameof(value));

        /// <summary>
        /// Gives the value of EssSharp's enumeration that has the name of a value of a model enumeration, or the fallback when the model has none.
        /// </summary>
        /// <typeparam name="TEss">EssSharp's enumeration.</typeparam>
        /// <param name="model">The value of the model enumeration, or null.</param>
        /// <param name="fallback">What to give for a value that EssSharp's enumeration does not have.</param>
        internal static TEss FromModel<TEss>( Enum model, TEss fallback ) where TEss : struct, Enum =>
            model is not null && Enum.TryParse<TEss>(model.ToString(), out var value) && Enum.IsDefined(typeof(TEss), value) ? value : fallback;
    }
}
