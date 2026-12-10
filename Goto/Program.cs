using Goto;
using Goto.Cli;
using Goto.Services.Data;
using Microsoft.EntityFrameworkCore.Migrations;

var builder = WebApplication
    .CreateBuilder(args)
    .RegisterApiServices()
    .RegisterDigitalLinkToolkit()
    .RegisterDigitalLinkResolver();

var app = builder.Build();

if (args.Length > 0 && args[0].Equals("apikey", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var cli = scope.ServiceProvider.GetRequiredService<ApiKeyCli>();
    
    cli.Run([.. args.Skip(1)]);
}
else
{
    app.UseCors();
    app.UseAuthorization();
    app.MapStaticAssets();
    app.UseRequestLocalization();
    app.UseExceptionHandler("/error");
    app.MapControllers();

    app.Run();
}