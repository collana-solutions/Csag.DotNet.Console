namespace Csag.DotNet.Console.CheckFixture
{
    using System;

    /// <summary>
    /// A service with a valid registration.
    /// </summary>
    public interface IClock
    {
        /// <summary>
        /// Gets the current time.
        /// </summary>
        DateTimeOffset Now { get; }
    }
}
