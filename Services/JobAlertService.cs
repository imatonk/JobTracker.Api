using System.Text.Json;

namespace JobTracker.Api.Services;

public class JobAlertService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobAlertService> _logger;
    private HashSet<string> _knownJobIds = new();

    public JobAlertService(IServiceProvider serviceProvider, ILogger<JobAlertService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job Alert Service started");

        // Vänta 10 sekunder innan första körningen
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckForNewJobs();
                
                // Kolla var 30:e minut
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Job Alert Service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private async Task CheckForNewJobs()
    {
        using var scope = _serviceProvider.CreateScope();
        var httpClientFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
        
        try
        {
            var client = httpClientFactory.CreateClient();
            
            // Sök efter utvecklarjobb i Dalarna
            var response = await client.GetAsync("https://jobsearch.api.jobtechdev.se/search?q=utvecklare&region=3:cpyA_jJg_pGp&limit=10");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<JsonElement>(json);

                if (data.TryGetProperty("hits", out var hits))
                {
                    foreach (var hit in hits.EnumerateArray())
                    {
                        var jobId = hit.GetProperty("id").GetString();
                        
                        if (jobId != null && !_knownJobIds.Contains(jobId))
                        {
                            _knownJobIds.Add(jobId);
                            
                            var company = hit.GetProperty("employer").GetProperty("name").GetString();
                            var headline = hit.GetProperty("headline").GetString();
                            
                            _logger.LogInformation($"🔔 NYA JOBB: {headline} hos {company}");
                            
                            // TODO: Skicka email, push notification, eller spara alert till databas
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking for new jobs");
        }
    }
}
