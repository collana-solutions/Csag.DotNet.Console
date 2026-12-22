namespace Csag.DotNet.Console.UnitTests.Stubs
{
    using Csag.DotNet.Console.UnitTests.Spies;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Registers the stub services that the fake commands need.
    /// </summary>
    public static class ServiceCollectionStubExtensions
    {
        /// <summary>
        /// Adds the stub services of each lifetime and the unit test logger.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <returns>The services, for chaining.</returns>
        public static IServiceCollection AddUnitTestStubs(this IServiceCollection services)
        {
            services.AddSingleton<IUnitTestLogger, UnitTestLogger>();
            services.AddTransient<ITransientServiceStub, TransientServiceStub>();
            services.AddScoped<IScopedServiceStub, ScopedServiceStub>();
            services.AddSingleton<ISingletonServiceStub, SingletonServiceStub>();
            return services;
        }
    }
}
