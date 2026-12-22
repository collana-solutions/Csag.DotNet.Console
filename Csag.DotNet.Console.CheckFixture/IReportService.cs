namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// A service whose registration is broken, because its dependency has no registration.
    /// </summary>
    public interface IReportService
    {
        /// <summary>
        /// Gets the title of the report.
        /// </summary>
        string Title { get; }
    }
}
