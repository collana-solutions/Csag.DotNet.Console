namespace Csag.DotNet.Console.UnitTests.Stubs
{
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Registers the stub services with each lifetime.
    /// </summary>
    public static class ServiceCollectionStubExtensions
    {
        /// <summary>
        /// Adds the stub services with each lifetime.
        /// </summary>
        /// <param name="services">The services.</param>
        /// <returns>The services, for chaining.</returns>
        public static IServiceCollection AddUnitTestStubs(this IServiceCollection services)
        {
            services.AddTransient<ITransientServiceStub, TransientServiceStub>();
            services.AddScoped<IScopedServiceStub, ScopedServiceStub>();
            services.AddSingleton<ISingletonServiceStub, SingletonServiceStub>();
            return services;
        }
    }
}
