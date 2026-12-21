using System.Net;
using System.Text.Json.Serialization;
using AutoMapper;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.EntityFrameworkCore;
using MZikmund.Shared.Demos;
using MZikmund.Web.Configuration;
using MZikmund.Web.Configuration.Connections;
using MZikmund.Web.Core.Content.Meta;
using MZikmund.Web.Core.Features.Blobs;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Features.Speaking;
using MZikmund.Web.Core.Features.Videos.RssParsing;
using MZikmund.Web.Core.Infrastructure;
using MZikmund.Web.Core.Middleware;
using MZikmund.Web.Core.Properties;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Core.Services.Blobs;
using MZikmund.Web.Core.Services.Comments;
using MZikmund.Web.Core.Services.Demos;
using MZikmund.Web.Core.Services.OpenSource;
using MZikmund.Web.Core.Syndication;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Extensions;
using MZikmund.Web.Filters;
using MZikmund.Web.Infrastructure;
using MZikmund.Web.Infrastructure.Auth;
using MZikmund.Web.Services;

var builder = WebApplication.CreateBuilder(args);

ConfigureServices(builder.Services, builder.Configuration);

var app = builder.Build();

await Configure(app);

void ConfigureServices(IServiceCollection services, IConfiguration configuration)
{
	var siteConfiguration = new SiteConfiguration(configuration);
	services.AddSingleton<ISiteConfiguration>(siteConfiguration);

	// Configure YouTube options with validation
	var youtubeConfig = configuration.GetSection("YouTube");
	services.Configure<YouTubeOptions>(youtubeConfig);
	ValidateYouTubeOptions(youtubeConfig);

	services.Configure<CommentsOptions>(configuration.GetSection("Comments"));
	services.Configure<AdsOptions>(configuration.GetSection("Ads"));
	services.Configure<SupabaseOptions>(configuration.GetSection("Supabase"));
	services.Configure<TurnstileOptions>(configuration.GetSection("Turnstile"));
	services.Configure<GitHubOptions>(configuration.GetSection("GitHub"));
	services.Configure<ShortLinksOptions>(configuration.GetSection("ShortLinks"));

	services.AddSiteResponseCompression();
	services.AddScoped<CommentsEnabledFilter>();
	services.AddCommentRateLimiting(
		configuration.GetSection("RateLimits").Get<RateLimitOptions>() ?? new RateLimitOptions());

	services.AddAutoMapper(c => c.AddMaps(typeof(CoreAssemblyMarker)));
	services.AddSingleton<ICache, Cache>();
	services.AddSingleton<ReadingTimeProvider>();
	services.AddSiteSearch();
	services.AddSingleton<IConnectionStringProvider, ConnectionStringProvider>();
	AddDemos(services, configuration);
	services.AddSingleton<IImageDimensionProvider, BlobImageDimensionProvider>();
	services.AddSingleton<IPostContentProcessor, PostContentProcessor>();
	services.AddScoped<ImageDimensionBackfiller>();
	services.AddHostedService<ImageDimensionBackfillService>();
	services.AddSingleton<IInArticleAdInjector, InArticleAdInjector>();
	services.AddSingleton<ICommentContentRenderer, CommentContentRenderer>();
	services.AddSingleton<IBlobUrlProvider, BlobUrlProvider>();
	services.AddSingleton<IFeedGenerator, FeedGenerator>();
	services.AddScoped<ISyndicationDataSource, SyndicationDataSource>();
	services.AddHttpClient("YouTube");
	services.AddHttpClient(TurnstileVerifier.HttpClientName, client =>
	{
		client.Timeout = TimeSpan.FromSeconds(10);
	});
	services.AddSingleton<ITurnstileVerifier, TurnstileVerifier>();
	services.AddHttpClient(OpenSourceStatsService.HttpClientName, client =>
	{
		// A cold cache makes the visitor wait, so give up quickly and show the fallback.
		client.Timeout = TimeSpan.FromSeconds(5);
	});
	services.AddSingleton<IOpenSourceStatsService, OpenSourceStatsService>();
	services.AddScoped<YouTubeRssFeedParser>();
	services.AddHttpContextAccessor();
	services.AddScoped<MetaTagsInfo>();
	services.AddScoped<JsonLdContext>();
	services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
	services.AddCors(options =>
	{
		options.AddPolicy("WasmAppPolicy",
			policy =>
			{
				WasmAppOrigins origins = new(
					[siteConfiguration.General.WasmAppUrl.AbsoluteUri, "https://mzikmund.app"],
					siteConfiguration.General.WasmAppPreviewHost);
				policy.SetIsOriginAllowed(origins.IsAllowed)
					.AllowAnyMethod()
					.AllowAnyHeader()
					.AllowCredentials();
			});
	});
	services.Configure<RouteOptions>(option =>
	{
		option.LowercaseUrls = true;
		option.LowercaseQueryStrings = true;
		option.AppendTrailingSlash = false;
	});

	services.AddSupabaseAuthentication(configuration);

	services.AddLocalization(options => options.ResourcesPath = "Resources");

	services.AddControllers()
			.AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

	services.AddEndpointsApiExplorer();
	services.AddSwaggerGen();

	// Only if APPLICATIONINSIGHTS_CONNECTION_STRING is set
	if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")))
	{
		services.AddApplicationInsightsTelemetry();
	}

	services.AddHealthChecks();
	services.AddRazorPages();
	services.AddMediatR(config =>
	{
		config.RegisterServicesFromAssemblyContaining<CoreAssemblyMarker>();

		// Upserts the comment author and rejects banned authors for every IAuthoredRequest.
		// The DI container honours the generic constraint, so unmarked requests are unaffected.
		config.AddOpenBehavior(typeof(AuthoredRequestBehavior<,>));

		// Rebuilds the search index after every command marked IInvalidatesSearchIndex.
		config.AddOpenBehavior(typeof(SearchIndexInvalidationBehavior<,>));

		// Saves the short link slug carried by every command marked ISavesPostShortLink.
		config.AddOpenBehavior(typeof(PostShortLinkBehavior<,>));
	});

	services.AddSingleton<IDateProvider, DateProvider>();
	services.AddSingleton<IVersionInfoProvider, VersionInfoProvider>();
	services.AddSingleton<IBlobPathGenerator, BlobPathGenerator>();
	services.AddSingleton<IBlobStorage, BlobStorage>();
	services.AddSingleton<ISpeakingCatalogSource, JsonSpeakingCatalogSource>();

	services.AddDataContext();

}

