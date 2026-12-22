namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// A report service that depends on <see cref="IMissingDependency"/>.
    /// </summary>
    public sealed class ReportService : IReportService
    {
        /// <summary>
        /// The dependency.
        /// </summary>
        private readonly IMissingDependency dependency;

        /// <summary>
        /// Initializes a new instance of the <see cref="ReportService"/> class.
        /// </summary>
        /// <param name="dependency">The dependency.</param>
        public ReportService(IMissingDependency dependency)
        {
            this.dependency = dependency;
        }

        /// <inheritdoc />
        public string Title => this.dependency.Name;
    }
}
