using System;
using System.Threading;
using System.Threading.Tasks;

namespace EssSharp
{
    /// <summary>
    /// A generation or a level of a dimension, which has a name. <see cref="IsLevel"/> says which it is: generations are counted from
    /// the dimension down, starting at 1, and levels from the leaves up, starting at 0.
    /// </summary>
    public interface IEssGeneration
    {
        /// <summary>
        /// Returns the dimension this generation or level is of.
        /// </summary>
        public IEssDimension Dimension { get; }

        /// <summary>
        /// Returns whether this is a level, as <see cref="IEssDimension.GetLevels"/> returns, and not a generation.
        /// </summary>
        public bool IsLevel { get; }

        /// <summary>
        /// Returns the name of the generation or level, which is its default name, such as Gen2 or Lev1, when it has not been given another.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Returns the name the generation has been given, which is empty when it has its default name. The server does not report it for a level.
        /// </summary>
        public string ActualName { get; }

        /// <summary>
        /// Returns the number of the generation, counted from 1, or of the level, counted from 0.
        /// </summary>
        public int Number { get; }

        /// <summary>
        /// Edits the name of the generation or level, which is all the server lets be edited. This then has the name the server stored,
        /// which is not always the name given: the server drops the whitespace around a name, and changes a tab inside one to a space.
        /// </summary>
        /// <param name="name">The new name. An empty name gives the generation or level its default name back, such as Gen2 or Lev1, which the server refuses for one that has it already.</param>
        /// <returns>This generation or level, as edited.</returns>
        /// <exception cref="ArgumentNullException">The name is null.</exception>
        /// <remarks>
        /// The server refuses a name that another generation or level of the dimension has, without regard to case, a name it says is the
        /// same as a member or an alias, a name of nothing but whitespace, and a name with a control character. A generation or level can
        /// change the case of its own name. The edit is kept when the cube is stopped and started. Other objects for the same generation or
        /// level, such as those of a list read before, do not see the edit until they are read again. The server refuses a name of more than
        /// 1,024 characters. It builds the dimension for each edit, and refuses another edit that arrives meanwhile with HTTP 400 ("Client
        /// Commands are currently not being accepted"), so the generations and levels of a dimension are to be edited one at a time.
        /// </remarks>
        public IEssGeneration Edit( string name );

        /// <summary>
        /// Asynchronously edits the name of the generation or level, which is all the server lets be edited. This then has the name the server
        /// stored, which is not always the name given: the server drops the whitespace around a name, and changes a tab inside one to a space.
        /// </summary>
        /// <param name="name">The new name. An empty name gives the generation or level its default name back, such as Gen2 or Lev1, which the server refuses for one that has it already.</param>
        /// <param name="cancellationToken" />
        /// <returns>This generation or level, as edited.</returns>
        /// <exception cref="ArgumentNullException">The name is null.</exception>
        /// <remarks>
        /// The server refuses a name that another generation or level of the dimension has, without regard to case, a name it says is the
        /// same as a member or an alias, a name of nothing but whitespace, and a name with a control character. A generation or level can
        /// change the case of its own name. The edit is kept when the cube is stopped and started. Other objects for the same generation or
        /// level, such as those of a list read before, do not see the edit until they are read again. The server refuses a name of more than
        /// 1,024 characters. It builds the dimension for each edit, and refuses another edit that arrives meanwhile with HTTP 400 ("Client
        /// Commands are currently not being accepted"), so the generations and levels of a dimension are to be edited one at a time.
        /// </remarks>
        public Task<IEssGeneration> EditAsync( string name, CancellationToken cancellationToken = default );
    }
}
