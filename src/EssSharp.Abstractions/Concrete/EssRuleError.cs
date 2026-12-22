namespace EssSharp
{
    /// <summary>
    /// One thing the server found wrong with a rules file it was asked to verify.
    /// </summary>
    public class EssRuleError
    {
        /// <summary />
        public EssRuleError( string field, string error )
        {
            Field = field;
            Error = error;
        }

        /// <summary>
        /// The number of the field the error is about, counting from 1, or 0 for the rules file as a whole. It is null when the server does
        /// not say.
        /// </summary>
        public string Field { get; }

        /// <summary>
        /// What is wrong, as the server says it.
        /// </summary>
        public string Error { get; }

        /// <summary />
        public override string ToString() => Field is null ? Error : $@"Field {Field}: {Error}";
    }
}