async Task Configure(WebApplication app)
{
	// First, so the site's own redirect rules never claim a slug on the short domain.
	app.UseMiddleware<ShortLinkRedirectMiddleware>();

	app.UseRewriter(new RewriteOptions()
		.Add(new LegacyUrlRedirectRule())
		.AddRedirectToNonWwwPermanent()
		.Add(new CanonicalBlogUrlRedirectRule())
		.AddPageAliasRedirects());

	await app.Services.GetRequiredService<IBlobStorage>().InitializeAsync();

	// Todo: Improve this
	using (var serviceScope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
	{
		var context = serviceScope.ServiceProvider.GetRequiredService<DatabaseContext>();
		context.Database.Migrate();
	}

	// Configure the HTTP request pipeline.
	if (!app.Environment.IsDevelopment())
	{
		app.UseExceptionHandler("/Error");
		// The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
		app.UseHsts();
	}
	else
	{
		app.UseDeveloperExceptionPage();
		app.UseSwagger();
		app.UseSwaggerUI();
	}

	app.UseResponseCompression();

	app.UseSiteStatusCodePages();

	app.UseHttpsRedirection();
	app.UseSiteStaticFiles();

	app.UseMiddleware<ReallySimpleDiscoveryMiddleware>();

	app.UseRouting();
	app.UseCors("WasmAppPolicy");

	app.UseAuthentication();
	// After UseAuthentication: the partitioner reads HttpContext.User.
	app.UseRateLimiter();
	app.UseAuthorization();

	app.MapHealthChecks("/health");

	app.MapControllers();
	app.MapRazorPages();

	app.Run();
}

void AddDemos(IServiceCollection services, IConfiguration configuration)
{
	var options = configuration.GetSection("Demos").Get<DemoEmbedOptions>() ?? new DemoEmbedOptions();
	services.AddSingleton(options);
	services.AddHttpClient<DemoManifestClient>(client => client.Timeout = TimeSpan.FromSeconds(10))
		// The provider is a singleton holding this client, so recycle connections to pick up DNS changes.
		.ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
		{
			AutomaticDecompression = DecompressionMethods.All,
			PooledConnectionLifetime = TimeSpan.FromMinutes(15),
		});
	services.AddSingleton<DemoCatalogProvider>();
	services.AddSingleton<IDemoCatalogProvider>(sp => sp.GetRequiredService<DemoCatalogProvider>());
	services.AddHostedService<DemoCatalogRefresher>();
	services.AddSingleton<IMarkdownConverter>(sp => new MarkdownConverter(options, sp.GetRequiredService<IDemoCatalogProvider>()));
}

void ValidateYouTubeOptions(IConfigurationSection section)
{
	var options = section.Get<YouTubeOptions>();

	if (string.IsNullOrEmpty(options?.FeedUrl) ||
		!options.FeedUrl.StartsWith("https://www.youtube.com/feeds/videos.xml"))
	{
		throw new InvalidOperationException(
			"YouTube:FeedUrl not configured correctly. Set in appsettings.json: " +
			"YouTube:FeedUrl=https://www.youtube.com/feeds/videos.xml?channel_id=YOUR_CHANNEL_ID");
	}

	if (string.IsNullOrEmpty(options.ChannelUrl) ||
		!Uri.TryCreate(options.ChannelUrl, UriKind.Absolute, out var channelUri) ||
		channelUri.Scheme != "https")
	{
		throw new InvalidOperationException(
			"YouTube:ChannelUrl not configured correctly. Set in appsettings.json: " +
			"YouTube:ChannelUrl=https://www.youtube.com/@YOUR_HANDLE");
	}

	if (options.CacheTtlMinutes < 30)
	{
		throw new InvalidOperationException(
			"YouTube:CacheTtlMinutes must be at least 30. " +
			"Set in appsettings.json: YouTube:CacheTtlMinutes=30");
	}
}
