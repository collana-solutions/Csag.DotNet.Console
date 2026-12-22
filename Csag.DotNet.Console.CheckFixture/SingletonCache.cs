namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// A singleton that consumes a scoped service.
    /// </summary>
    public sealed class SingletonCache
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SingletonCache"/> class.
        /// </summary>
        /// <param name="session">The scoped session.</param>
        public SingletonCache(ScopedSession session)
        {
            this.Session = session;
        }

        /// <summary>
        /// Gets the scoped session.
        /// </summary>
        public ScopedSession Session { get; }
    }
}
