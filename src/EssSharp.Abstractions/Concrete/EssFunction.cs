namespace EssSharp
{
    /// <summary>
    /// A function of the calculation language or of MDX, as the server describes it.
    /// </summary>
    public class EssFunction
    {
        /// <summary />
        /// <param name="group">The group the server lists the function in.</param>
        /// <param name="name">The name of the function.</param>
        /// <param name="syntax">How the function is written.</param>
        /// <param name="comment">What the function does.</param>
        public EssFunction( string group, string name, string syntax, string comment )
        {
            Group   = group;
            Name    = name;
            Syntax  = syntax;
            Comment = comment;
        }

        /// <summary>
        /// What the function does.
        /// </summary>
        public string Comment { get; }

        /// <summary>
        /// The group the server lists the function in, such as <c>Boolean</c> or <c>Member</c>.
        /// </summary>
        public string Group { get; }

        /// <summary>
        /// The name of the function, such as <c>@ISANCEST</c> or <c>Ancestor</c>.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// How the function is written, such as <c>@ISANCEST(mbrName)</c>.
        /// </summary>
        public string Syntax { get; }

        /// <inheritdoc />
        public override string ToString() => $"{nameof(EssFunction)} {{ {nameof(Group)} = {Group}, {nameof(Name)} = {Name} }}";
    }
}
