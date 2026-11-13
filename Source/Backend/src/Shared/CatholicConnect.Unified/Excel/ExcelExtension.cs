namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// Registers the shared Excel workbook service in a service host.
    /// </summary>
    public static class ExcelExtension
    {
        /// <summary>
        /// Registers <see cref="IExcelWorkbookService"/> (BSoft.XlsxForge behind it) for the features that build a template or read an upload.
        /// </summary>
        /// <param name="services">Service collection being configured.</param>
        /// <returns>The configured service collection.</returns>
        public static IServiceCollection AddExcelWorkbookSetup(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<IExcelWorkbookService, ExcelWorkbookService>();

            return services;
        }
    }
}
