using Microsoft.Extensions.Logging;
using Model.PostCredentials;
using Services.BackgroundWorkers.Repo;
using Services.Social;
using Services.Social.Publisher.Interface;
using Services.Token.Interface;
using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Services.BackgroundWorkers.Schedulers
{
    public class ScheduleProcessor : IScheduleProcessor
    {
        private readonly IScheduleRepository _scheduleRepo;
        private readonly IJobLogRepository _jobLogRepo;
        private readonly ISocialPostPublisherResolver _resolver;
        private readonly ILogger<ScheduleProcessor> _logger;
        private readonly ITokenInterface _tokenService;

        private const int MAX_RETRIES = 3;


        public ScheduleProcessor(
            IScheduleRepository scheduleRepo,
            IJobLogRepository jobLogRepo,
            ISocialPostPublisherResolver resolver,
            ILogger<ScheduleProcessor> logger,
            ITokenInterface tokenService)
        {
            _scheduleRepo = scheduleRepo;
            _jobLogRepo = jobLogRepo;
            _resolver = resolver;
            _logger = logger;
            _tokenService = tokenService;
        }

        // This method is automatically called by Hangfire as a background process from Program.cs.
        // It continuously fetches due scheduled posts and processes them.
        public async Task ProcessDueSchedules(CancellationToken token)
        {
            // Retrieve all scheduled posts that are due for publishing.
            var payloads = await _scheduleRepo.GetDuePostsAsync();

            foreach (var payload in payloads)                       
            {
                // Stop processing if cancellation is requested.
                if (token.IsCancellationRequested)
                    break;

                // Process each scheduled post individually.
                await ProcessSingle(payload, token);
            }
        }

        // Processes a single scheduled post.
        [DisableConcurrentExecution]
        private async Task ProcessSingle(
            ScheduledPostPayload payload,
            CancellationToken token)
        {
            // Create a job log entry to track the posting attempt.
            var jobLogId = await _jobLogRepo.StartJobAsync(new JobLogModel
            {
                JobType = "POST_PUBLISH",
                ReferenceType = "SCHEDULE",
                ReferenceId = payload.ScheduleId
            });

            var attempt = 0;
            var tokenRefreshed = false;          // Flag to ensure access token is refreshed at most once per post.

            // Retry loop for posting, up to MAX_RETRIES times.
            while (attempt < MAX_RETRIES)        // Retry for maximum 3 times
            {
                try
                {
                    attempt++;

                    // Mark schedule as processing only on the first attempt.
                    if (attempt == 1)
                    {
                        await _scheduleRepo.MarkProcessing(payload.ScheduleId);
                    }

                    // Get credentials for the specific user for posting in the respective social media.
                    var credential = await _tokenService.GetDecryptedCredentialAsync(payload.ScheduleId);

                    // Determine which social media platform is the posting is to be made.
                    // Resolve the correct publisher based on the platform (Facebook, Instagram, etc.).
                    var publisher = _resolver.Resolve(payload.Platform);

                    // Check if the access token is expired (with a 7-day buffer) for the social account for which that post is scheduled.
                    if (IsAccessTokenExpired(credential.AccessTokenExpiresAt))
                    {
                        tokenRefreshed = true;

                        // For non-Facebook/Instagram platforms, check if refresh token has expired.
                        if (payload.Platform != SocialPlatform.Facebook &&       
                            payload.Platform != SocialPlatform.Instagram)
                        {
                            if (credential.RefreshTokenExpiresAt.HasValue &&
                                DateTime.UtcNow >= credential.RefreshTokenExpiresAt.Value)
                            {
                                throw new UnauthorizedException("Refresh token expired");
                            }
                        }

                        // If User Access Token is expired then refresh the token and save it.
                        await _tokenService.RefreshAndPersistTokenAsync(credential, payload.Platform);
                    }

                    try
                    {
                        // Attempt to publish the post.
                        await publisher.PublishAsync(payload);                
                    }
                    catch (UnauthorizedException) when (!tokenRefreshed) // If error occurred and token has not been previously refreshed then try refreshing token and retry posting
                    {
                        // If posting failed due to unauthorized error and token was not yet refreshed, retry once.
                        tokenRefreshed = true;

                        if (payload.Platform != SocialPlatform.Facebook &&
                            payload.Platform != SocialPlatform.Instagram)
                        {
                            if (credential.RefreshTokenExpiresAt.HasValue &&
                                DateTime.UtcNow >= credential.RefreshTokenExpiresAt.Value)
                            {
                                throw new UnauthorizedException("Refresh token expired");
                            }
                        }

                        // If User Access Token is expired then refresh the token and save it.
                        await _tokenService.RefreshAndPersistTokenAsync(credential, payload.Platform);

                        // Using the just refreshed token retry posting.
                        await publisher.PublishAsync(payload);
                    }

                    // Mark the schedule as successfully posted.
                    await _scheduleRepo.MarkPosted(payload.ScheduleId);

                    // Update the job log status to success.
                    await _jobLogRepo.CompleteJobAsync(
                        jobLogId,
                        "SUCCESS",
                        $"Post published successfully on attempt {attempt}"
                    );

                    _logger.LogInformation(
                        "Post {Id} published successfully on attempt {Attempt}.",
                        payload.ScheduleId,
                        attempt
                    );

                    return; // Exit the loop after successful posting.
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Post {Id} failed attempt {Attempt}",
                        payload.ScheduleId,
                        attempt
                    );

                    if (attempt >= MAX_RETRIES)
                    {
                        // Mark schedule as failed after exceeding retries.
                        await _scheduleRepo.MarkFailed(payload.ScheduleId);

                        // Update job log status to failed.
                        await _jobLogRepo.CompleteJobAsync(
                            jobLogId,
                            "FAILED",
                            ex.Message
                        );

                        _logger.LogError(
                            "Post {Id} permanently failed after {Attempts} attempts.",
                            payload.ScheduleId,
                            attempt
                        );
                    }
                    else
                    {
                        // Wait before retrying (exponential backoff: 5 seconds × attempt number).
                        await Task.Delay(
                            TimeSpan.FromSeconds(5 * attempt), 
                            token
                        );
                    }
                }
            }
        }

        // Determines if an access token is expired with a 7-day buffer.
        // This ensures token is refreshed before actual expiration.
        // If not refreshed in time then, customer will have to give access again from start.
        // Can be changed as needed.
        private bool IsAccessTokenExpired(DateTime? expiresAt)
        {
            if (!expiresAt.HasValue)
                return true;

            // Apply 7-days buffer before expiration.
            return DateTime.UtcNow >= expiresAt.Value.AddDays(-7);
        }
    }
}
