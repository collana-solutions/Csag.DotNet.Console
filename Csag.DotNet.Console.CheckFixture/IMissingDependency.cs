namespace Csag.DotNet.Console.CheckFixture
{
    /// <summary>
    /// A service that the fixture never registers.
    /// </summary>
    public interface IMissingDependency
    {
        /// <summary>
        /// Gets the name of the dependency.
        /// </summary>
        string Name { get; }
    }
}
