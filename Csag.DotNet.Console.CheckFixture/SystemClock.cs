namespace Csag.DotNet.Console.CheckFixture
{
    using System;

    /// <summary>
    /// The clock of the system.
    /// </summary>
    public sealed class SystemClock : IClock
    {
        /// <inheritdoc />
        public DateTimeOffset Now => DateTimeOffset.Now;
    }
}
