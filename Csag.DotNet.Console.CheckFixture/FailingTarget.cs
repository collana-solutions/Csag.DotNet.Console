namespace Csag.DotNet.Console.CheckFixture
{
    using System;
    using NLog;
    using NLog.Targets;

    /// <summary>
    /// An NLog target that fails on initialization, like a cloud target without credentials.
    /// </summary>
    [Target("FailingOnInitialize")]
    public sealed class FailingTarget : TargetWithLayout
    {
        /// <inheritdoc />
        protected override void InitializeTarget()
        {
            base.InitializeTarget();
            throw new InvalidOperationException("fixture: the log target has no credentials");
        }

        /// <inheritdoc />
        protected override void Write(LogEventInfo logEvent)
        {
            // The target never gets a message, because its initialization fails.
        }
    }
}
