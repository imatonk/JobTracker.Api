using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Net.Http.Headers;

namespace JobTracker.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobSearchController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<JobSearchController> _logger;

    public JobSearchController(IHttpClientFactory httpClientFactory, ILogger<JobSearchController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    // GET: api/jobsearch/dalarna?keywords=systemutvecklare&limit=20
    [HttpGet("dalarna")]
    public async Task<ActionResult> SearchDalarnaJobs(
        [FromQuery] string keywords = "utvecklare",
        [FromQuery] int limit = 50)
    {
        try
        {
            var jobs = new List<object>();

            // Arbetsförmedlingen Platsbanken API med bättre parametrar
            var platsbankJobs = await SearchPlatsbankEnhanced(keywords, "3:cpyA_jJg_pGp", limit);
            jobs.AddRange(platsbankJobs);

            _logger.LogInformation($"Hittade {jobs.Count} jobb från Platsbanken för '{keywords}' i Dalarna");

            // Om vi hittar för få jobb, lägg till statiska jobb också
            if (jobs.Count < 10)
            {
                _logger.LogWarning($"Endast {jobs.Count} jobb från API, lägger till statiska jobb");
                jobs.AddRange(GetStaticDalarnaJobs());
            }

            return Ok(jobs.Take(limit));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching Dalarna jobs");
            return Ok(GetStaticDalarnaJobs());
        }
    }

    // GET: api/jobsearch/remote?keywords=backend&limit=30
    [HttpGet("remote")]
    public async Task<ActionResult> SearchRemoteJobs(
        [FromQuery] string keywords = "developer",
        [FromQuery] int limit = 50)
    {
        try
        {
            var jobs = new List<object>();

            // Platsbanken - Remote jobb i hela Sverige med flera sökord
            var searchTerms = new[] { keywords, "remote", "distans", "hemarbete" };
            
            foreach (var term in searchTerms.Take(2)) // Sök med 2 termer
            {
                var platsbankJobs = await SearchPlatsbankEnhanced(term, null, limit / 2, remote: true);
                jobs.AddRange(platsbankJobs);
            }

            // Ta bort duplicerade baserat på jobId
            jobs = jobs.GroupBy(j => ((dynamic)j).jobId)
                      .Select(g => g.First())
                      .ToList();

            _logger.LogInformation($"Hittade {jobs.Count} remote jobb från Platsbanken");

            if (jobs.Count < 15)
            {
                jobs.AddRange(GetStaticRemoteJobs());
            }

            return Ok(jobs.Take(limit));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching remote jobs");
            return Ok(GetStaticRemoteJobs());
        }
    }

    // Förbättrad Arbetsförmedlingen Platsbanken API
    private async Task<List<object>> SearchPlatsbankEnhanced(string keywords, string? regionId, int limit, bool remote = false)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Add("User-Agent", "JobTracker/1.0");

            // Använd det nya API:et med fler parametrar
            var url = $"https://jobsearch.api.jobtechdev.se/search";
            var queryParams = new List<string>
            {
                $"q={Uri.EscapeDataString(keywords)}",
                $"limit={Math.Min(limit, 100)}", // Max 100 per request
                "offset=0"
            };

            // Lägg till region om angiven (Dalarna = 3:cpyA_jJg_pGp)
            if (!string.IsNullOrEmpty(regionId))
            {
                queryParams.Add($"region={regionId}");
            }

            // För remote jobb, sök i hela Sverige
            if (remote)
            {
                queryParams.Add("remote=true");
            }

            url += "?" + string.Join("&", queryParams);

            _logger.LogInformation($"Calling Platsbanken API: {url}");

            var response = await client.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning($"Platsbanken API returned {response.StatusCode}: {errorContent}");
                return new List<object>();
            }

            var json = await response.Content.ReadAsStringAsync();
            _logger.LogInformation($"Platsbanken API Response: {json.Substring(0, Math.Min(500, json.Length))}...");

            var data = JsonSerializer.Deserialize<JsonElement>(json);

            var jobs = new List<object>();

            if (data.TryGetProperty("hits", out var hits) && hits.ValueKind == JsonValueKind.Array)
            {
                _logger.LogInformation($"Found {hits.GetArrayLength()} hits from Platsbanken");

                foreach (var hit in hits.EnumerateArray())
                {
                    try
                    {
                        var employer = "Okänt företag";
                        if (hit.TryGetProperty("employer", out var emp) && emp.TryGetProperty("name", out var empName))
                        {
                            employer = empName.GetString() ?? "Okänt företag";
                        }

                        var headline = "Okänd roll";
                        if (hit.TryGetProperty("headline", out var hl))
                        {
                            headline = hl.GetString() ?? "Okänd roll";
                        }

                        var location = "Distans";
                        if (hit.TryGetProperty("workplace_address", out var addr))
                        {
                            if (addr.TryGetProperty("municipality", out var mun))
                            {
                                location = mun.GetString() ?? "Distans";
                            }
                        }

                        var webUrl = "https://arbetsformedlingen.se/platsbanken";
                        if (hit.TryGetProperty("webpage_url", out var wu))
                        {
                            webUrl = wu.GetString() ?? webUrl;
                        }

                        var jobId = Guid.NewGuid().ToString();
                        if (hit.TryGetProperty("id", out var id))
                        {
                            jobId = id.GetString() ?? jobId;
                        }

                        jobs.Add(new
                        {
                            company = employer,
                            role = headline,
                            location = location,
                            url = webUrl,
                            source = "Platsbanken",
                            jobId = jobId,
                            publishedDate = hit.TryGetProperty("publication_date", out var pubDate) ? pubDate.GetString() : null
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error parsing job hit");
                    }
                }
            }
            else
            {
                _logger.LogWarning("No 'hits' property found in Platsbanken response or it's not an array");
            }

            return jobs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Platsbanken API");
            return new List<object>();
        }
    }

    // Gamla metoden - ta bort eller behåll som backup
    private async Task<List<object>> SearchPlatsbanken(string keywords, string? locationId, int limit, bool remote = false)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            // Platsbanken JobSearch API (v1)
            var url = $"https://jobsearch.api.jobtechdev.se/search?q={Uri.EscapeDataString(keywords)}&limit={limit}";
            
            if (!string.IsNullOrEmpty(locationId))
            {
                url += $"&region={locationId}";
            }

            if (remote)
            {
                url += "&experience=remote";
            }

            var response = await client.GetAsync(url);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Platsbanken API returned {response.StatusCode}");
                return new List<object>();
            }

            var json = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<JsonElement>(json);

            var jobs = new List<object>();

            if (data.TryGetProperty("hits", out var hits))
            {
                foreach (var hit in hits.EnumerateArray())
                {
                    jobs.Add(new
                    {
                        company = hit.GetProperty("employer").GetProperty("name").GetString() ?? "Okänt företag",
                        role = hit.GetProperty("headline").GetString() ?? "Okänd roll",
                        location = hit.TryGetProperty("workplace_address", out var addr) 
                            ? addr.TryGetProperty("municipality", out var mun) ? mun.GetString() : "Distans" 
                            : "Distans",
                        url = hit.GetProperty("webpage_url").GetString() ?? $"https://arbetsformedlingen.se/platsbanken",
                        source = "Platsbanken",
                        jobId = hit.GetProperty("id").GetString() ?? Guid.NewGuid().ToString(),
                        publishedDate = hit.TryGetProperty("publication_date", out var pubDate) ? pubDate.GetString() : null
                    });
                }
            }

            return jobs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Platsbanken API");
            return new List<object>();
        }
    }

    // Static fallback - Dalarna med fler jobb
    private List<object> GetStaticDalarnaJobs()
    {
        return new List<object>
        {
            new { company = "Region Dalarna", role = "Systemutvecklare", location = "Falun", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=systemutvecklare&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-1" },
            new { company = "Borlänge Kommun", role = "IT-utvecklare", location = "Borlänge", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=IT-utvecklare&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-2" },
            new { company = "ABB", role = "Software Engineer", location = "Ludvika", url = "https://www.linkedin.com/jobs/search/?keywords=software%20engineer&location=Ludvika%2C%20Sweden", source = "LinkedIn", jobId = "static-dalarna-3" },
            new { company = "Sogeti", role = "Systemutvecklare", location = "Borlänge", url = "https://se.indeed.com/jobs?q=systemutvecklare&l=Borl%C3%A4nge", source = "Indeed", jobId = "static-dalarna-4" },
            new { company = "CGI", role = "Java Utvecklare", location = "Borlänge", url = "https://se.indeed.com/jobs?q=java+utvecklare&l=Borl%C3%A4nge", source = "Indeed", jobId = "static-dalarna-5" },
            new { company = "Hitachi Energy", role = "Embedded Developer", location = "Ludvika", url = "https://www.linkedin.com/jobs/search/?keywords=embedded%20developer&location=Ludvika%2C%20Sweden", source = "LinkedIn", jobId = "static-dalarna-6" },
            new { company = "Knowit", role = "Frontend Developer", location = "Falun", url = "https://se.indeed.com/jobs?q=frontend+developer&l=Falun", source = "Indeed", jobId = "static-dalarna-7" },
            new { company = "Sweco", role = "BIM-utvecklare", location = "Borlänge", url = "https://se.indeed.com/jobs?q=BIM+utvecklare&l=Borl%C3%A4nge", source = "Indeed", jobId = "static-dalarna-8" },
            new { company = "Academic Work", role = "Junior Developer", location = "Borlänge", url = "https://se.indeed.com/jobs?q=junior+developer&l=Borl%C3%A4nge", source = "Indeed", jobId = "static-dalarna-9" },
            new { company = "Ericsson", role = "C++ Developer", location = "Borlänge", url = "https://www.linkedin.com/jobs/search/?keywords=c%2B%2B%20developer&location=Borl%C3%A4nge%2C%20Sweden", source = "LinkedIn", jobId = "static-dalarna-10" },
            new { company = "Accenture", role = "Cloud Engineer", location = "Falun", url = "https://www.linkedin.com/jobs/search/?keywords=cloud%20engineer&location=Falun%2C%20Sweden", source = "LinkedIn", jobId = "static-dalarna-11" },
            new { company = "TietoEVRY", role = "DevOps Engineer", location = "Borlänge", url = "https://www.linkedin.com/jobs/search/?keywords=devops%20engineer&location=Borl%C3%A4nge%2C%20Sweden", source = "LinkedIn", jobId = "static-dalarna-12" },
            new { company = "Dalarna Science Park", role = "Backend Developer", location = "Borlänge", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=backend+developer&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-13" },
            new { company = "Stora Enso", role = "Fullstack Developer", location = "Falun", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=fullstack&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-14" },
            new { company = "Teleperformance", role = "IT-tekniker", location = "Falun", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=IT-tekniker&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-15" },
            new { company = "Manpower", role = ".NET Developer", location = "Borlänge", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=.net+developer&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-16" },
            new { company = "Randstad", role = "Python Developer", location = "Falun", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=python&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-17" },
            new { company = "Falun Kommun", role = "Webbutvecklare", location = "Falun", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=webbutvecklare&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-18" },
            new { company = "Ludvika Kommun", role = "Apputvecklare", location = "Ludvika", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=apputvecklare&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-19" },
            new { company = "Avesta Kommun", role = "Digitaliseringsutvecklare", location = "Avesta", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=digital&l=3%3AcpyA_jJg_pGp", source = "Platsbanken", jobId = "static-dalarna-20" }
        };
    }

    // Static fallback - Remote med fler jobb
    private List<object> GetStaticRemoteJobs()
    {
        return new List<object>
        {
            new { company = "Spotify", role = "Backend Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=backend%20engineer%20spotify&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-1" },
            new { company = "Klarna", role = "Full Stack Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=full%20stack%20engineer%20klarna&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-2" },
            new { company = "King", role = "Game Developer", url = "https://www.linkedin.com/jobs/search/?keywords=game%20developer%20king&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-3" },
            new { company = "Ericsson", role = "Software Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=software%20engineer%20ericsson&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-4" },
            new { company = "Fortnox", role = "Cloud Developer", url = "https://se.indeed.com/jobs?q=cloud+developer+fortnox&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-5" },
            new { company = "Tink", role = "Frontend Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=frontend%20engineer%20tink&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-6" },
            new { company = "Trustly", role = "Backend Developer", url = "https://www.linkedin.com/jobs/search/?keywords=backend%20developer%20trustly&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-7" },
            new { company = "Epidemic Sound", role = "Frontend Developer", url = "https://www.linkedin.com/jobs/search/?keywords=frontend%20developer%20epidemic&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-8" },
            new { company = "Northmill", role = "Full Stack Developer", url = "https://www.linkedin.com/jobs/search/?keywords=full%20stack%20developer%20northmill&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-9" },
            new { company = "Avanza Bank", role = "Frontend Developer", url = "https://www.linkedin.com/jobs/search/?keywords=frontend%20developer%20avanza&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-10" },
            new { company = "Visma", role = ".NET Developer", url = "https://se.indeed.com/jobs?q=.net+developer+visma&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-11" },
            new { company = "Lime Technologies", role = "Full Stack Developer", url = "https://se.indeed.com/jobs?q=fullstack+developer+lime&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-12" },
            new { company = "Upsales", role = "React Developer", url = "https://se.indeed.com/jobs?q=react+developer+upsales&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-13" },
            new { company = "Mathem", role = "Backend Developer", url = "https://se.indeed.com/jobs?q=backend+developer+mathem&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-14" },
            new { company = "Webhallen", role = "E-commerce Developer", url = "https://se.indeed.com/jobs?q=ecommerce+developer+webhallen&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-15" },
            new { company = "CDON", role = "Full Stack Developer", url = "https://se.indeed.com/jobs?q=fullstack+developer+cdon&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-16" },
            new { company = "iZettle", role = "iOS Developer", url = "https://se.indeed.com/jobs?q=ios+developer+izettle&l=Sverige&remotejob=032b3046-06a3-4876-8dfd-474eb5e7ed11", source = "Indeed", jobId = "static-remote-17" },
            new { company = "TietoEVRY", role = "Cloud Engineer", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=cloud+engineer&exp=4", source = "Platsbanken", jobId = "static-remote-18" },
            new { company = "CGI Sverige", role = "Java Konsult", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=java+konsult&exp=4", source = "Platsbanken", jobId = "static-remote-19" },
            new { company = "Accenture", role = "DevOps Specialist", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=devops&exp=4", source = "Platsbanken", jobId = "static-remote-20" },
            new { company = "Netlight", role = "Fullstack Consultant", url = "https://arbetsformedlingen.se/platsbanken/annonser?q=fullstack+konsult&exp=4", source = "Platsbanken", jobId = "static-remote-21" },
            new { company = "Sharkmob", role = "Gameplay Programmer", url = "https://www.linkedin.com/jobs/search/?keywords=gameplay%20programmer%20sharkmob&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-22" },
            new { company = "Paradox Interactive", role = "Game Programmer", url = "https://www.linkedin.com/jobs/search/?keywords=game%20programmer%20paradox&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-23" },
            new { company = "Embark Studios", role = "Engine Programmer", url = "https://www.linkedin.com/jobs/search/?keywords=engine%20programmer%20embark&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-24" },
            new { company = "Starbreeze", role = "Graphics Programmer", url = "https://www.linkedin.com/jobs/search/?keywords=graphics%20programmer%20starbreeze&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-25" },
            new { company = "Telia", role = "Cloud Architect", url = "https://www.linkedin.com/jobs/search/?keywords=cloud%20architect%20telia&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-26" },
            new { company = "Telenor", role = "Backend Developer", url = "https://www.linkedin.com/jobs/search/?keywords=backend%20developer%20telenor&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-27" },
            new { company = "Axis Communications", role = "Embedded Developer", url = "https://www.linkedin.com/jobs/search/?keywords=embedded%20developer%20axis&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-28" },
            new { company = "Karma", role = "Mobile Developer", url = "https://www.linkedin.com/jobs/search/?keywords=mobile%20developer%20karma&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-29" },
            new { company = "Einride", role = "Autonomy Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=autonomy%20engineer%20einride&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-30" },
            new { company = "Zimpler", role = "Backend Engineer", url = "https://www.linkedin.com/jobs/search/?keywords=backend%20engineer%20zimpler&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-31" },
            new { company = "Mojang Studios", role = "Java Developer", url = "https://www.linkedin.com/jobs/search/?keywords=java%20developer%20mojang&location=Sweden&f_WT=2", source = "LinkedIn", jobId = "static-remote-32" }
        };
    }
}
