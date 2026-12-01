using System;

namespace EssSharp
{
    /// <summary>
    /// An outline edit that the backend refused in part. The edits the backend made before it refused one may have been made and
    /// saved, so <see cref="Result"/> says what was done.
    /// </summary>
    public class EssOutlineEditException : Exception
    {
        /// <summary />
        /// <param name="message">What went wrong.</param>
        /// <param name="result">What the backend reported of the edit: its entries, and how many members it added and deleted.</param>
        /// <param name="innerException">(optional) The exception that caused this one.</param>
        public EssOutlineEditException( string message, EssOutlineEditResult result, Exception innerException = null ) : base(message, innerException)
        {
            Result = result ?? new EssOutlineEditResult();
        }

        /// <summary>
        /// What the backend reported of the edit: its entries, and how many members it added and deleted.
        /// </summary>
        public EssOutlineEditResult Result { get; }
    }
}
