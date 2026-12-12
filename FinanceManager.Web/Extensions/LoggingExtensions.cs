using FinanceManager.Web.Infrastructure.Logging;

namespace FinanceManager.Web
{
    /// <summary>
    /// Logging setup for the web application (console + optional file logger).
    /// </summary>
    public static class LoggingExtensions
    {
        /// <summary>
        /// Configures logging providers for the application. Adds console logging and optionally a file logger
        /// according to configuration section "FileLogging".
        /// </summary>
        /// <param name="builder">The <see cref="WebApplicationBuilder"/> to configure.</param>
        /// <remarks>
        /// Reads configuration keys under "FileLogging" to determine whether file logging should be enabled
        /// and to bind <see cref="FileLoggerOptions"/> when enabled.
        /// </remarks>
        public static void ConfigureLogging(this WebApplicationBuilder builder)
        {
            builder.Logging.ClearProviders();
            builder.Logging.AddConfiguration(builder.Configuration.GetSection("Logging"));
            builder.Logging.AddConsole();

            // File logging optional via config flag
            var fileLoggingEnabled = builder.Configuration.GetValue<bool?>("FileLogging:Enabled") ?? true;
            if (fileLoggingEnabled)
            {
                builder.Services.Configure<FileLoggerOptions>(builder.Configuration.GetSection("FileLogging"));
                builder.Logging.AddFile();
            }
        }
    }
}
