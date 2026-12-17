namespace EssSharp
{
    /// <summary>
    /// A dimension of an aggregate storage cube, as the cube's storage statistics describe it.
    /// </summary>
    public class EssCubeStatisticsDimension
    {
        /// <summary />
        /// <param name="name">The name of the dimension.</param>
        /// <param name="levels">The number of levels of the dimension, as the server writes it.</param>
        /// <param name="bits">The number of bits that the dimension takes in the cube's keys.</param>
        public EssCubeStatisticsDimension( string name, string levels, double bits )
        {
            Name   = name;
            Levels = levels;
            Bits   = bits;
        }

        /// <summary>
        /// The name of the dimension.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The number of levels of the dimension, as the server writes it.
        /// </summary>
        public string Levels { get; }

        /// <summary>
        /// The number of bits that the dimension takes in the cube's keys.
        /// </summary>
        public double Bits { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeStatisticsDimension)} {{ {nameof(Name)} = {Name}, {nameof(Levels)} = {Levels}, {nameof(Bits)} = {Bits} }}";
    }
}
