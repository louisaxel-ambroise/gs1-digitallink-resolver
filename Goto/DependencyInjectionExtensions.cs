using DigitalLinkToolkit.Conversion;
using DigitalLinkToolkit.Conversion.Validation;
using DigitalLinkToolkit.Translation;
using DigitalLinkToolkit.Translation.Model.EPCs;
using Goto.Cli;
using Goto.Infrastructure.Authentication;
using Goto.Infrastructure.Results.Converters;
using Goto.Infrastructure.Routing.Binding;
using Goto.Infrastructure.Views;
using Goto.Services;
using Goto.Services.Data;
using Goto.Services.Data.Entities;
using Goto.Services.Translations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Sqids;
using System.Text.Json.Serialization;
using System.Threading.Channels;

namespace Goto;

public static class DependencyInjectionExtensions
{
    public static WebApplicationBuilder RegisterDigitalLinkToolkit(this WebApplicationBuilder builder)
    {
        var tdtEngineBuilder = new TdtEngineBuilder();

        tdtEngineBuilder = Directory.GetFiles("wwwroot/DefinitionFiles", "*.json").Aggregate(tdtEngineBuilder, (builder, file) => builder.AddDefinitionFile(file));
        tdtEngineBuilder = Directory.GetFiles("wwwroot/Tables", "*.json").Aggregate(tdtEngineBuilder, (builder, file) => builder.AddTableFile(file));

        var companyPrefixes = CompanyPrefix.Initialize("wwwroot/gcpprefixformatlist.xml");
        var identifiers = ApplicationIdentifiers.Initialize("wwwroot/ApplicationIdentifiers.json", new() { PropertyNameCaseInsensitive = true });

        var engine = tdtEngineBuilder.BuildEngine();

        var res = engine.Translate("https://id.gs1.org/01/05414195535264/21/456456", "gcplength=10;dataToggle=1;filter=1;uriStem=https://test.com", LevelType.Binary);

        builder.Services.AddSingleton(tdtEngineBuilder.BuildEngine());
        builder.Services.AddSingleton(identifiers);
        builder.Services.AddSingleton(companyPrefixes);
        builder.Services.AddSingleton<DigitalLinkConverter>();
        builder.Services.AddSingleton<IdentifierConverter>();

        return builder;
    }

    public static WebApplicationBuilder RegisterDigitalLinkResolver(this WebApplicationBuilder builder)
    {
        builder.Services.AddDbContext<Context>(opt =>
        {
            opt.UseSqlite(builder.Configuration.GetConnectionString("Sqlite"));
            opt.ConfigureWarnings(warnings =>
            {
                warnings.Throw(RelationalEventId.MultipleCollectionIncludeWarning);
                warnings.Throw(CoreEventId.FirstWithoutOrderByAndFilterWarning);
            });
        });
        builder.Services.AddScoped(ctx => ctx.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new());
        builder.Services.AddScoped(ctx => ctx.GetRequiredService<IHttpContextAccessor>().HttpContext?.Features?.Get<IExceptionHandlerFeature>() ?? new ExceptionHandlerFeature());
        builder.Services.AddScoped<Clock>();
        builder.Services.AddSingleton<CommonLocalizationService>();
        builder.Services.AddSingleton(Channel.CreateBounded<Insight>(new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest }));
        builder.Services.AddSingleton(new SqidsEncoder<int>(new SqidsOptions { MinLength = 10, Alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ" }));
        builder.Services.AddHostedService<InsightConsumerService>();

        return builder;
    }

    public static WebApplicationBuilder RegisterApiServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddControllersWithViews(options =>
        {
            options.ModelBinderProviders.Insert(0, new GS1ResolverModelBinderProvider());
            options.OutputFormatters.Add(new HtmlViewFormatter());
            options.RespectBrowserAcceptHeader = true;
        }).AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.JsonSerializerOptions.Converters.Insert(0, new LinksetResultConverter());
        });
        builder.Services.Configure<RazorViewEngineOptions>(options =>
        {
            options.ViewLocationFormats.Clear();
            options.ViewLocationFormats.Add("/Infrastructure/Views/{1}/{0}" + RazorViewEngine.ViewExtension);
        });
        builder.Services.Configure<RequestLocalizationOptions>(opt => opt.AddSupportedUICultures("en", "fr", "nl", "de", "ar", "es", "ru", "zh"));
        builder.Services.AddAuthentication("ApiKey").AddScheme<ApiKeyAuthenticationSchemeOptions, ApiKeyAuthenticationSchemeHandler>("ApiKey", opts => opts.ApiKey = builder.Configuration.GetValue<string>("ApiKey"));
        builder.Services.AddCors(opt => opt.AddDefaultPolicy(p => p.AllowAnyHeader().AllowAnyOrigin().WithMethods("GET", "HEAD", "OPTIONS")));
        builder.Services.AddLocalization();
        builder.Services.AddScoped<ApiKeyCli>();

        return builder;
    }
}