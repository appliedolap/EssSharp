namespace EssSharp
{
    /// <summary>
    /// Describes a parameter of the query of an <see cref="IEssDatasource"/>.
    /// </summary>
    public class EssDatasourceQueryParameter
    {
        #region Constructors

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceQueryParameter"/> class.
        /// </summary>
        public EssDatasourceQueryParameter() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="EssDatasourceQueryParameter"/> class.
        /// </summary>
        /// <param name="name">The name of the parameter.</param>
        /// <param name="type">The type of the values of the parameter.</param>
        /// <param name="defaultValue">(optional) The value that the query takes when it is given none.</param>
        /// <param name="required">(optional) True if the query cannot be run without a value.</param>
        /// <param name="index">(optional) The position of the parameter, which the server keeps as it is given and does not check.</param>
        /// <param name="subVariableName">(optional) The name of the substitution variable that the parameter takes its value from.</param>
        public EssDatasourceQueryParameter( string name, EssDatasourceColumnType type = EssDatasourceColumnType.STRING, string defaultValue = null, bool required = false, int index = 0, string subVariableName = null )
        {
            Name            = name;
            Type            = type;
            DefaultValue    = defaultValue;
            Required        = required;
            Index           = index;
            SubVariableName = subVariableName;
            UseSubVariable  = !string.IsNullOrEmpty(subVariableName);
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the name of the parameter.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the type of the values of the parameter.
        /// </summary>
        public EssDatasourceColumnType Type { get; set; } = EssDatasourceColumnType.STRING;

        /// <summary>
        /// Gets or sets the value that the query takes when it is given none.
        /// </summary>
        public string DefaultValue { get; set; }

        /// <summary>
        /// Gets or sets whether the query cannot be run without a value.
        /// </summary>
        public bool Required { get; set; }

        /// <summary>
        /// Gets or sets the position of the parameter, which the server keeps as it is given and does not check.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// Gets or sets whether the parameter takes its value from a substitution variable.
        /// </summary>
        public bool UseSubVariable { get; set; }

        /// <summary>
        /// Gets or sets the name of the substitution variable that the parameter takes its value from.
        /// </summary>
        public string SubVariableName { get; set; }

        #endregion

        #region System.Object Overrides

        /// <inheritdoc />
        public override string ToString() => $@"{nameof(EssDatasourceQueryParameter)} {{ Name = {Name}, Type = {Type}, DefaultValue = {DefaultValue} }}";

        #endregion
    }
}
