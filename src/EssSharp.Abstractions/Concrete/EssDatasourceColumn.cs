namespace EssSharp
{
    /// <summary>
    /// Defines the type of a column of an <see cref="IEssDatasource"/>.
    /// </summary>
    public enum EssDatasourceColumnType
    {
        /// <summary>
        /// A type that is none of the others, which the server cannot be given.
        /// </summary>
        UNKNOWN = 0,

        /// <summary>
        /// Enum STRING for value: STRING
        /// </summary>
        STRING = 1,

        /// <summary>
        /// Enum DOUBLE for value: DOUBLE
        /// </summary>
        DOUBLE = 2,

        /// <summary>
        /// Enum DATE for value: DATE
        /// </summary>
        DATE = 3,

        /// <summary>
        /// Enum TIMESTAMP for value: TIMESTAMP
        /// </summary>
        TIMESTAMP = 4,

        /// <summary>
        /// Enum LONG for value: LONG
        /// </summary>
        LONG = 5
    }

    /// <summary>
    /// Describes a column of an <see cref="IEssDatasource"/>.
    /// </summary>
    public class EssDatasourceColumn
    {
        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceColumn"/> class.
        /// </summary>
        public EssDatasourceColumn() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceColumn"/> class.
        /// </summary>
        /// <param name="name">The name of the column.</param>
        /// <param name="type">The type of the values of the column.</param>
        /// <param name="index">(optional) The position of the column in the source, from 1, or -1 for none.</param>
        /// <param name="format">(optional) The format of the values of the column, such as <c>yyyy-MM-dd</c> for a date.</param>
        public EssDatasourceColumn( string name, EssDatasourceColumnType type = EssDatasourceColumnType.STRING, int index = -1, string format = null )
        {
            Name   = name;
            Type   = type;
            Index  = index;
            Format = format;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the name of the column.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the type of the values of the column.
        /// </summary>
        public EssDatasourceColumnType Type { get; set; } = EssDatasourceColumnType.STRING;

        /// <summary>
        /// Gets or sets the position of the column in the source, from 1. A column that is made without one has -1, which the library sends and the server keeps.
        /// </summary>
        public int Index { get; set; } = -1;

        /// <summary>
        /// Gets or sets the format of the values of the column, such as <c>yyyy-MM-dd</c> for a date.
        /// </summary>
        public string Format { get; set; }

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        public override string ToString() => $@"{nameof(EssDatasourceColumn)} {{ Name = {Name}, Type = {Type}, Index = {Index} }}";

        #endregion
    }
}
