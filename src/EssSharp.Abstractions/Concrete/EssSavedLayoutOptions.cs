namespace EssSharp
{
    /// <summary>
    /// Describes what is saved with the grid of a saved layout, to make one or to change one. The server takes the whole of a layout, so a layout that is changed
    /// keeps nothing of what these options carry that they leave out.
    /// </summary>
    public class EssSavedLayoutOptions
    {
        /// <summary>
        /// The description of the layout.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// The grid preferences that are saved with the layout. The server keeps <see cref="EssGridPreferences.Indentation"/>, <see cref="EssGridPreferences.RowSupression"/>,
        /// <see cref="EssGridPreferences.ColumnSupression"/>, <see cref="EssGridPreferences.CellText"/>, <see cref="EssGridPreferences.ZoomIn"/>,
        /// <see cref="EssGridPreferences.Navigate"/>, <see cref="EssGridPreferences.IncludeSelection"/>, <see cref="EssGridPreferences.RepeatMemberLabels"/>,
        /// <see cref="EssGridPreferences.WithinSelectedGroup"/>, <see cref="EssGridPreferences.RemoveUnSelectedGroup"/>, <see cref="EssGridPreferences.IncludeDescriptionLabel"/>,
        /// <see cref="EssGridPreferences.MissingText"/>, <see cref="EssGridPreferences.NoAccessText"/>, <see cref="EssGridPreferences.MaxRows"/> and
        /// <see cref="EssGridPreferences.FormulaRetention"/>. It has no place for the others. When this is null, no preferences are saved with the layout.
        /// The server keeps them and does not apply them when it runs the layout (see <see cref="IEssSavedLayout.GetGrid"/>).
        /// </summary>
        public EssGridPreferences Preferences { get; set; }
    }
}
