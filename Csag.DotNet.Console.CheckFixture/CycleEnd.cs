namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// The second service of a constructor cycle.
    /// </summary>
    public sealed class CycleEnd
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CycleEnd"/> class.
        /// </summary>
        /// <param name="start">The first service of the cycle.</param>
        public CycleEnd(CycleStart start)
        {
            this.Start = start;
        }

        /// <summary>
        /// Gets the first service of the cycle.
        /// </summary>
        public CycleStart Start { get; }
    }
}
