using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EssSharp.Api;
using EssSharp.Model;

namespace EssSharp
{
    /// <summary>
    /// Represents a grid layout that is saved in a cube.
    /// </summary>
    public class EssSavedLayout : EssObject, IEssSavedLayout
    {
        #region Private Data

        private readonly EssCube _cube;
        private          Layout  _layout;

        #endregion

        #region Constructors

        /// <summary />
        internal EssSavedLayout( Layout layout, EssCube cube ) : base(cube?.Configuration, cube?.Client)
        {
            _layout = layout ??
                throw new ArgumentNullException(nameof(layout), $"An API model {nameof(layout)} is required to create an {nameof(EssSavedLayout)}.");

            _cube = cube ??
                throw new ArgumentNullException(nameof(cube), $"A {nameof(cube)} is required to create an {nameof(EssSavedLayout)}.");
        }

        /// <summary>
        /// Creates a layout from an entry of the list of the layouts of a cube, which gives the name, the user and whether the layout is a default, and not the description, the
        /// grid or the preferences.
        /// </summary>
        internal EssSavedLayout( LayoutMetadata listed, EssCube cube ) : this(ToLayout(listed), cube)
        {
        }

        #endregion

        #region IEssObject Members

        /// <inheritdoc />
        public override string Name => _layout.Header?.Name;

        /// <inheritdoc />
        public override EssType Type => EssType.SavedLayout;

        #endregion

        #region IEssSavedLayout Properties

        /// <inheritdoc />
        public IEssCube Cube => _cube;

        /// <inheritdoc />
        public string User => _layout.Header?.User;

        /// <inheritdoc />
        public string Description => _layout.Spec?.Description;

        /// <inheritdoc />
        public bool IsUserDefault => _layout.Header?.UserDefault ?? false;

        /// <inheritdoc />
        public bool IsCubeDefault => _layout.Header?.DatabaseDefault ?? false;

        /// <inheritdoc />
        public string Alias => _layout.Spec?.Grid?.Alias;

        /// <inheritdoc />
        public List<EssSavedLayoutDimension> Dimensions => _layout.Spec?.Grid?.Dimensions?
            .Where(dimension => dimension is not null)
            .Select(ToEssSavedLayoutDimension)
            .ToList();

        /// <inheritdoc />
        public EssGridLayoutData Data => _layout.Spec?.Grid?.Data is { } data ? new EssGridLayoutData
        {
            Values      = Copy(data.Values),
            Types       = Copy(data.Types),
            Texts       = Copy(data.Texts),
            DataFormats = Copy(data.DataFormats),
            Statuses    = Copy(data.Statuses),
            Filters     = Copy(data.Filters),
            EnumIds     = Copy(data.EnumIds)
        } : null;

        /// <inheritdoc />
        public EssGridPreferences Preferences => ToEssGridPreferences(_layout.Spec?.Preferences);

        #endregion

        #region IEssSavedLayout Methods

