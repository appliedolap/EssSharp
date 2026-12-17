using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

using Newtonsoft.Json.Linq;

namespace EssSharp
{
    /// <summary>
    /// Represents an MDX report that is saved in a cube.
    /// </summary>
    public class EssMdxReport : EssObject, IEssMdxReport
    {
        #region Private Data

        private readonly EssCube   _cube;
        private          NamedQuery _report;
        private          bool?     _aiGenerated;

        #endregion

        #region Constructors

        /// <summary />
        internal EssMdxReport( NamedQuery report, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _report = report ??
                throw new ArgumentNullException(nameof(report), $"An API model {nameof(report)} is required to create an {nameof(EssMdxReport)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"A {nameof(cube)} is required to create an {nameof(EssMdxReport)}.");
        }

        /// <summary>
        /// Creates a report from an entry of the list of the reports of a cube, which gives the name, the kind, the description and whether the report is AI generated, and
        /// not the MDX, the preferences or the question in natural language.
        /// </summary>
        internal EssMdxReport( QueryMetadata listed, EssCube cube ) : this(ToNamedQuery(listed), cube)
        {
            _aiGenerated = listed.AiGenerated;
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _report.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.MdxReport;

        #endregion

        #region IEssMdxReport Properties

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public NamedQueryType QueryType => _report.Type is { } type && Enum.TryParse<NamedQueryType>(type.ToString(), out var queryType) ? queryType : NamedQueryType.Unknown;

        /// <inheritdoc />
        public string Description => _report.Query?.Description;

        /// <inheritdoc />
        public string Mdx => _report.Query?.Spec;

        /// <inheritdoc />
        public EssQueryPreferences Preferences => ToEssQueryPreferences(_report.Query?.Preferences);

        /// <inheritdoc />
        public string NaturalLanguageQuery => _report.Query?.Nlq;

        /// <inheritdoc />
        public bool IsAiGenerated => _aiGenerated ?? !string.IsNullOrEmpty(NaturalLanguageQuery);

        #endregion

        #region IEssMdxReport Methods

        /// <inheritdoc />
        public void GetDetails() => GetDetailsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task GetDetailsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                _report      = await _cube.GetMdxReportModelAsync(Name, cancellationToken).ConfigureAwait(false);
                _aiGenerated = null;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the details of MDX report ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( string mdx, EssMdxReportOptions options = null ) => UpdateAsync(mdx, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( string mdx, EssMdxReportOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(mdx) )
                throw new ArgumentException("MDX is required to update an MDX report.", nameof(mdx));

            try
            {
                var api   = GetApi<MDXReportsApi>();
                var query = ToQuery(mdx, options);

                // The server answers a change with the report it holds now. A report that is named rename is not changed: the request is for the route of a rename, which
                // the server answers with nothing at all, so there is no report to take.
                if ( await api.NamedqueriesEditNamedQueryAsync(_cube.Application.Name, _cube.Name, Name, query, 0, cancellationToken).ConfigureAwait(false) is not { } saved )
                    throw new Exception("Received an empty or invalid response.");

                // What the answer leaves out is what the report has: the name and the kind do not change, and the query is the one that was given, which replaces all of it.
                if ( string.IsNullOrEmpty(saved.Name) )
                    saved.Name = Name;

                saved.Type  ??= _report.Type;
                saved.Query ??= query;

                _report      = saved;
                _aiGenerated = null;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update MDX report ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Rename( string newName ) => RenameAsync(newName).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task RenameAsync( string newName, CancellationToken cancellationToken = default )
        {
            // The server takes an empty name for the new one, and makes a report that cannot be asked for by its name.
            if ( string.IsNullOrWhiteSpace(newName) )
                throw new ArgumentException("A new name is required to rename an MDX report.", nameof(newName));

            try
            {
                var api = GetApi<MDXReportsApi>();

                await api.RenameAsync(_cube.Application.Name, _cube.Name, Name, newName, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to rename MDX report ""{Name}"" of cube ""{_cube.Name}"" to ""{newName}"". {e.Message}", e);
            }

            // The server answers the rename of a report that it does not have as done, and changes nothing, so what it holds by the new name is read back.
            try
            {
                _report      = await _cube.GetMdxReportModelAsync(newName, cancellationToken).ConfigureAwait(false);
                _aiGenerated = null;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e ) when ( e is WebException { Response: WebExceptionRestResponse { StatusCode: HttpStatusCode.BadRequest } } )
            {
                throw new Exception($@"The server answered the rename of MDX report ""{Name}"" of cube ""{_cube.Name}"" to ""{newName}"", but it has no report of the new name, as it has not the report to rename. {e.Message}", e);
            }
            catch ( Exception e )
            {
                // Any other failure says nothing of the report, which may have been renamed, so the report keeps its name until it is read again.
                throw new Exception($@"The server answered the rename of MDX report ""{Name}"" of cube ""{_cube.Name}"" to ""{newName}"", but the report could not be read by the new name, so whether it was renamed is not known, and this report keeps its name until it is read again. {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<MDXReportsApi>();

                await api.NamedqueriesDeleteNamedQueryAsync(_cube.Application.Name, _cube.Name, Name, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete MDX report ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public EssQueryReport GetReport( string aliasTable = null, EssQueryPreferences preferences = null ) => GetReportAsync(aliasTable, preferences).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<EssQueryReport> GetReportAsync( string aliasTable = null, EssQueryPreferences preferences = null, CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ExecuteMDXApi>();

                if ( await api.MDXExecutenqAsync(_cube.Application.Name, _cube.Name, Name, aliasTable: string.IsNullOrWhiteSpace(aliasTable) ? null : aliasTable, cancellationToken: cancellationToken).ConfigureAwait(false) is not JObject response )
                    throw new Exception("Received an empty or invalid response.");

                // The server streams the answer, so it can fail after it says that the request is done, and says why in the answer.
                if ( response["errorMessage"] is { Type: JTokenType.String } error && !string.IsNullOrEmpty((string)error) )
                    throw new Exception((string)error);

                if ( response["metadata"] is not JObject )
                    throw new Exception("Unable to capture result metadata.");

                return EssMdxScript.BuildQueryReport(response, preferences ?? new EssQueryPreferences());
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to run MDX report ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Gives the details of a report to save with its MDX.
        /// </summary>
        /// <param name="mdx">The MDX of the report.</param>
        /// <param name="options">What else to save with it, or null for nothing else.</param>
        internal static Query ToQuery( string mdx, EssMdxReportOptions options ) =>
            new Query(description: options?.Description, spec: mdx, preferences: ToModel(options?.Preferences), nlq: options?.NaturalLanguageQuery);

        #endregion

        #region Private Methods

        /// <summary>
        /// Gives the model of a report for an entry of the list of the reports of a cube, which has no MDX or preferences.
        /// </summary>
        private static NamedQuery ToNamedQuery( QueryMetadata listed )
        {
            if ( listed is null )
                throw new ArgumentNullException(nameof(listed), $"An API model {nameof(listed)} is required to create an {nameof(EssMdxReport)}.");

            return new NamedQuery(listed.Name, listed.Type is { } type && Enum.TryParse<NamedQuery.TypeEnum>(type.ToString(), out var queryType) ? queryType : null, new Query(description: listed.Description));
        }

        /// <summary>
        /// Gives the preferences that the server keeps with a report, which are not those that <c>ToNamedQueriesPreferences</c> gives to run a query: they include the alias table.
        /// </summary>
        private static NamedQueriesPreferences ToModel( EssQueryPreferences preferences ) => preferences is null ? null : new NamedQueriesPreferences
        {
            Dataless             = preferences.Dataless,
            HideRestrictedData   = preferences.HideRestrictedData,
            CellAttributes       = preferences.CellAttributes,
            FormatString         = preferences.FormatString,
            FormatValues         = preferences.FormatValues,
            MeaninglessCells     = preferences.MeaninglessCells,
            TextList             = preferences.TextList,
            UrlDrillThrough      = preferences.UrlDrillThrough,
            AliasTableName       = preferences.AliasTable,
            MemberIdentifierType = preferences.MemberIdentifier switch
            {
                EssQueryReport.ReportMemberIdentifier.Name       => NamedQueriesPreferences.MemberIdentifierTypeEnum.NAME,
                EssQueryReport.ReportMemberIdentifier.Alias      => NamedQueriesPreferences.MemberIdentifierTypeEnum.ALIAS,
                EssQueryReport.ReportMemberIdentifier.UniqueName => NamedQueriesPreferences.MemberIdentifierTypeEnum.UNIQUENAME,
                _                                                => null
            }
        };

        /// <summary>
        /// Gives the preferences of a query for those that the server keeps with a report, and, for the others, what a new <see cref="EssQueryPreferences"/> has.
        /// </summary>
        private static EssQueryPreferences ToEssQueryPreferences( NamedQueriesPreferences preferences )
        {
            if ( preferences is null )
                return null;

            var result = new EssQueryPreferences
            {
                Dataless           = preferences.Dataless,
                HideRestrictedData = preferences.HideRestrictedData,
                CellAttributes     = preferences.CellAttributes,
                FormatString       = preferences.FormatString,
                FormatValues       = preferences.FormatValues,
                MeaninglessCells   = preferences.MeaninglessCells,
                TextList           = preferences.TextList,
                UrlDrillThrough    = preferences.UrlDrillThrough
            };

            if ( !string.IsNullOrEmpty(preferences.AliasTableName) )
                result.AliasTable = preferences.AliasTableName;

            switch ( preferences.MemberIdentifierType )
            {
                case NamedQueriesPreferences.MemberIdentifierTypeEnum.NAME:       result.MemberIdentifier = EssQueryReport.ReportMemberIdentifier.Name;       break;
                case NamedQueriesPreferences.MemberIdentifierTypeEnum.ALIAS:      result.MemberIdentifier = EssQueryReport.ReportMemberIdentifier.Alias;      break;
                case NamedQueriesPreferences.MemberIdentifierTypeEnum.UNIQUENAME: result.MemberIdentifier = EssQueryReport.ReportMemberIdentifier.UniqueName; break;
            }

            return result;
        }

        #endregion
    }
}
