using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// A scenario of a scenario-enabled cube.
    /// </summary>
    public class EssScenario : EssObject, IEssScenario
    {
        #region Private Data

        // The name under which the list of changes gives the base value, beside the value under the scenario's own name.
        private const string BaseColumn = @"Base";

        private readonly EssServer _server;
        private ScenarioBean _scenario;
        private bool?        _useCalculatedValues;
        private int?         _commentCount;

        #endregion

        #region Constructors

        /// <summary />
        /// <param name="scenario">The scenario as the server answered it.</param>
        /// <param name="server">The server that holds the scenario.</param>
        /// <param name="useCalculatedValues">Whether the scenario works on calculated values, or null when that is not known.</param>
        /// <param name="commentCount">The number of comments on the scenario, or null when that is not known.</param>
        internal EssScenario( ScenarioBean scenario, EssServer server, bool? useCalculatedValues = null, int? commentCount = null ) : base(server?.Configuration, server?.Client)
        {
            _scenario = scenario ??
                throw new ArgumentNullException(nameof(scenario), $"An API model {nameof(scenario)} is required to create an {nameof(EssScenario)}.");

            _server = server ??
                throw new ArgumentNullException(nameof(server), $"An {nameof(EssServer)} {nameof(server)} is required to create an {nameof(EssScenario)}.");

            _useCalculatedValues = useCalculatedValues;
            _commentCount        = commentCount;
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _scenario.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.Scenario;

        #endregion

        #region IEssScenario Properties

        /// <inheritdoc />
        public IEssServer Server => _server;

        /// <inheritdoc />
        public long Id => _scenario.Id;

        /// <inheritdoc />
        public string Description => string.IsNullOrEmpty(_scenario.Description) ? null : _scenario.Description;

        /// <inheritdoc />
        public string Owner => _scenario.Owner;

        /// <inheritdoc />
        public EssScenarioPriority Priority => _scenario.Priority switch
        {
            ScenarioBean.PriorityEnum.LOW    => EssScenarioPriority.Low,
            ScenarioBean.PriorityEnum.MEDIUM => EssScenarioPriority.Medium,
            ScenarioBean.PriorityEnum.HIGH   => EssScenarioPriority.High,
            _                                => EssScenarioPriority.Unknown
        };

        /// <inheritdoc />
        public EssScenarioState State => _scenario.State switch
        {
            ScenarioBean.StateEnum.NEW       => EssScenarioState.New,
            ScenarioBean.StateEnum.SUBMITTED => EssScenarioState.Submitted,
            ScenarioBean.StateEnum.APPROVED  => EssScenarioState.Approved,
            ScenarioBean.StateEnum.REJECTED  => EssScenarioState.Rejected,
            ScenarioBean.StateEnum.APPLIED   => EssScenarioState.Applied,
            _                                => EssScenarioState.Unknown
        };

        /// <inheritdoc />
        public DateTime DueDate => DateTimeOffset.FromUnixTimeMilliseconds(_scenario.DueDate).UtcDateTime;

        /// <inheritdoc />
        public DateTime CreatedTime => DateTimeOffset.FromUnixTimeMilliseconds(_scenario.CreatedTime).UtcDateTime;

        /// <inheritdoc />
        public DateTime? SubmittedTime => ToTime(_scenario.SubmittedTime);

        /// <inheritdoc />
        public DateTime? AppliedTime => ToTime(_scenario.AppliedTime);

        /// <inheritdoc />
        public DateTime? RefreshedTime => ToTime(_scenario.RefreshedTime);

        /// <inheritdoc />
        public string ApplicationName => _scenario.Application;

        /// <inheritdoc />
        public string CubeName => _scenario.Database;

        /// <inheritdoc />
        public string SandboxName => _scenario.Sandbox;

        /// <inheritdoc />
        public bool IsOverdue => _scenario.Overdue;

        /// <inheritdoc />
        public bool? UseCalculatedValues => _useCalculatedValues;

        /// <inheritdoc />
        public int? CommentCount => _commentCount;

        #endregion

        #region IEssScenario Methods

        /// <inheritdoc />
        public IEssScenario Update( EssScenarioUpdateOptions options ) => UpdateAsync(options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenario> UpdateAsync( EssScenarioUpdateOptions options, CancellationToken cancellationToken = default )
        {
            if ( options is null )
                throw new ArgumentNullException(nameof(options), $"Options are required to update an {nameof(EssScenario)}.");

            var body = new ScenarioEditBean(
                dueDate:     options.DueDate is { } dueDate ? ToServerTime(dueDate, nameof(options)) : default,
                priority:    options.Priority is { } priority ? ToEditPriority(priority, nameof(options)) : null,
                owner:       options.Owner,
                description: options.Description);

            var failure = $@"update the scenario ""{Name}"".";

            Adopt(await SendAsync(api => api.ScenariosPatchAsync(id: Id, body: body, cancellationToken: cancellationToken), failure).ConfigureAwait(false), failure);

            return this;
        }

        /// <inheritdoc />
        public IEssScenario ReplaceApproversAndParticipants( IEnumerable<string> approverIds = null, IEnumerable<string> participantIds = null ) =>
            ReplaceApproversAndParticipantsAsync(approverIds, participantIds).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenario> ReplaceApproversAndParticipantsAsync( IEnumerable<string> approverIds = null, IEnumerable<string> participantIds = null, CancellationToken cancellationToken = default )
        {
            if ( approverIds is null && participantIds is null )
                throw new ArgumentException($"Approvers, participants or both are required to replace them on an {nameof(EssScenario)}.", nameof(approverIds));

            var approvers    = ToUserIds(approverIds, nameof(approverIds));
            var participants = ToUserIds(participantIds, nameof(participantIds));

            var failure = $@"replace the approvers and participants of the scenario ""{Name}"".";

            // The server's full update replaces everything it is sent and removes the approvers and participants it is not
            // sent, so what stays is read first and sent back. The scripts go back too, so that they cannot be lost by it.
            var current = await SendAsync(api => api.ScenariosGetAsync(id: Id, expand: @"all", cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            Adopt(current, failure, isFullRead: true);

            var body = new ScenarioBean(
                name:                current.Name,
                application:         current.Application,
                database:            current.Database,
                dueDate:             current.DueDate,
                owner:               current.Owner,
                priority:            current.Priority,
                description:         current.Description,
                useCalculatedValues: current.UseCalculatedValues,
                scripts:             current.Scripts,
                approvers:           approvers?.Select(id => new ApproverBean(id: id)).ToList() ?? current.Approvers,
                participants:        participants?.Select(id => new ParticipantBean(id: id)).ToList() ?? current.Participants);

            Adopt(await SendAsync(api => api.ScenariosUpdateAsync(id: Id, body: body, cancellationToken: cancellationToken), failure).ConfigureAwait(false), failure);

            return this;
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task DeleteAsync( CancellationToken cancellationToken = default ) =>
            SendAsync(api => api.ScenariosDeleteAsync(id: Id, cancellationToken: cancellationToken), $@"delete the scenario ""{Name}"".");

        /// <inheritdoc />
        public IEssScenario Submit( string comment = null ) => SubmitAsync(comment).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> SubmitAsync( string comment = null, CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"submit", new ScenarioActionPayload(comment: comment), null, $@"submit the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario Approve( string comment = null ) => ApproveAsync(comment).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> ApproveAsync( string comment = null, CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"approve", new ScenarioActionPayload(comment: comment), null, $@"approve the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario Reject( string comment = null ) => RejectAsync(comment).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> RejectAsync( string comment = null, CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"reject", new ScenarioActionPayload(comment: comment), null, $@"reject the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario Apply( string comment = null ) => ApplyAsync(comment).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> ApplyAsync( string comment = null, CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"apply", new ScenarioActionPayload(comment: comment), null, $@"apply the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario RefreshData( bool overwrite = false ) => RefreshDataAsync(overwrite).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> RefreshDataAsync( bool overwrite = false, CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"refresh", new ScenarioActionPayload(), overwrite, $@"refresh the data of the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario ClearData() => ClearDataAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task<IEssScenario> ClearDataAsync( CancellationToken cancellationToken = default ) =>
            PerformActionAsync(@"clear", new ScenarioActionPayload(), null, $@"clear the data of the scenario ""{Name}"".", cancellationToken);

        /// <inheritdoc />
        public IEssScenario Copy( string name, EssScenarioCopyOptions options = null ) => CopyAsync(name, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenario> CopyAsync( string name, EssScenarioCopyOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(name) )
                throw new ArgumentException($"A name is required to copy an {nameof(EssScenario)}.", nameof(name));

            options ??= new EssScenarioCopyOptions();

            var body = new ScenarioActionPayload(
                to:          name,
                copyOptions: new CopyOptions(comments: options.Comments, data: options.Data, approvers: options.Approvers, participants: options.Participants));

            var failure = $@"copy the scenario ""{Name}"" to ""{name}"".";

            var copy = await SendAsync(api => api.ScenariosPerformActionAsync(id: Id, action: @"copy", body: body, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            return new EssScenario(Require(copy, failure), _server, _useCalculatedValues, options.Comments ? (int?)null : 0);
        }

        /// <inheritdoc />
        public List<EssScenarioChange> GetChanges() => GetChangesAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssScenarioChange>> GetChangesAsync( CancellationToken cancellationToken = default )
        {
            if ( string.Equals(Name, BaseColumn, StringComparison.Ordinal) )
                throw new InvalidOperationException($@"The changes of a scenario called ""{BaseColumn}"" cannot be read, because the server gives its values and the base values under the same name.");

            var failure = $@"get the changes of the scenario ""{Name}"".";

            var answer = await SendAsync(api => api.ScenariosGetChangeDataAsync(id: Id, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            RequireWholeList(answer?.HasMore, failure);

            return answer?.Items?.Select(ToChange).ToList() ?? new List<EssScenarioChange>();
        }

        /// <inheritdoc />
        public List<EssScenarioApprover> GetApprovers() => GetApproversAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssScenarioApprover>> GetApproversAsync( CancellationToken cancellationToken = default )
        {
            var failure = $@"get the approvers of the scenario ""{Name}"".";

            var answer = await SendAsync(api => api.ScenariosGetApproversAsync(scenarioId: Id, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            RequireWholeList(answer?.HasMore, failure);

            return answer?.Items?.Select(approver => new EssScenarioApprover(approver.Id, approver.Name, approver.Email, approver.Approved, ToTime(approver.Time))).ToList()
                ?? new List<EssScenarioApprover>();
        }

        /// <inheritdoc />
        public void AddApprover( string userId ) => AddApproverAsync(userId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task AddApproverAsync( string userId, CancellationToken cancellationToken = default )
        {
            RequireUserId(userId, nameof(userId));

            return SendAsync(api => api.ScenariosAddApproverAsync(scenarioId: Id, body: new ApproverBean(id: userId), cancellationToken: cancellationToken), $@"add the approver ""{userId}"" to the scenario ""{Name}"".");
        }

        /// <inheritdoc />
        public void RemoveApprover( string userId ) => RemoveApproverAsync(userId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task RemoveApproverAsync( string userId, CancellationToken cancellationToken = default )
        {
            RequireUserId(userId, nameof(userId));

            return SendAsync(api => api.ScenariosDeleteApproverAsync(scenarioId: Id, userId: userId, cancellationToken: cancellationToken), $@"remove the approver ""{userId}"" from the scenario ""{Name}"".");
        }

        /// <inheritdoc />
        public List<EssScenarioParticipant> GetParticipants() => GetParticipantsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssScenarioParticipant>> GetParticipantsAsync( CancellationToken cancellationToken = default )
        {
            var failure = $@"get the participants of the scenario ""{Name}"".";

            var answer = await SendAsync(api => api.ScenariosGetParticipantsAsync(scenarioId: Id, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            RequireWholeList(answer?.HasMore, failure);

            return answer?.Items?.Select(participant => new EssScenarioParticipant(participant.Id, participant.Name, participant.Email)).ToList()
                ?? new List<EssScenarioParticipant>();
        }

        /// <inheritdoc />
        public void AddParticipant( string userId ) => AddParticipantAsync(userId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task AddParticipantAsync( string userId, CancellationToken cancellationToken = default )
        {
            RequireUserId(userId, nameof(userId));

            return SendAsync(api => api.ScenariosAddParticipantAsync(scenarioId: Id, body: new ParticipantBean(id: userId), cancellationToken: cancellationToken), $@"add the participant ""{userId}"" to the scenario ""{Name}"".");
        }

        /// <inheritdoc />
        public void RemoveParticipant( string userId ) => RemoveParticipantAsync(userId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task RemoveParticipantAsync( string userId, CancellationToken cancellationToken = default )
        {
            RequireUserId(userId, nameof(userId));

            return SendAsync(api => api.ScenariosDeleteParticipantAsync(scenarioId: Id, userId: userId, cancellationToken: cancellationToken), $@"remove the participant ""{userId}"" from the scenario ""{Name}"".");
        }

        /// <inheritdoc />
        public List<IEssScenarioComment> GetComments() => GetCommentsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<IEssScenarioComment>> GetCommentsAsync( CancellationToken cancellationToken = default )
        {
            var failure = $@"get the comments of the scenario ""{Name}"".";

            var answer = await SendAsync(api => api.ScenariosGetCommentsAsync(scenarioId: Id, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            RequireWholeList(answer?.HasMore, failure);

            return answer?.Items?.Select(comment => (IEssScenarioComment)new EssScenarioComment(comment, this)).ToList()
                ?? new List<IEssScenarioComment>();
        }

        /// <inheritdoc />
        public IEssScenarioComment GetComment( long commentId ) => GetCommentAsync(commentId).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenarioComment> GetCommentAsync( long commentId, CancellationToken cancellationToken = default )
        {
            if ( commentId <= 0 )
                throw new ArgumentOutOfRangeException(nameof(commentId), commentId, $"A comment ID is required to get an {nameof(EssScenarioComment)}.");

            var failure = $@"get comment {commentId} of the scenario ""{Name}"".";

            var comment = await SendAsync(api => api.ScenariosGetCommentAsync(scenarioId: Id, commentId: commentId, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            return new EssScenarioComment(Require(comment, failure), this);
        }

        /// <inheritdoc />
        public IEssScenarioComment AddComment( string message ) => AddCommentAsync(message).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenarioComment> AddCommentAsync( string message, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(message) )
                throw new ArgumentException($"A message is required to add an {nameof(EssScenarioComment)}.", nameof(message));

            var failure = $@"add a comment to the scenario ""{Name}"".";

            var comment = await SendAsync(api => api.ScenariosAddCommentAsync(scenarioId: Id, body: new CommentBean(message: message), cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            return new EssScenarioComment(Require(comment, failure), this);
        }

        /// <inheritdoc />
        public List<EssScenarioScript> GetScripts() => GetScriptsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<List<EssScenarioScript>> GetScriptsAsync( CancellationToken cancellationToken = default )
        {
            var failure = $@"get the scripts of the scenario ""{Name}"".";

            var answer = await SendAsync(api => api.ScenariosGetScriptsAsync(scenarioId: Id, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            RequireWholeList(answer?.HasMore, failure);

            return answer?.Items?.Select(script => new EssScenarioScript(script.Type switch
                {
                    ScriptBean.TypeEnum.REFRESH => EssScenarioScriptType.Refresh,
                    ScriptBean.TypeEnum.CLEAR   => EssScenarioScriptType.Clear,
                    ScriptBean.TypeEnum.APPLY   => EssScenarioScriptType.Apply,
                    _                           => EssScenarioScriptType.Unknown
                }, script.Content)).ToList()
                ?? new List<EssScenarioScript>();
        }

        /// <inheritdoc />
        public void UpdateScript( EssScenarioScriptType type, string content ) => UpdateScriptAsync(type, content).GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task UpdateScriptAsync( EssScenarioScriptType type, string content, CancellationToken cancellationToken = default )
        {
            var (name, scriptType) = type switch
            {
                EssScenarioScriptType.Refresh => (@"refresh", ScriptBean.TypeEnum.REFRESH),
                EssScenarioScriptType.Clear   => (@"clear", ScriptBean.TypeEnum.CLEAR),
                EssScenarioScriptType.Apply   => (@"apply", ScriptBean.TypeEnum.APPLY),
                _                             => throw new ArgumentOutOfRangeException(nameof(type), type, $"A script type is required to update a script of an {nameof(EssScenario)}.")
            };

            if ( string.IsNullOrWhiteSpace(content) )
                throw new ArgumentException($"Content is required to update a script of an {nameof(EssScenario)}.", nameof(content));

            return SendAsync(api => api.ScenariosUpdateScriptAsync(scenarioId: Id, scriptType: name, body: new ScriptBean(content: content, type: scriptType), cancellationToken: cancellationToken), $@"update the {name} script of the scenario ""{Name}"".");
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Asynchronously asks the server for the scenarios that the options describe, or for their number.
        /// </summary>
        /// <param name="api">The API to ask.</param>
        /// <param name="options">Which scenarios, and in which order.</param>
        /// <param name="applicationName">The application, in place of the one in the options.</param>
        /// <param name="cubeName">The cube, in place of the one in the options.</param>
        /// <param name="count">Whether to ask for the number of scenarios only.</param>
        /// <param name="cancellationToken" />
        internal static Task<ScenarioCollectionResponse> SearchAsync( ScenariosApi api, EssScenarioSearchOptions options, string applicationName, string cubeName, bool count, CancellationToken cancellationToken ) =>
            api.ScenariosGetScenariosAsync(
                filter:            NullIfBlank(options.NameFilter),
                role:              options.Role?.ToString().ToLowerInvariant(),
                overdue:           options.Overdue ? true : (bool?)null,
                state:             options.State?.ToString().ToUpperInvariant(),
                application:       NullIfBlank(applicationName ?? options.ApplicationName),
                database:          NullIfBlank(cubeName ?? options.CubeName),
                approvalPending:   options.ApprovalPending ? true : (bool?)null,
                offset:            count ? null : (long?)options.Offset,
                limit:             count ? null : (long?)options.Limit,
                orderBy:           count ? null : ToOrderBy(options),
                count:             count ? true : (bool?)null,
                cancellationToken: cancellationToken);

        /// <summary>
        /// Throws for search options that name no state, role or order, or that have a negative offset or limit.
        /// </summary>
        /// <param name="options">The options to check.</param>
        /// <param name="parameterName">The name of the parameter that holds the options.</param>
        internal static void Validate( EssScenarioSearchOptions options, string parameterName )
        {
            if ( options.State is { } state && (state == EssScenarioState.Unknown || !Enum.IsDefined(typeof(EssScenarioState), state)) )
                throw new ArgumentOutOfRangeException(parameterName, state, "Scenarios cannot be listed by this state.");

            if ( options.Role is { } role && !Enum.IsDefined(typeof(EssScenarioRole), role) )
                throw new ArgumentOutOfRangeException(parameterName, role, "Scenarios cannot be listed by this role.");

            if ( options.OrderBy is { } orderBy && !Enum.IsDefined(typeof(EssScenarioOrderBy), orderBy) )
                throw new ArgumentOutOfRangeException(parameterName, orderBy, "Scenarios cannot be ordered by this field.");

            if ( options.Offset < 0 )
                throw new ArgumentOutOfRangeException(parameterName, options.Offset, "The offset cannot be negative.");

            if ( options.Limit < 0 )
                throw new ArgumentOutOfRangeException(parameterName, options.Limit, "The limit cannot be negative.");
        }

        /// <summary>
        /// Returns the number of milliseconds since 1970 that the server writes a time as.
        /// </summary>
        /// <param name="time">The time. One of unspecified kind is taken as local time.</param>
        /// <param name="parameterName">The name of the parameter that holds the time.</param>
        internal static long ToServerTime( DateTime time, string parameterName )
        {
            if ( time == default )
                throw new ArgumentException("A due date is required.", parameterName);

            return new DateTimeOffset(time).ToUnixTimeMilliseconds();
        }

        /// <summary>
        /// Returns the given priority as the create request writes it.
        /// </summary>
        /// <param name="priority">The priority.</param>
        /// <param name="parameterName">The name of the parameter that holds the priority.</param>
        internal static ScenarioBean.PriorityEnum ToPriority( EssScenarioPriority priority, string parameterName ) => priority switch
        {
            EssScenarioPriority.Low    => ScenarioBean.PriorityEnum.LOW,
            EssScenarioPriority.Medium => ScenarioBean.PriorityEnum.MEDIUM,
            EssScenarioPriority.High   => ScenarioBean.PriorityEnum.HIGH,
            _                          => throw new ArgumentOutOfRangeException(parameterName, priority, "A scenario cannot have this priority.")
        };

        /// <summary>
        /// Returns the given user IDs without repeats, or null when none are given.
        /// </summary>
        /// <param name="userIds">The user IDs.</param>
        /// <param name="parameterName">The name of the parameter that holds them.</param>
        internal static List<string> ToUserIds( IEnumerable<string> userIds, string parameterName )
        {
            if ( userIds is null )
                return null;

            // The server fails with a database error on an ID that is written twice.
            var ids = userIds.Distinct(StringComparer.Ordinal).ToList();

            ids.ForEach(id => RequireUserId(id, parameterName));

            return ids;
        }

        #endregion

        #region Private Methods

        private static ScenarioEditBean.PriorityEnum ToEditPriority( EssScenarioPriority priority, string parameterName ) =>
            (ScenarioEditBean.PriorityEnum)(int)ToPriority(priority, parameterName);

        private static DateTime? ToTime( long time ) => time > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(time).UtcDateTime : (DateTime?)null;

        private static string NullIfBlank( string value ) => string.IsNullOrWhiteSpace(value) ? null : value;

        private static string ToOrderBy( EssScenarioSearchOptions options )
        {
            if ( options.OrderBy is not { } orderBy )
                return null;

            var field = orderBy switch
            {
                EssScenarioOrderBy.Name            => @"name",
                EssScenarioOrderBy.Owner           => @"owner",
                EssScenarioOrderBy.Priority        => @"priority",
                EssScenarioOrderBy.DueDate         => @"dueDate",
                EssScenarioOrderBy.CreatedTime     => @"createdTime",
                EssScenarioOrderBy.State           => @"state",
                EssScenarioOrderBy.ApplicationName => @"application",
                _                                  => @"database"
            };

            return $@"{field}:{(options.Descending ? @"desc" : @"asc")}";
        }

        private static void RequireUserId( string userId, string parameterName )
        {
            if ( string.IsNullOrWhiteSpace(userId) )
                throw new ArgumentException("A user ID is required.", parameterName);
        }

        private EssScenarioChange ToChange( Dictionary<string, object> row )
        {
            static string Text( object value ) => value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);

            // A row names the cell by its dimensions, beside the base value and the value under the scenario's name.
            var members = row.Where(column => column.Key != BaseColumn && column.Key != Name).ToDictionary(column => column.Key, column => Text(column.Value));

            row.TryGetValue(BaseColumn, out var baseValue);
            row.TryGetValue(Name, out var scenarioValue);

            return new EssScenarioChange(members, Text(baseValue), Text(scenarioValue));
        }

        private async Task<IEssScenario> PerformActionAsync( string action, ScenarioActionPayload body, bool? overwrite, string failure, CancellationToken cancellationToken )
        {
            var answer = await SendAsync(api => api.ScenariosPerformActionAsync(id: Id, action: action, overwrite: overwrite == true ? true : (bool?)null, body: body, cancellationToken: cancellationToken), failure).ConfigureAwait(false);

            if ( answer is not null )
            {
                Adopt(answer, failure);
                return this;
            }

            // A refresh and a clear answer with no body, so the scenario is read again for its times.
            var readFailure = $@"read the scenario ""{Name}"" after the server did the {action}.";

            Adopt(await SendAsync(api => api.ScenariosGetAsync(id: Id, expand: @"all", cancellationToken: cancellationToken), readFailure).ConfigureAwait(false), readFailure, isFullRead: true);

            return this;
        }

        // The server leaves the use of calculated values and the number of comments out of most of its answers, so only a full
        // read replaces them.
        private void Adopt( ScenarioBean scenario, string failure, bool isFullRead = false )
        {
            _scenario = Require(scenario, failure);

            if ( isFullRead )
            {
                _useCalculatedValues = scenario.UseCalculatedValues;
                _commentCount        = scenario.CommentsCount;
            }
            else if ( scenario.UseCalculatedValues )
            {
                _useCalculatedValues = true;
            }
        }

        private static T Require<T>( T answer, string failure ) where T : class =>
            answer ?? throw new Exception($@"Unable to {failure} The server answered with no content.");

        private static void RequireWholeList( bool? hasMore, string failure )
        {
            // The request for such a list has no way to ask for the rest of it.
            if ( hasMore is true )
                throw new Exception($@"Unable to {failure} The server gave only part of the list.");
        }

        private async Task<T> SendAsync<T>( Func<ScenariosApi, Task<T>> request, string failure )
        {
            try
            {
                return await request(GetApi<ScenariosApi>()).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {failure} {e.Message}", e);
            }
        }

        private async Task SendAsync( Func<ScenariosApi, Task> request, string failure )
        {
            try
            {
                await request(GetApi<ScenariosApi>()).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to {failure} {e.Message}", e);
            }
        }

        #endregion
    }
}
