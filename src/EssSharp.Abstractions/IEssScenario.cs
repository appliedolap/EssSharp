using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A scenario of a scenario-enabled cube: a private work area in which to change values without changing the cube's base
    /// data, with a workflow that approves the changes and writes them to the base data.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A scenario holds its values in one member of the cube's Sandbox dimension, <see cref="SandboxName"/>. Its users write
    /// there, with that member in their grids.
    /// </para>
    /// <para>
    /// The properties are those of the last time the scenario was read or changed through this object. Get the scenario again
    /// from the server to see what others have done since.
    /// </para>
    /// </remarks>
    public interface IEssScenario : IEssObject
    {
        #region Properties

        /// <summary>
        /// The server that holds this scenario.
        /// </summary>
        public IEssServer Server { get; }

        /// <summary />
        public long Id { get; }

        /// <summary>
        /// The description, or null when the scenario has none.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// The ID of the user who owns the scenario.
        /// </summary>
        public string Owner { get; }

        /// <summary />
        public EssScenarioPriority Priority { get; }

        /// <summary>
        /// Where the scenario is in its workflow.
        /// </summary>
        public EssScenarioState State { get; }

        /// <summary>
        /// The due date, in UTC.
        /// </summary>
        public DateTime DueDate { get; }

        /// <summary>
        /// When the scenario was created, in UTC.
        /// </summary>
        public DateTime CreatedTime { get; }

        /// <summary>
        /// When the scenario was last submitted, in UTC, or null when it never was.
        /// </summary>
        public DateTime? SubmittedTime { get; }

        /// <summary>
        /// When the scenario was last applied, in UTC, or null when it never was.
        /// </summary>
        public DateTime? AppliedTime { get; }

        /// <summary>
        /// When the scenario was last refreshed, in UTC, or null when it never was.
        /// </summary>
        public DateTime? RefreshedTime { get; }

        /// <summary>
        /// The name of the application of the scenario's cube.
        /// </summary>
        public string ApplicationName { get; }

        /// <summary>
        /// The name of the scenario's cube.
        /// </summary>
        public string CubeName { get; }

        /// <summary>
        /// The member of the cube's Sandbox dimension that holds the scenario's values.
        /// </summary>
        public string SandboxName { get; }

        /// <summary>
        /// Whether the scenario was past its due date.
        /// </summary>
        public bool IsOverdue { get; }

        /// <summary>
        /// Whether the scenario's scripts work on calculated values. It is null for a scenario that was listed, since the
        /// server leaves it out of a list. A scenario got by its ID, created or copied from one that has it, has a value.
        /// </summary>
        public bool? UseCalculatedValues { get; }

        /// <summary>
        /// The number of comments when the scenario was listed or got by its ID, or null when it was not read either way.
        /// Comments added since are not counted.
        /// </summary>
        public int? CommentCount { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Changes the description, due date, priority or owner. Only what is given is changed. The name cannot be changed.
        /// </summary>
        /// <param name="options">What to change.</param>
        /// <returns>This scenario, as changed.</returns>
        /// <remarks>The server allows this in any state, and refuses a due date in the past.</remarks>
        public IEssScenario Update( EssScenarioUpdateOptions options );

        /// <summary>
        /// Asynchronously changes the description, due date, priority or owner. Only what is given is changed. The name cannot
        /// be changed.
        /// </summary>
        /// <param name="options">What to change.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario, as changed.</returns>
        /// <remarks>The server allows this in any state, and refuses a due date in the past.</remarks>
        public Task<IEssScenario> UpdateAsync( EssScenarioUpdateOptions options, CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the approvers, the participants or both in one request. A list that is null is kept as it is, and an empty
        /// list removes them all.
        /// </summary>
        /// <param name="approverIds">The IDs of all the approvers the scenario is to have, or null to keep them.</param>
        /// <param name="participantIds">The IDs of all the participants the scenario is to have, or null to keep them.</param>
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. It is a full update of the
        /// scenario, so the scenario is read first and sent back with the new lists. It is not atomic: a change made to the
        /// scenario between the read and the update is undone. The due date is sent back too, so the server may refuse this for
        /// an overdue scenario; move its due date with <see cref="Update"/> first.
        /// </remarks>
        public IEssScenario ReplaceApproversAndParticipants( IEnumerable<string> approverIds = null, IEnumerable<string> participantIds = null );

        /// <summary>
        /// Asynchronously replaces the approvers, the participants or both in one request. A list that is null is kept as it is,
        /// and an empty list removes them all.
        /// </summary>
        /// <param name="approverIds">The IDs of all the approvers the scenario is to have, or null to keep them.</param>
        /// <param name="participantIds">The IDs of all the participants the scenario is to have, or null to keep them.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. It is a full update of the
        /// scenario, so the scenario is read first and sent back with the new lists. It is not atomic: a change made to the
        /// scenario between the read and the update is undone. The due date is sent back too, so the server may refuse this for
        /// an overdue scenario; move its due date with <see cref="UpdateAsync"/> first.
        /// </remarks>
        public Task<IEssScenario> ReplaceApproversAndParticipantsAsync( IEnumerable<string> approverIds = null, IEnumerable<string> participantIds = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the scenario, which frees its sandbox member.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the scenario, which frees its sandbox member.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Submits the scenario for approval.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// Only the owner or an administrator may submit. A submitted scenario keeps its approvers and participants, and the
        /// server then refuses the values a participant enters, though it still takes those of an administrator who owns the
        /// scenario. Submit only a scenario that has approvers: the server offers no way to approve or apply a submitted
        /// scenario that has none.
        /// </remarks>
        public IEssScenario Submit( string comment = null );

        /// <summary>
        /// Asynchronously submits the scenario for approval.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// Only the owner or an administrator may submit. A submitted scenario keeps its approvers and participants, and the
        /// server then refuses the values a participant enters, though it still takes those of an administrator who owns the
        /// scenario. Submit only a scenario that has approvers: the server offers no way to approve or apply a submitted
        /// scenario that has none.
        /// </remarks>
        public Task<IEssScenario> SubmitAsync( string comment = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Approves a submitted scenario as one of its approvers. It becomes <see cref="EssScenarioState.Approved"/> when every
        /// approver has approved it.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <returns>This scenario.</returns>
        public IEssScenario Approve( string comment = null );

        /// <summary>
        /// Asynchronously approves a submitted scenario as one of its approvers. It becomes
        /// <see cref="EssScenarioState.Approved"/> when every approver has approved it.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        public Task<IEssScenario> ApproveAsync( string comment = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Rejects a submitted scenario as one of its approvers. A rejected scenario can be submitted again.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <returns>This scenario.</returns>
        public IEssScenario Reject( string comment = null );

        /// <summary>
        /// Asynchronously rejects a submitted scenario as one of its approvers. A rejected scenario can be submitted again.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        public Task<IEssScenario> RejectAsync( string comment = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Writes the scenario's values to the base data.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// A scenario that has approvers has to be <see cref="EssScenarioState.Approved"/>. A scenario without approvers is
        /// applied while it is <see cref="EssScenarioState.New"/>. When the apply script fails, the scenario keeps its state.
        /// </remarks>
        public IEssScenario Apply( string comment = null );

        /// <summary>
        /// Asynchronously writes the scenario's values to the base data.
        /// </summary>
        /// <param name="comment">A comment to add to the scenario.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        /// <remarks>
        /// A scenario that has approvers has to be <see cref="EssScenarioState.Approved"/>. A scenario without approvers is
        /// applied while it is <see cref="EssScenarioState.New"/>. When the apply script fails, the scenario keeps its state.
        /// </remarks>
        public Task<IEssScenario> ApplyAsync( string comment = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs the scenario's refresh script, which brings the base data into the scenario.
        /// </summary>
        /// <param name="overwrite">Whether the base value replaces a value the scenario has changed. When false, the scenario keeps its changes.</param>
        /// <returns>This scenario.</returns>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public IEssScenario RefreshData( bool overwrite = false );

        /// <summary>
        /// Asynchronously runs the scenario's refresh script, which brings the base data into the scenario.
        /// </summary>
        /// <param name="overwrite">Whether the base value replaces a value the scenario has changed. When false, the scenario keeps its changes.</param>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public Task<IEssScenario> RefreshDataAsync( bool overwrite = false, CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs the scenario's clear script, which removes the scenario's own values, so that its cells show the base data.
        /// </summary>
        /// <returns>This scenario.</returns>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public IEssScenario ClearData();

        /// <summary>
        /// Asynchronously runs the scenario's clear script, which removes the scenario's own values, so that its cells show the
        /// base data.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>This scenario.</returns>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public Task<IEssScenario> ClearDataAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Creates a new scenario from this one.
        /// </summary>
        /// <param name="name">The name of the copy.</param>
        /// <param name="options">What the copy takes along. When null, it takes no comments, data, approvers or participants.</param>
        /// <returns>The copy, which is <see cref="EssScenarioState.New"/>, has its own sandbox member and gets a due date of its own from the server.</returns>
        public IEssScenario Copy( string name, EssScenarioCopyOptions options = null );

        /// <summary>
        /// Asynchronously creates a new scenario from this one.
        /// </summary>
        /// <param name="name">The name of the copy.</param>
        /// <param name="options">What the copy takes along. When null, it takes no comments, data, approvers or participants.</param>
        /// <param name="cancellationToken" />
        /// <returns>The copy, which is <see cref="EssScenarioState.New"/>, has its own sandbox member and gets a due date of its own from the server.</returns>
        public Task<IEssScenario> CopyAsync( string name, EssScenarioCopyOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the cells in which the scenario differs from the base data.
        /// </summary>
        /// <exception cref="InvalidOperationException">The scenario is called "Base", so the server's answer cannot tell its values from the base values.</exception>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        /// <remarks>
        /// The server names the parts of each row after the dimensions, "Base" and the scenario. A scenario that has the name of
        /// a dimension therefore loses that dimension's member from every row.
        /// </remarks>
        public List<EssScenarioChange> GetChanges();

        /// <summary>
        /// Asynchronously returns the cells in which the scenario differs from the base data.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="InvalidOperationException">The scenario is called "Base", so the server's answer cannot tell its values from the base values.</exception>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        /// <remarks>
        /// The server names the parts of each row after the dimensions, "Base" and the scenario. A scenario that has the name of
        /// a dimension therefore loses that dimension's member from every row.
        /// </remarks>
        public Task<List<EssScenarioChange>> GetChangesAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the approvers of the scenario.
        /// </summary>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public List<EssScenarioApprover> GetApprovers();

        /// <summary>
        /// Asynchronously returns the approvers of the scenario.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public Task<List<EssScenarioApprover>> GetApproversAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Adds an approver.
        /// </summary>
        /// <param name="userId">The ID of a user who has access to the cube.</param>
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. Write the ID as the user has
        /// it: an ID that differs in case from one that is listed adds the same user a second time.
        /// </remarks>
        public void AddApprover( string userId );

        /// <summary>
        /// Asynchronously adds an approver.
        /// </summary>
        /// <param name="userId">The ID of a user who has access to the cube.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. Write the ID as the user has
        /// it: an ID that differs in case from one that is listed adds the same user a second time.
        /// </remarks>
        public Task AddApproverAsync( string userId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Removes an approver.
        /// </summary>
        /// <param name="userId">The approver's ID, in the case in which it is listed.</param>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public void RemoveApprover( string userId );

        /// <summary>
        /// Asynchronously removes an approver.
        /// </summary>
        /// <param name="userId">The approver's ID, in the case in which it is listed.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public Task RemoveApproverAsync( string userId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the participants of the scenario.
        /// </summary>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public List<EssScenarioParticipant> GetParticipants();

        /// <summary>
        /// Asynchronously returns the participants of the scenario.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public Task<List<EssScenarioParticipant>> GetParticipantsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Adds a participant.
        /// </summary>
        /// <param name="userId">The ID of a user who has access to the cube.</param>
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. Write the ID as the user has
        /// it: an ID that differs in case from one that is listed adds the same user a second time.
        /// </remarks>
        public void AddParticipant( string userId );

        /// <summary>
        /// Asynchronously adds a participant.
        /// </summary>
        /// <param name="userId">The ID of a user who has access to the cube.</param>
        /// <param name="cancellationToken" />
        /// <remarks>
        /// The server allows this only while the scenario is <see cref="EssScenarioState.New"/>. Write the ID as the user has
        /// it: an ID that differs in case from one that is listed adds the same user a second time.
        /// </remarks>
        public Task AddParticipantAsync( string userId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Removes a participant.
        /// </summary>
        /// <param name="userId">The participant's ID, in the case in which it is listed.</param>
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public void RemoveParticipant( string userId );

        /// <summary>
        /// Asynchronously removes a participant.
        /// </summary>
        /// <param name="userId">The participant's ID, in the case in which it is listed.</param>
        /// <param name="cancellationToken" />
        /// <remarks>The server allows this only while the scenario is <see cref="EssScenarioState.New"/>.</remarks>
        public Task RemoveParticipantAsync( string userId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the comments on the scenario.
        /// </summary>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public List<IEssScenarioComment> GetComments();

        /// <summary>
        /// Asynchronously returns the comments on the scenario.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public Task<List<IEssScenarioComment>> GetCommentsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns one comment of the scenario.
        /// </summary>
        /// <param name="commentId">The ID of the comment.</param>
        public IEssScenarioComment GetComment( long commentId );

        /// <summary>
        /// Asynchronously returns one comment of the scenario.
        /// </summary>
        /// <param name="commentId">The ID of the comment.</param>
        /// <param name="cancellationToken" />
        public Task<IEssScenarioComment> GetCommentAsync( long commentId, CancellationToken cancellationToken = default );

        /// <summary>
        /// Adds a comment.
        /// </summary>
        /// <param name="message">The text of the comment.</param>
        public IEssScenarioComment AddComment( string message );

        /// <summary>
        /// Asynchronously adds a comment.
        /// </summary>
        /// <param name="message">The text of the comment.</param>
        /// <param name="cancellationToken" />
        public Task<IEssScenarioComment> AddCommentAsync( string message, CancellationToken cancellationToken = default );

        /// <summary>
        /// Returns the refresh, clear and apply scripts of the scenario. The server writes them when it creates the scenario.
        /// </summary>
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public List<EssScenarioScript> GetScripts();

        /// <summary>
        /// Asynchronously returns the refresh, clear and apply scripts of the scenario. The server writes them when it creates
        /// the scenario.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The request failed, or the server gave only part of the list.</exception>
        public Task<List<EssScenarioScript>> GetScriptsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces one of the scripts of the scenario.
        /// </summary>
        /// <param name="type">Which script to replace.</param>
        /// <param name="content">The new text of the script. The server does not check it until the script runs.</param>
        public void UpdateScript( EssScenarioScriptType type, string content );

        /// <summary>
        /// Asynchronously replaces one of the scripts of the scenario.
        /// </summary>
        /// <param name="type">Which script to replace.</param>
        /// <param name="content">The new text of the script. The server does not check it until the script runs.</param>
        /// <param name="cancellationToken" />
        public Task UpdateScriptAsync( EssScenarioScriptType type, string content, CancellationToken cancellationToken = default );

        #endregion
    }
}
