namespace FinanceManager.Web
{
    /// <summary>
    /// Extension methods used to configure the web application builder and the resulting WebApplication.
    /// Slim facade that delegates the service registrations to the concern-specific modules
    /// under <c>FinanceManager.Web/Extensions</c> in the original registration order:
    /// logging (<see cref="LoggingExtensions"/>), core/localization (<see cref="CoreServicesExtensions"/>),
    /// rate limiting + data protection (<see cref="RateLimitingExtensions"/>), background tasks
    /// (<see cref="BackgroundTaskExtensions"/>), HTTP clients/external providers (<see cref="HttpClientExtensions"/>),
    /// identity/auth (<see cref="IdentityAuthExtensions"/>), MCP services (<see cref="McpServiceExtensions"/>),
    /// the middleware pipeline (<see cref="MiddlewarePipelineExtensions"/>) and startup tasks
    /// (<see cref="StartupTaskExtensions"/>).
    /// </summary>
    public static class ProgramExtensions
    {
        /// <summary>
        /// Registers application services, middleware dependencies and framework services required by the Blazor web project.
        /// This method wires up localization, Razor Components, HTTP clients, background workers, authentication and various app services.
        /// </summary>
        /// <param name="builder">The <see cref="WebApplicationBuilder"/> used to register services.</param>
        public static void RegisterAppServices(this WebApplicationBuilder builder)
        {
            builder.AddCoreServices();
            builder.AddRateLimitingAndDataProtection();
            builder.AddBackgroundTasks();
            builder.AddAccountIntegrityServices();
            builder.AddDomainSupportServices();
            builder.AddReminderServices();
            builder.AddHttpClientsAndExternalProviders();
            builder.AddIdentityAndAuthentication();
            builder.AddMcpServices();
        }
    }
}
