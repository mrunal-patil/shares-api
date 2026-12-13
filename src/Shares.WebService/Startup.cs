using System;
using Download.StockHistory.Adapter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shares.Domain.Ports;
using Shares.Domain.Services;
using Shares.Domain.Usecases;
using Shares.WebService.Excel;

namespace Shares.Api
{
    public class Startup
    {
        private const string APP_NAME = "Shares API";

        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public IConfiguration Configuration { get; }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers(options =>
            {
                // Excel is the default (first formatter wins); ?format=json or Accept: application/json returns JSON
                options.OutputFormatters.Insert(0, new XlsxOutputFormatter());
                options.Filters.Add<ExcelFormatFilter>();
            });

            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1",
                    new Microsoft.OpenApi.Models.OpenApiInfo {Title = $"{APP_NAME}", Version = "v1"});
                c.OperationFilter<ExcelFormatSwaggerFilter>();
            });

            services.AddScoped<SaveStockHistory>();
            services.AddScoped<GetCycles>();
            services.AddScoped<GetCyclesByPercentageAndDateInterval>();
            services.AddScoped<StopLossIndicator>();
            services.AddScoped<AverageCalculator>();
            services.AddScoped<CurrentPerformanceCalculator>();
            services.AddScoped<RevenueCalculator>();
            services.AddScoped<ProfitCalculator>();

            services.AddScoped<ICreateCycles, CyclesCreator>();
            services.AddScoped<ICreateStopLossCycles, StopLossCyclesCreator>();

            services.AddHttpClient<IDownloadStockHistory, StockHistoryDownloader>(client =>
                client.BaseAddress = new Uri(Configuration["YahooFinanceApi:Url"] ?? string.Empty));

            services.AddHttpClient<IDownloadFinancialMetrics, FinancialMetricsDownloader>(client =>
            {
                client.BaseAddress = new Uri(Configuration["FinnhubApi:Url"] ?? string.Empty);
                client.DefaultRequestHeaders.Add("X-Finnhub-Token", Configuration["FinnhubApi:ApiKey"]);
            });

            services.AddHttpClient<IDownloadRevenue, RevenueDownloader>(client =>
            {
                client.BaseAddress = new Uri(Configuration["YahooFinanceFundamentalsApi:Url"] ?? string.Empty);
                client.DefaultRequestHeaders.Add("user-agent", "Mozilla/5.0");
            });

            services.AddHttpClient<IDownloadProfit, ProfitDownloader>(client =>
            {
                client.BaseAddress = new Uri(Configuration["YahooFinanceFundamentalsApi:Url"] ?? string.Empty);
                client.DefaultRequestHeaders.Add("user-agent", "Mozilla/5.0");
            });
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }

            app.UseSwagger();
            app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", $"{APP_NAME} v1"));

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseEndpoints(endpoints => { endpoints.MapControllers(); });
        }
    }
}