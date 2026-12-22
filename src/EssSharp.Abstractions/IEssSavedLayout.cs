using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A grid layout that is saved in a cube: a name for the shape of a grid, which is run by that name to make the grid again. It keeps the grid's cells (the members and
    /// the types of cell that it holds), where its dimensions sit, a description and grid preferences. A saved layout is not <see cref="IEssLayout"/>, which is the shape that a
    /// grid has now.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The server keeps the layouts of a cube for each user, and finds one by its name and its user, so two users can have layouts of the same name. A user who holds
    /// <c>db_access</c> or <c>db_update</c> in the application may save, get, run, change and delete the layouts of that user, and lists only those. A user who holds
    /// <c>db_manager</c> or <c>app_manager</c> may do the same with the layouts of any user, lists them all, and may also mark their own layouts as a default. A user who holds no role is
    /// refused everything. Every refusal is HTTP 400, "User does not have permission to perform this operation".
    /// </para>
    /// <para>
    /// The server matches the name of a layout exactly, so a request by a name that differs in case from the layout's is for a layout that is not there, and two layouts of a
    /// user can have names that differ only in case.
    /// </para>
    /// <para>
    /// The requests that save, change, delete and mark a layout work for a cube that is stopped, and running a layout starts it. A cube that is copied, into its application or another, takes its layouts with it, which
    /// the server copies after it has answered the request for the copy, so they are listed a moment later. A cube or an application that is deleted takes its layouts away.
    /// </para>
    /// </remarks>
    public interface IEssSavedLayout : IEssObject
    {
        #region IEssObject Properties

        /// <summary>
        /// Returns the name of the layout, as it was given or listed: it is not trimmed. The name that a save answers with is the one that was sent, which, for a name of letters that
        /// the server's store does not hold (see <see cref="IEssCube.CreateSavedLayout(string, IEssGrid, EssSavedLayoutOptions)"/>), is not the name that the server keeps the layout by.
        /// </summary>
        public new string Name { get; }

        #endregion

        #region Properties

        /// <summary>
        /// Returns the cube that holds the layout.
        /// </summary>
        public IEssCube Cube { get; }

        /// <summary>
        /// Returns the name of the user whose layout it is: the user who saved it.
        /// </summary>
        public string User { get; }

        /// <summary>
        /// Returns the description that the layout was saved with, or null if it has none.
        /// </summary>
        /// <remarks>This is null for a layout that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</remarks>
        public string Description { get; }

        /// <summary>
        /// Returns whether the layout is the default layout of its user, as of when it was last read. The server marks one layout of a user at a time, so marking another one clears
        /// the mark, and a layout that was read before that has it still until it is read again.
        /// </summary>
        public bool IsUserDefault { get; }

        /// <summary>
        /// Returns whether the layout is the default layout of the cube, as of when it was last read. A cube has one default layout, whoever's it is, so marking another layout as the
        /// default of the cube clears the mark, even one of another user, and a layout that was read before that has it still until it is read again.
        /// </summary>
        public bool IsCubeDefault { get; }

        /// <summary>
        /// Returns the alias table of the grid that the layout was saved from, or null if the layout has none.
        /// </summary>
        /// <remarks>This is null for a layout that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</remarks>
        public string Alias { get; }

        /// <summary>
        /// Returns where each dimension sits in the layout, or null if the layout has none.
        /// </summary>
        /// <remarks>
        /// <para>The list is made new from what the layout holds each time, so a change to it is not kept by the layout or the server.</para>
        /// <para>This is null for a layout that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</para>
        /// </remarks>
        public List<EssSavedLayoutDimension> Dimensions { get; }

        /// <summary>
        /// Returns the cells of the layout, row by row, or null if the layout has none. The cells are what the server runs the layout from.
        /// </summary>
        /// <remarks>
        /// <para>The lists are made new from what the layout holds each time, so a change to them is not kept by the layout or the server.</para>
        /// <para>This is null for a layout that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</para>
        /// </remarks>
        public EssGridLayoutData Data { get; }

        /// <summary>
        /// Returns the grid preferences that the layout was saved with, or null if it has none. Of the preferences of a grid, it holds those that the server keeps (see
        /// <see cref="EssSavedLayoutOptions.Preferences"/>), and the others are as a new <see cref="EssGridPreferences"/> has them. The server keeps them, and does not apply them when it runs
        /// the layout (see <see cref="GetGrid"/>).
        /// </summary>
        /// <remarks>
        /// <para>The preferences are made new from what the layout holds each time, so a change to them is not kept by the layout or the server: save it with
        /// <see cref="Update(IEssGrid, EssSavedLayoutOptions)"/>.</para>
        /// <para>This is null for a layout that was listed, until <see cref="GetDetails"/> or <see cref="GetDetailsAsync(CancellationToken)"/> reads it.</para>
        /// </remarks>
        public EssGridPreferences Preferences { get; }

        #endregion

        #region Methods

        /// <summary>
        /// Reads the description, the dimensions, the cells and the preferences of the layout, and the other details that the server lists for it.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request, as it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), or the user may not get it.</exception>
        public void GetDetails();

        /// <summary>
        /// Asynchronously reads the description, the dimensions, the cells and the preferences of the layout, and the other details that the server lists for it.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request, as it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), or the user may not get it.</exception>
        public Task GetDetailsAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Replaces the grid, the description and the preferences of the layout with those of a grid.
        /// </summary>
        /// <param name="grid">The grid to save the layout from: its alias, its dimensions and its cells.</param>
        /// <param name="options">What else to save with the layout. What the options leave out is cleared, and no options clear all of it.</param>
        /// <exception cref="ArgumentNullException">The grid is null.</exception>
        /// <exception cref="ArgumentException">The grid has no cells, or cells that are not in whole rows of its columns, which the server cannot run a layout from.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), or the user may not change it.</exception>
        /// <remarks>
        /// <para>The server takes the whole of the layout, and keeps nothing of what was saved with it that the request leaves out. It keeps the name of the layout and its user, whatever
        /// the request says, and it clears the marks of the layout as the default of its user and of the cube.</para>
        /// <para>The cells are typed as <see cref="IEssCube.CreateSavedLayout(string, IEssGrid, EssSavedLayoutOptions)"/> types them.</para>
        /// </remarks>
        public void Update( IEssGrid grid, EssSavedLayoutOptions options = null );

        /// <summary>
        /// Asynchronously replaces the grid, the description and the preferences of the layout with those of a grid.
        /// </summary>
        /// <param name="grid">The grid to save the layout from: its alias, its dimensions and its cells.</param>
        /// <param name="options">What else to save with the layout. What the options leave out is cleared, and no options clear all of it.</param>
        /// <param name="cancellationToken" />
        /// <exception cref="ArgumentNullException">The grid is null.</exception>
        /// <exception cref="ArgumentException">The grid has no cells, or cells that are not in whole rows of its columns, which the server cannot run a layout from.</exception>
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), or the user may not change it.</exception>
        /// <remarks>
        /// <para>The server takes the whole of the layout, and keeps nothing of what was saved with it that the request leaves out. It keeps the name of the layout and its user, whatever
        /// the request says, and it clears the marks of the layout as the default of its user and of the cube.</para>
        /// <para>The cells are typed as <see cref="IEssCube.CreateSavedLayout(string, IEssGrid, EssSavedLayoutOptions)"/> types them.</para>
        /// </remarks>
        public Task UpdateAsync( IEssGrid grid, EssSavedLayoutOptions options = null, CancellationToken cancellationToken = default );

        /// <summary>
        /// Deletes the layout.
        /// </summary>
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with x name and user y"), or the user may not delete it.</exception>
        public void Delete();

        /// <summary>
        /// Asynchronously deletes the layout.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with x name and user y"), or the user may not delete it.</exception>
        public Task DeleteAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Marks the layout as the default layout of its user.
        /// </summary>
        /// <exception cref="InvalidOperationException">The layout is another user's, which the server does not mark, as it marks the layout of the user who asks. The library refuses it when it
        /// knows who is signed in, which it does not for a server that was reached with a token: there the server marks the layout of that name of the user who asks, or refuses.</exception>
        /// <exception cref="Exception">The server refuses the request: the user holds only <c>db_access</c> or <c>db_update</c>, which it refuses though its documentation says that database access
        /// suffices (HTTP 400, "User does not have permission to perform this operation"), or it has no layout of this name for the user.</exception>
        /// <remarks>
        /// The server marks one layout of a user at a time, so the mark of another layout of the user is cleared, and a layout that was read before that has it still until it is read again.
        /// It has no way to take a mark away other than that, a change of the layout (see <see cref="Update(IEssGrid, EssSavedLayoutOptions)"/>) and deleting it.
        /// </remarks>
        public void MarkAsUserDefault();

        /// <summary>
        /// Asynchronously marks the layout as the default layout of its user.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="InvalidOperationException">The layout is another user's, which the server does not mark, as it marks the layout of the user who asks. The library refuses it when it
        /// knows who is signed in, which it does not for a server that was reached with a token: there the server marks the layout of that name of the user who asks, or refuses.</exception>
        /// <exception cref="Exception">The server refuses the request: the user holds only <c>db_access</c> or <c>db_update</c>, which it refuses though its documentation says that database access
        /// suffices (HTTP 400, "User does not have permission to perform this operation"), or it has no layout of this name for the user.</exception>
        /// <remarks>
        /// The server marks one layout of a user at a time, so the mark of another layout of the user is cleared, and a layout that was read before that has it still until it is read again.
        /// It has no way to take a mark away other than that, a change of the layout (see <see cref="Update(IEssGrid, EssSavedLayoutOptions)"/>) and deleting it.
        /// </remarks>
        public Task MarkAsUserDefaultAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Marks the layout as the default layout of the cube.
        /// </summary>
        /// <exception cref="InvalidOperationException">The layout is another user's, which the server does not mark, as it marks the layout of the user who asks. The library refuses it when it
        /// knows who is signed in, which it does not for a server that was reached with a token: there the server marks the layout of that name of the user who asks, or refuses.</exception>
        /// <exception cref="Exception">The server refuses the request: the user holds only <c>db_access</c> or <c>db_update</c> (HTTP 400, "User does not have permission to perform this
        /// operation"), or it has no layout of this name for the user.</exception>
        /// <remarks>
        /// A cube has one default layout, whoever's it is, so the mark of another layout, of any user, is cleared, and a layout that was read before that has it still until it is read again.
        /// It has no way to take a mark away other than that, a change of the layout (see <see cref="Update(IEssGrid, EssSavedLayoutOptions)"/>) and deleting it.
        /// </remarks>
        public void MarkAsCubeDefault();

        /// <summary>
        /// Asynchronously marks the layout as the default layout of the cube.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <exception cref="InvalidOperationException">The layout is another user's, which the server does not mark, as it marks the layout of the user who asks. The library refuses it when it
        /// knows who is signed in, which it does not for a server that was reached with a token: there the server marks the layout of that name of the user who asks, or refuses.</exception>
        /// <exception cref="Exception">The server refuses the request: the user holds only <c>db_access</c> or <c>db_update</c> (HTTP 400, "User does not have permission to perform this
        /// operation"), or it has no layout of this name for the user.</exception>
        /// <remarks>
        /// A cube has one default layout, whoever's it is, so the mark of another layout, of any user, is cleared, and a layout that was read before that has it still until it is read again.
        /// It has no way to take a mark away other than that, a change of the layout (see <see cref="Update(IEssGrid, EssSavedLayoutOptions)"/>) and deleting it.
        /// </remarks>
        public Task MarkAsCubeDefaultAsync( CancellationToken cancellationToken = default );

        /// <summary>
        /// Runs the layout, which makes the grid that it was saved from, with its data read anew.
        /// </summary>
        /// <returns>A grid of the cube.</returns>
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), the layout names a member that the cube does
        /// not have (HTTP 400, "Input Grid contains unknown Members : x"), or the layout has no cells, or no types for them, as one that another client saved may (HTTP 500, with no reason).</exception>
        /// <remarks>
        /// <para>The server runs a layout from its cells, and not from where its dimensions sit or its alias table: a layout that gives other dimensions than its cells make runs as its cells say.
        /// Running a layout starts a cube that is stopped.</para>
        /// <para>The server does not apply the preferences that were saved with the layout: it runs it with the grid preferences of the session. To have the grid with those of the layout, give
        /// them to the grid as its <see cref="IEssGrid.Preferences"/> and refresh it.</para>
        /// </remarks>
        public IEssGrid GetGrid();

        /// <summary>
        /// Asynchronously runs the layout, which makes the grid that it was saved from, with its data read anew.
        /// </summary>
        /// <param name="cancellationToken" />
        /// <returns>A grid of the cube.</returns>
        /// <exception cref="Exception">The server refuses the request: it has no layout of this name for the user (HTTP 400, "No layout exists with this name"), the layout names a member that the cube does
        /// not have (HTTP 400, "Input Grid contains unknown Members : x"), or the layout has no cells, or no types for them, as one that another client saved may (HTTP 500, with no reason).</exception>
        /// <remarks>
        /// <para>The server runs a layout from its cells, and not from where its dimensions sit or its alias table: a layout that gives other dimensions than its cells make runs as its cells say.
        /// Running a layout starts a cube that is stopped.</para>
        /// <para>The server does not apply the preferences that were saved with the layout: it runs it with the grid preferences of the session. To have the grid with those of the layout, give
        /// them to the grid as its <see cref="IEssGrid.Preferences"/> and refresh it.</para>
        /// </remarks>
        public Task<IEssGrid> GetGridAsync( CancellationToken cancellationToken = default );

        #endregion
    }
}
