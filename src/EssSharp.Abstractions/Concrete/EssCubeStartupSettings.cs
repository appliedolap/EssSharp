namespace EssSharp
{
    /// <summary>
    /// How a block storage cube is started.
    /// </summary>
    public class EssCubeStartupSettings
    {
        /// <summary />
        /// <param name="allowUsersToStartCube">Whether users are allowed to start the cube.</param>
        /// <param name="startCubeWhenApplicationStarts">Whether the cube starts when its application starts.</param>
        public EssCubeStartupSettings( bool allowUsersToStartCube, bool startCubeWhenApplicationStarts )
        {
            AllowUsersToStartCube          = allowUsersToStartCube;
            StartCubeWhenApplicationStarts = startCubeWhenApplicationStarts;
        }

        /// <summary>
        /// Whether users are allowed to start the cube.
        /// </summary>
        public bool AllowUsersToStartCube { get; }

        /// <summary>
        /// Whether the cube starts when its application starts.
        /// </summary>
        public bool StartCubeWhenApplicationStarts { get; }

        /// <inheritdoc />
        public override string ToString() =>
            $"{nameof(EssCubeStartupSettings)} {{ {nameof(AllowUsersToStartCube)} = {AllowUsersToStartCube}, {nameof(StartCubeWhenApplicationStarts)} = {StartCubeWhenApplicationStarts} }}";
    }
}
