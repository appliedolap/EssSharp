namespace EssSharp
{
    /// <summary>
    /// How much room the data of a block storage cube takes on the server.
    /// </summary>
    public class EssDatabaseSize
    {
        /// <summary />
        /// <param name="name">The application and cube, as "application.cube".</param>
        /// <param name="pageSize">The size of the page files, in bytes.</param>
        /// <param name="indexSize">The size of the index files, in bytes.</param>
        public EssDatabaseSize( string name, long pageSize, long indexSize )
        {
            Name      = name;
            PageSize  = pageSize;
            IndexSize = indexSize;

            var parts = name?.Split(new[] { '.' }, 2);

            ApplicationName = parts?.Length == 2 ? parts[0] : null;
            CubeName        = parts?.Length == 2 ? parts[1] : null;
        }

        /// <summary>
        /// The application and cube, as "application.cube".
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The name of the application.
        /// </summary>
        public string ApplicationName { get; }

        /// <summary>
        /// The name of the cube.
        /// </summary>
        public string CubeName { get; }

        /// <summary>
        /// The size of the page files, in bytes.
        /// </summary>
        public long PageSize { get; }

        /// <summary>
        /// The size of the index files, in bytes.
        /// </summary>
        public long IndexSize { get; }
    }
}
