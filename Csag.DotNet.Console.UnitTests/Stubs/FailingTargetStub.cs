namespace Csag.DotNet.Console.UnitTests.Stubs
{
    using System;
    using NLog;
    using NLog.Targets;

    /// <summary>
    /// An NLog target that fails on initialization, like a cloud target without credentials.
    /// </summary>
    [Target("FailingOnInitialize")]
    public sealed class FailingTargetStub : TargetWithLayout
    {
        /// <inheritdoc />
        protected override void InitializeTarget()
        {
            base.InitializeTarget();
            throw new InvalidOperationException("The target has no credentials.");
        }

        /// <inheritdoc />
        protected override void Write(LogEventInfo logEvent)
        {
            // The target never gets a message, because its initialization fails.
        }
    }
}
