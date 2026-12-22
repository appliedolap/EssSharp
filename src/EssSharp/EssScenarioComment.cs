using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// A comment on a scenario.
    /// </summary>
    public class EssScenarioComment : EssObject, IEssScenarioComment
    {
        #region Private Data

        private readonly EssScenario _scenario;
        private CommentBean _comment;

        #endregion

        #region Constructors

        /// <summary />
        internal EssScenarioComment( CommentBean comment, EssScenario scenario ) : base(scenario?.Configuration, scenario?.Client)
        {
            _comment = comment ??
                throw new ArgumentNullException(nameof(comment), $"An API model {nameof(comment)} is required to create an {nameof(EssScenarioComment)}.");

            _scenario = scenario ??
                throw new ArgumentNullException(nameof(scenario), $"An {nameof(EssScenario)} {nameof(scenario)} is required to create an {nameof(EssScenarioComment)}.");
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => Id.ToString(CultureInfo.InvariantCulture);

        /// <inheritdoc />
        public override EssType Type => EssType.ScenarioComment;

        #endregion

        #region IEssScenarioComment Members

        /// <inheritdoc />
        public IEssScenario Scenario => _scenario;

        /// <inheritdoc />
        public long Id => _comment.Id;

        /// <inheritdoc />
        public string Message => _comment.Message;

        /// <inheritdoc />
        public string OwnerId => _comment.Owner?.Id;

        /// <inheritdoc />
        public string OwnerName => _comment.Owner?.Name;

        /// <inheritdoc />
        public DateTime Time => DateTimeOffset.FromUnixTimeMilliseconds(_comment.Time).UtcDateTime;

        /// <inheritdoc />
        public IEssScenarioComment Update( string message ) => UpdateAsync(message).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssScenarioComment> UpdateAsync( string message, CancellationToken cancellationToken = default )
        {
            if ( string.IsNullOrWhiteSpace(message) )
                throw new ArgumentException($"A message is required to update an {nameof(EssScenarioComment)}.", nameof(message));

            try
            {
                var api = GetApi<ScenariosApi>();
                await api.ScenariosUpdateCommentAsync(scenarioId: _scenario.Id, commentId: Id, body: new CommentBean(message: message), cancellationToken: cancellationToken).ConfigureAwait(false);

                // The server answers with no body and changes only the message.
                _comment = new CommentBean(links: _comment.Links, message: message, id: _comment.Id, owner: _comment.Owner, time: _comment.Time);

                return this;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update comment {Id} of the scenario ""{_scenario.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<ScenariosApi>();
                await api.ScenariosDeleteCommentAsync(scenarioId: _scenario.Id, commentId: Id, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete comment {Id} of the scenario ""{_scenario.Name}"". {e.Message}", e);
            }
        }

        #endregion
    }
}