        /// <inheritdoc />
        public void GetDetails() => GetDetailsAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task GetDetailsAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                _layout = await _cube.GetSavedLayoutModelAsync(Name, OwnerArgument, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to get the details of saved layout ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Update( IEssGrid grid, EssSavedLayoutOptions options = null ) => UpdateAsync(grid, options).GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task UpdateAsync( IEssGrid grid, EssSavedLayoutOptions options = null, CancellationToken cancellationToken = default )
        {
            if ( grid is null )
                throw new ArgumentNullException(nameof(grid), "A grid is required to update a saved layout.");

            ValidateCells(grid);

            try
            {
                var api  = GetApi<LayoutsApi>();
                var spec = await ToSpecAsync(grid, options, _cube, cancellationToken).ConfigureAwait(false);

                // The server needs the header, and keeps the name of the layout and its user whatever the header says.
                if ( await api.LayoutsEditLayoutAsync(_cube.Application.Name, _cube.Name, Name, OwnerArgument, new Layout(new LayoutHeader(name: Name), spec), 0, cancellationToken).ConfigureAwait(false) is not { } saved )
                    throw new Exception("Received an empty or invalid response.");

                // What the answer leaves out is what the layout has: the name and the user do not change, and the grid is the one that was given, which replaces all of it. The server clears the
                // marks of a layout that it changes, so a header that is made here has none.
                saved.Header      ??= new LayoutHeader();
                saved.Header.Name   = string.IsNullOrEmpty(saved.Header.Name) ? Name : saved.Header.Name;
                saved.Header.User   = string.IsNullOrEmpty(saved.Header.User) ? User : saved.Header.User;
                saved.Spec        ??= spec;

                _layout = saved;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to update saved layout ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void Delete() => DeleteAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task DeleteAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<LayoutsApi>();

                await api.LayoutsDeleteLayoutAsync(_cube.Application.Name, _cube.Name, Name, OwnerArgument, 0, cancellationToken).ConfigureAwait(false);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to delete saved layout ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        /// <inheritdoc />
        public void MarkAsUserDefault() => MarkAsUserDefaultAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task MarkAsUserDefaultAsync( CancellationToken cancellationToken = default ) => MarkDefaultAsync(userDefault: true, cubeDefault: false, cancellationToken);

        /// <inheritdoc />
        public void MarkAsCubeDefault() => MarkAsCubeDefaultAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public Task MarkAsCubeDefaultAsync( CancellationToken cancellationToken = default ) => MarkDefaultAsync(userDefault: false, cubeDefault: true, cancellationToken);

        /// <inheritdoc />
        public IEssGrid GetGrid() => GetGridAsync().GetAwaiter().GetResult();

        /// <inheritdoc />
        public async Task<IEssGrid> GetGridAsync( CancellationToken cancellationToken = default )
        {
            try
            {
                var api = GetApi<GridApi>();

                if ( await api.GridExecuteLayoutAsync(_cube.Application.Name, _cube.Name, Name, OwnerArgument, 0, cancellationToken).ConfigureAwait(false) is not { } grid )
                    throw new Exception("Received an empty or invalid response.");

                return new EssGrid(grid, _cube);
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to run saved layout ""{Name}"" of cube ""{_cube.Name}"". {e.Message}", e);
            }
        }

        #endregion

        #region Internal Methods

        /// <summary>
        /// Checks that a grid has cells that the server can run a layout from.
        /// </summary>
        /// <param name="grid">The grid to save a layout from.</param>
        /// <exception cref="ArgumentException">The grid has no cells, or cells that are not in whole rows of its columns.</exception>
        internal static void ValidateCells( IEssGrid grid )
        {
            // The server saves a layout that has no cells, or whose last row of cells is not as wide as the others, but cannot run it, and answers with an error that has no reason.
            if ( grid.Slice is not { Rows: > 0, Columns: > 0 } slice || slice.Data?.Ranges?.FirstOrDefault() is not { Values: { Count: > 0 } values } )
                throw new ArgumentException("The grid has no cells, which the server cannot run a layout from.", nameof(grid));

            if ( values.Count % slice.Columns != 0 )
                throw new ArgumentException($"The cells of the grid are not in whole rows of its {slice.Columns} columns, which the server cannot run a layout from.", nameof(grid));
        }

        /// <summary>
        /// Gives the details of a layout to save from a grid that <see cref="ValidateCells"/> has passed: the grid's alias, its dimensions and its cells, with what else to save.
        /// </summary>
        /// <param name="grid">The grid to save the layout from.</param>
        /// <param name="options">What else to save with it, or null for nothing else.</param>
        /// <param name="cube">The cube that the layout is saved in.</param>
        /// <param name="cancellationToken" />
        internal static async Task<LayoutSpec> ToSpecAsync( IEssGrid grid, EssSavedLayoutOptions options, EssCube cube, CancellationToken cancellationToken )
        {
            // The labels that mark a missing or a no-access value are those of the preferences that an operation on the grid would use.
            var preferences = grid.Preferences ?? await cube.Application.Server.GetDefaultGridPreferencesAsync(cancellationToken).ConfigureAwait(false);
            var columns     = grid.Slice.Columns;
            var range       = grid.Slice.Data.Ranges[0];

            var (values, types) = ToTypedCells(range, columns, preferences);

            return new LayoutSpec(
                description: options?.Description,
                grid:        new LayoutGrid(alias: grid.Alias, dimensions: ToLayoutDimensions(grid.Dimensions), data: ToLayoutData(range, values, types, columns)),
                preferences: ToModel(options?.Preferences));
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Gives the user to ask the server for the layout of: the user whose layout it is, which the server takes for the user who asks as well as for another.
        /// </summary>
        private string OwnerArgument => string.IsNullOrWhiteSpace(User) ? null : User;

        /// <summary>
        /// Marks the layout as the default of its user or of the cube.
        /// </summary>
        private async Task MarkDefaultAsync( bool userDefault, bool cubeDefault, CancellationToken cancellationToken )
        {
            // The request has no user: the server marks the layout of the user who asks, so for another user's layout it would mark the layout of the same name of the user who asks.
            if ( _cube.Configuration?.Username is { Length: > 0 } caller && OwnerArgument is { } owner && !string.Equals(caller, owner, StringComparison.OrdinalIgnoreCase) )
                throw new InvalidOperationException($@"Saved layout ""{Name}"" of cube ""{_cube.Name}"" is the layout of user ""{User}"", and the server marks only the layouts of the user who asks, who is ""{caller}"".");

            try
            {
                var api = GetApi<LayoutsApi>();

                if ( await api.LayoutsMarkDefaultLayoutAsync(_cube.Application.Name, _cube.Name, Name, new DefaultLayoutBean(userDefault, cubeDefault), 0, cancellationToken).ConfigureAwait(false) is not { } saved )
                    throw new Exception("Received an empty or invalid response.");

                // What the answer leaves out is what the layout has, and the mark that was asked for.
                saved.Header ??= new LayoutHeader(user: User, userDefault: IsUserDefault || userDefault, databaseDefault: IsCubeDefault || cubeDefault);

                saved.Header.Name = string.IsNullOrEmpty(saved.Header.Name) ? Name : saved.Header.Name;
                saved.Header.User = string.IsNullOrEmpty(saved.Header.User) ? User : saved.Header.User;
                saved.Spec      ??= _layout.Spec;

                _layout = saved;
            }
            catch ( OperationCanceledException ) { throw; }
            catch ( Exception e )
            {
                throw new Exception($@"Unable to mark saved layout ""{Name}"" of cube ""{_cube.Name}"" as the default layout of {( userDefault ? "its user" : "the cube" )}. {e.Message}", e);
            }
        }

        /// <summary>
        /// Gives the model of a layout for an entry of the list of the layouts of a cube, which has no description, grid or preferences.
        /// </summary>
        private static Layout ToLayout( LayoutMetadata listed )
        {
            if ( listed is null )
                throw new ArgumentNullException(nameof(listed), $"An API model {nameof(listed)} is required to create an {nameof(EssSavedLayout)}.");

            return new Layout(new LayoutHeader(name: listed.Name, user: listed.User, databaseDefault: listed.DbDefault, userDefault: listed.UserDefault));
        }

        /// <summary>
        /// Gives the values and the types to save the cells of a grid with. The server reads each cell of a layout as the type that the layout gives it, and works none out from the values: it
        /// leaves out a member in a cell typed as blank, and a row without types, and cannot run a layout that has no types at all, or a null value. So a cell that the grid gives no type, or
        /// types as blank or as a member, is typed from its value, as an operation on a grid types it. Any other type that the grid gives is kept, as it says what a value cannot, such as that
        /// the text of a cell is data and not a member.
        /// </summary>
        private static (List<string> Values, List<string> Types) ToTypedCells( EssGridRange range, int columns, EssGridPreferences preferences )
        {
            var values = range.Values.Select(value => value ?? string.Empty).ToList();

            // The type that a cell keeps, or null for a cell that is typed from its value. A comment is a blank cell, as the server cannot run a layout that holds one. A leading apostrophe
            // marks a member whatever the type says.
            string KeptType( int index ) =>
                index < range.Types?.Count && range.Types[index] is { Length: > 0 } given && given != EssGridCellLayout.Member && given != EssGridCellLayout.Blank &&
                !values[index].TrimStart().StartsWith("'", StringComparison.Ordinal)
                    ? given == EssGridCellLayout.Comment ? EssGridCellLayout.Blank : given
                    : null;

            // A cell that keeps its type is not a member, so it is empty where the data block is found: its text would be taken for that of a row member.
            var cells = new EssGridCellLayout(values.Select((value, index) => KeptType(index) is null ? value : string.Empty).ToList(), range.Types, columns, preferences);

            // Other text in the data block is not a member either, and the server refuses to run a layout that has it as one.
            var types = Enumerable.Range(0, values.Count)
                .Select(index => KeptType(index) ?? ( cells.IsComment(index) ? EssGridCellLayout.Blank : cells.Kinds[index] ))
                .ToList();

            // A blank cell is sent empty, as for an operation on a grid.
            return (values.Select((value, index) => types[index] == EssGridCellLayout.Blank ? string.Empty : value).ToList(), types);
        }

        /// <summary>
        /// Gives the cells of a layout for those of a grid, which are in one list for each kind of detail, a row after another: the lists are cut into rows of the grid's width.
        /// </summary>
        private static LayoutData ToLayoutData( EssGridRange range, List<string> values, List<string> types, int columns ) => new LayoutData(
            values:      ToRows(values, columns),
            types:       ToRows(types, columns),
            texts:       ToRows(range.Texts, columns),
            dataFormats: ToRows(range.DataFormats, columns),
            statuses:    ToRows(range.Statuses, columns),
            filters:     ToRows(range.Filters, columns),
            enumIds:     ToRows(range.EnumIds, columns));

        /// <summary>
        /// Cuts a list of cells into rows of the given width. A list that the grid does not have is no rows.
        /// </summary>
        private static List<List<string>> ToRows( List<string> cells, int columns )
        {
            var rows = new List<List<string>>();

            for ( var start = 0; cells is not null && start < cells.Count; start += columns )
                rows.Add(cells.GetRange(start, Math.Min(columns, cells.Count - start)));

            return rows;
        }

        /// <summary>
        /// Copies the rows of a kind of cell of a layout, so that a change to what a caller was given is not a change to the layout.
        /// </summary>
        private static List<List<string>> Copy( List<List<string>> rows ) => rows?.Select(row => row is null ? null : new List<string>(row)).ToList();

        /// <summary>
        /// Says where each dimension of a grid sits, as a layout does: on the axis that has its members, at its place among those of that axis. A grid says it by the row or the column that
        /// holds a dimension's members: a dimension whose members are in a column is on the row axis, one whose members are in a row is on the column axis, and one that has neither is a
        /// point of view.
        /// </summary>
        private static List<LayoutDimension> ToLayoutDimensions( List<EssGridDimension> dimensions )
        {
            var all = dimensions?.Where(dimension => dimension is not null).ToList() ?? new List<EssGridDimension>();

            LayoutDimension.AxisEnum AxisOf( EssGridDimension dimension ) =>
                dimension.Column >= 0 ? LayoutDimension.AxisEnum.Row : dimension.Row >= 0 ? LayoutDimension.AxisEnum.Column : LayoutDimension.AxisEnum.POV;

            // The place along the axis: the column of a dimension on the row axis, the row of one on the column axis, and the order of the grid's list for a point of view.
            int PlaceOf( EssGridDimension dimension ) => AxisOf(dimension) switch
            {
                LayoutDimension.AxisEnum.Row    => dimension.Column,
                LayoutDimension.AxisEnum.Column => dimension.Row,
                _                               => all.IndexOf(dimension)
            };

            return all
                .Select(dimension => new LayoutDimension(
                    name:        dimension.Name,
                    displayName: dimension.DisplayName,
                    page:        0,
                    hidden:      dimension.Hidden,
                    expanded:    dimension.Expanded,
                    axis:        AxisOf(dimension),
                    position:    all.Count(other => AxisOf(other) == AxisOf(dimension) && ( PlaceOf(other) < PlaceOf(dimension) || ( PlaceOf(other) == PlaceOf(dimension) && all.IndexOf(other) < all.IndexOf(dimension) ) ))))
                .ToList();
        }

        /// <summary>
        /// Gives the place of a dimension of a layout.
        /// </summary>
        private static EssSavedLayoutDimension ToEssSavedLayoutDimension( LayoutDimension dimension ) => new EssSavedLayoutDimension
        {
            Name        = dimension.Name,
            DisplayName = dimension.DisplayName,
            Axis        = dimension.Axis switch
            {
                LayoutDimension.AxisEnum.Column => EssSavedLayoutAxis.Column,
                LayoutDimension.AxisEnum.Row    => EssSavedLayoutAxis.Row,
                LayoutDimension.AxisEnum.POV    => EssSavedLayoutAxis.Pov,
                _                               => EssSavedLayoutAxis.Unknown
            },
            Position    = dimension.Position,
            Page        = dimension.Page,
            Hidden      = dimension.Hidden,
            Expanded    = dimension.Expanded
        };

        /// <summary>
        /// Gives the preferences that the server keeps with a layout, which are not all of those of a grid.
        /// </summary>
        private static LayoutPreferences ToModel( EssGridPreferences preferences ) => preferences is null ? null : new LayoutPreferences(
            indentation:             preferences.Indentation switch
            {
                IndentationType.NONE     => LayoutPreferences.IndentationEnum.NONE,
                IndentationType.SUBITEMS => LayoutPreferences.IndentationEnum.SUBITEMS,
                IndentationType.TOTALS   => LayoutPreferences.IndentationEnum.TOTALS,
                _                        => null
            },
            rowSuppression:          ToModel(preferences.RowSupression),
            columnSuppression:       ToModel(preferences.ColumnSupression),
            cellText:                preferences.CellText,
            zoomIn:                  ToModel(preferences.ZoomIn),
            navigate:                preferences.Navigate,
            includeSelection:        preferences.IncludeSelection,
            repeatMemberLabels:      preferences.RepeatMemberLabels,
            withinSelectedGroup:     preferences.WithinSelectedGroup,
            removeUnSelectedGroup:   preferences.RemoveUnSelectedGroup,
            includeDescriptionLabel: preferences.IncludeDescriptionLabel,
            missingText:             preferences.MissingText,
            noAccessText:            preferences.NoAccessText,
            maxRows:                 (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, preferences.MaxRows)),
            formulaRetention:        preferences.FormulaRetention?.ToFormulaRetentionObject());

        /// <summary>
        /// Gives the suppression of an axis that the server keeps with a layout.
        /// </summary>
        private static Suppression ToModel( EssGridPreferencesAxisSuppression suppression ) => suppression is null ? null : new Suppression(
            missing:     suppression.Missing,
            invalid:     suppression.Invalid,
            derived:     suppression.Derived,
            zero:        suppression.Zero,
            underScore:  suppression.UnderScore,
            noAccess:    suppression.NoAccess,
            emptyBlocks: suppression.EmptyBlocks,
            error:       suppression.Error);

        /// <summary>
        /// Gives the zoom in settings that the server keeps with a layout.
        /// </summary>
        private static ZoomIn ToModel( EssGridPreferencesZoomIn zoomIn ) => zoomIn is null ? null : new ZoomIn(
            ancestor: zoomIn.Ancestor switch
            {
                ZoomInAncestor.TOP    => ZoomIn.AncestorEnum.Top,
                ZoomInAncestor.BOTTOM => ZoomIn.AncestorEnum.Bottom,
                _                     => null
            },
            mode: zoomIn.Mode switch
            {
                ZoomInMode.CHILDREN    => ZoomIn.ModeEnum.Children,
                ZoomInMode.DESCENDENTS => ZoomIn.ModeEnum.Descendents,
                ZoomInMode.BASE        => ZoomIn.ModeEnum.Base,
                _                      => null
            });

        /// <summary>
        /// Gives the grid preferences for those that the server keeps with a layout, and, for the others, what a new <see cref="EssGridPreferences"/> has.
        /// </summary>
        private static EssGridPreferences ToEssGridPreferences( LayoutPreferences preferences )
        {
            if ( preferences is null )
                return null;

            var result = new EssGridPreferences
            {
                CellText                = preferences.CellText,
                Navigate                = preferences.Navigate,
                IncludeSelection        = preferences.IncludeSelection,
                RepeatMemberLabels      = preferences.RepeatMemberLabels,
                WithinSelectedGroup     = preferences.WithinSelectedGroup,
                RemoveUnSelectedGroup   = preferences.RemoveUnSelectedGroup,
                IncludeDescriptionLabel = preferences.IncludeDescriptionLabel,
                MaxRows                 = preferences.MaxRows
            };

            if ( preferences.Indentation is { } indentation )
                result.Indentation = indentation switch
                {
                    LayoutPreferences.IndentationEnum.NONE     => IndentationType.NONE,
                    LayoutPreferences.IndentationEnum.SUBITEMS => IndentationType.SUBITEMS,
                    LayoutPreferences.IndentationEnum.TOTALS   => IndentationType.TOTALS,
                    _                                          => IndentationType.UNKNOWN
                };

            if ( preferences.MissingText is not null )
                result.MissingText = preferences.MissingText;

            if ( preferences.NoAccessText is not null )
                result.NoAccessText = preferences.NoAccessText;

            if ( preferences.RowSuppression is { } rowSuppression )
                result.RowSupression = ToEssSuppression(rowSuppression);

            if ( preferences.ColumnSuppression is { } columnSuppression )
                result.ColumnSupression = ToEssSuppression(columnSuppression);

            if ( preferences.ZoomIn is { } zoomIn )
            {
                if ( zoomIn.Ancestor is { } ancestor )
                    result.ZoomIn.Ancestor = ancestor == ZoomIn.AncestorEnum.Top ? ZoomInAncestor.TOP : ZoomInAncestor.BOTTOM;

                if ( zoomIn.Mode is { } mode )
                    result.ZoomIn.Mode = mode switch
                    {
                        ZoomIn.ModeEnum.Children    => ZoomInMode.CHILDREN,
                        ZoomIn.ModeEnum.Descendents => ZoomInMode.DESCENDENTS,
                        ZoomIn.ModeEnum.Base        => ZoomInMode.BASE,
                        _                           => ZoomInMode.UNKNOWN
                    };
            }

            if ( preferences.FormulaRetention is { } formulaRetention )
                result.FormulaRetention = formulaRetention.ToEssSharpObject();

            return result;
        }

        /// <summary>
        /// Gives the suppression of an axis for one that the server keeps with a layout.
        /// </summary>
        private static EssGridPreferencesAxisSuppression ToEssSuppression( Suppression suppression ) => new EssGridPreferencesAxisSuppression
        {
            Derived     = suppression.Derived,
            EmptyBlocks = suppression.EmptyBlocks,
            Error       = suppression.Error,
            Invalid     = suppression.Invalid,
            Missing     = suppression.Missing,
            NoAccess    = suppression.NoAccess,
            UnderScore  = suppression.UnderScore,
            Zero        = suppression.Zero
        };

        #endregion
    }
}
