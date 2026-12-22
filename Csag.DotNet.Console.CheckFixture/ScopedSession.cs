namespace Csag.DotNet.Console.CheckFixture
{
    using System;

    /// <summary>
    /// A service with a scoped lifetime.
    /// </summary>
    public sealed class ScopedSession
    {
        /// <summary>
        /// Gets the identifier of the session.
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();
    }
}
