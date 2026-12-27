using Hangfire;
using Hangfire.SqlServer;
using Helper.DBHelper;
using Microsoft.Data.SqlClient;
using Services;
using Services.BackgroundWorkers;
using Services.BackgroundWorkers.Repo;
using Services.BackgroundWorkers.Schedulers;
using Services.Interface;
using Services.Service;
using Services.Social;
using Services.Social.Interface;
using Services.Social.Media;
using Services.Social.Publisher.Interface;
using Services.Social.Publisher.Service;
using Services.Social.Service;
using Services.Token.Interface;
using Services.Token.Service;
using Services.Token.TokenServices;
using System.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
        options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // This completely disables automatic model state validation
        options.SuppressModelStateInvalidFilter = true;
    });

// ignore missing procedure error that causes the program to end
builder.Services.Configure<HostOptions>(options =>
{
    options.BackgroundServiceExceptionBehavior =
        BackgroundServiceExceptionBehavior.Ignore;
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add Hangfire services
builder.Services.AddHangfire(configuration =>
{
    configuration
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings()
        .UseSqlServerStorage(DBCon.ConnectionString, new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.FromSeconds(15),
            UseRecommendedIsolationLevel = true,
            //    UsePageLocksOnDequeue = true,
            DisableGlobalLocks = true
        });
});

// Add Hangfire server
builder.Services.AddHangfireServer();

// Scheduler core services
builder.Services.AddScoped<IScheduleProcessor, ScheduleProcessor>();

// Application services. These are services that are used by customer through the API controllers.
// They are not background workers or repositories.
builder.Services.AddScoped<IAnalyticsInterface, AnalyticsService>();
builder.Services.AddScoped<IAuthInterface, AuthService>();
builder.Services.AddScoped<IMediaInterface, MediaService>();
builder.Services.AddScoped<IPlatformInterface, PlatformService>();
builder.Services.AddScoped<IPostsInterface, PostsService>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Background scheduler repositories and services
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();

// Crypto service for encrypting and decrypting tokens
builder.Services.AddDataProtection();
builder.Services.AddScoped<ICryptoInterface, CryptoService>();

// Repositories for scheduler and job logs
builder.Services.AddScoped<IJobLogRepository, JobLogRepository>();
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();

// HttpClient factory for making API calls to social platforms and refreshing tokens
builder.Services.AddHttpClient();

// Token Refresher services for each platform that implement the ITokenRefresher interface.
// These will be resolved by the TokenRefresherResolver when refreshing tokens for each platform.
builder.Services.AddScoped<MetaTokenRefresher>();
builder.Services.AddScoped<LinkedInTokenRefresher>();
builder.Services.AddScoped<TwitterTokenRefresher>();

// Social platform services that implement the respective platform interfaces.
// These will be resolved by the SocialPostPublisherResolver when publishing posts to each platform.
builder.Services.AddScoped<ITwitterPostInterface, TwitterPostService>();
builder.Services.AddScoped<ILinkedInPostInterface, LinkedInPostService>();
builder.Services.AddScoped<IFacebookPostInterface, FacebookPostService>();
builder.Services.AddScoped<IInstagramPostInterface, InstagramPostService>();

// Scheduler adapters that implement the ISocialPostPublisher interface. 
// These act as adapters between the scheduler and the social platform services, allowing the scheduler to publish posts to each platform without needing to know the details of how each platform's API works.
builder.Services.AddScoped<ISocialPostPublisher, LinkedInSchedulerPublisher>();
builder.Services.AddScoped<ISocialPostPublisher, FacebookSchedulerPublisher>();
builder.Services.AddScoped<ISocialPostPublisher, InstagramSchedulerPublisher>();
builder.Services.AddScoped<ISocialPostPublisher, TwitterSchedulerPublisher>();

// Resolver services that resolve the appropriate social post publisher and token refresher based on the platform.
builder.Services.AddScoped<ISocialPostPublisherResolver, SocialPostPublisherResolver>();
builder.Services.AddScoped<ITokenRefresherResolver, TokenRefresherResolver>();

// Media Upload services for each platform that implement the respective media upload interfaces. 
// These will be resolved by the SocialMediaUploadResolver when uploading media to each platform.
builder.Services.AddScoped<ILinkedInMediaUploadInterface, LinkedInMediaUploadService>();
builder.Services.AddScoped<ITwitterMediaUploadInterface, TwitterMediaUploadService>();

// Resolver service that resolves the appropriate media upload service based on the platform.
builder.Services.AddScoped<IPostRepo, PostRepo>();
builder.Services.AddScoped<ITokenInterface, TokenService>();

// Token refresher services for each platform that implement the ITokenRefresher interface. 
// These will be resolved by the TokenRefresherResolver when refreshing tokens for each platform.
builder.Services.AddScoped<ITokenRefresher, LinkedInTokenRefresher>();
builder.Services.AddScoped<ITokenRefresher, MetaTokenRefresher>();
builder.Services.AddScoped<ITokenRefresher, TwitterTokenRefresher>();

// CORS configuration to allow requests from any origin. 
// This is important for allowing the frontend application to make API calls to this backend without running into CORS issues.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAllOrigins", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Logging.AddEventLog(options =>
{
    options.LogName = "Application";
    options.SourceName = "SocialMediaApi";
});

var app = builder.Build();

app.UseCors("AllowAllOrigins");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Enable Hangfire dashboard (optional, secure with auth in production)
app.UseHangfireDashboard("/hangfire");

// Schedule recurring job to process due schedules every minute
RecurringJob.AddOrUpdate<IScheduleProcessor>(
    "ProcessDueSchedules",
    processor => processor.ProcessDueSchedules(CancellationToken.None),
    Cron.Minutely
);

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();