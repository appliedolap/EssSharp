using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A comment on a scenario. A comment given with a submission, an approval, a rejection or an apply is one of these too.
    /// </summary>
    public interface IEssScenarioComment : IEssObject
    {
        /// <summary>
        /// The scenario the comment is on.
        /// </summary>
        public IEssScenario Scenario { get; }

        /// <summary />
        public long Id { get; }

        /// <summary>
        /// The text of the comment.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// The ID of the user who wrote the comment.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// The display name of the user who wrote the comment.
        /// </summary>
        public string OwnerName { get; }

        /// <summary>
        /// When the comment was written, in UTC.
        /// </summary>
        public DateTime Time { get; }

        /// <summary>
        /// Replaces the text of the comment. Its author and time stay as they are.
        /// </summary>
        /// <param name="message">The new text.</param>
        /// <returns>This comment, with the new text.</returns>
        public IEssScenarioComment Update( string message );

        /// <summary>
        /// Asynchronously replaces the text of the comment. Its author and time stay as they are.
        /// </summary>
        /// <param name="message">The new text.</param>
        /// <param name="cancellationToken" />
        /// <returns>This comment, with the new text.</returns>
        public Task<IEssScenarioComment> UpdateAsync( string message, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the comment.
        /// </summary>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the comment.
        /// </summary>
        /// <param name="cancellationToken" />
        public Task DeleteAsync( CancellationToken cancellationToken = default );
    }
}
