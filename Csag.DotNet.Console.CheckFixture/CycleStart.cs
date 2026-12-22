namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// The first service of a constructor cycle.
    /// </summary>
    public sealed class CycleStart
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CycleStart"/> class.
        /// </summary>
        /// <param name="end">The second service of the cycle.</param>
        public CycleStart(CycleEnd end)
        {
            this.End = end;
        }

        /// <summary>
        /// Gets the second service of the cycle.
        /// </summary>
        public CycleEnd End { get; }
    }
}
