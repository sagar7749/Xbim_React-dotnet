using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Xbim.Common;
using Xbim.Ifc;

public class Startup
{
    private const string CorsPolicy = "Frontend";

    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;

        // xBIM: in-memory model for small files, Esent database for big ones
        IfcStore.ModelProviderFactory.UseHeuristicModelProvider();

        // Send xBIM's own logs through Serilog
        XbimLogging.LoggerFactory.AddSerilog();
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        // Allowed frontend origins come from config, e.g. on Azure:
        //   Cors__AllowedOrigins__0 = https://xbim-react.vercel.app
        var origins = Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                      ?? new[] { "http://127.0.0.1:5173", "http://localhost:5173" };

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicy, policy => policy
                .WithOrigins(origins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithExposedHeaders("Content-Disposition"));
        });

        services.AddControllers();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseCors(CorsPolicy);
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
