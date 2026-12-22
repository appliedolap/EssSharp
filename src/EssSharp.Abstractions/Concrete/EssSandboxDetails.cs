namespace EssSharp
{
    /// <summary>
    /// How many members a cube's sandbox dimension has, and how many of them are free.
    /// </summary>
    public class EssSandboxDetails
    {
        /// <summary />
        /// <param name="total">The number of sandbox members.</param>
        /// <param name="available">The number of sandbox members that are free.</param>
        /// <param name="assigned">The number of sandbox members that are in use.</param>
        public EssSandboxDetails( int total, int available, int assigned )
        {
            Total     = total;
            Available = available;
            Assigned  = assigned;
        }

        /// <summary>
        /// The number of sandbox members, which is zero for a cube without a sandbox dimension.
        /// </summary>
        public int Total { get; }

        /// <summary>
        /// The number of sandbox members that are free.
        /// </summary>
        public int Available { get; }

        /// <summary>
        /// The number of sandbox members that are in use.
        /// </summary>
        public int Assigned { get; }
    }
}
