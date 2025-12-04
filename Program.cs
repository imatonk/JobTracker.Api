using JobTracker.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "JobTracker API",
        Version = "v1",
        Description = "API för att bevaka och hantera jobbansökningar",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "JobTracker",
            Url = new Uri("https://github.com/yourusername/jobtracker-api")
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddAutoMapper(typeof(Program));

// Add HttpClient for API calls
builder.Services.AddHttpClient();

// Add Background Service for Job Alerts
builder.Services.AddHostedService<JobTracker.Api.Services.JobAlertService>();

var app = builder.Build();

// Configure
app.UseStaticFiles();

// Enable CORS
app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "JobTracker API v1");
        c.DocumentTitle = "JobTracker API - Documentation";
        c.InjectStylesheet("/swagger-custom.css");
        c.RoutePrefix = "swagger";
    });
}

// Redirect root to custom index page
app.MapGet("/", () => Results.Redirect("/index.html"));

app.UseHttpsRedirection();

app.UseAuthorization();
app.MapControllers();

app.Run();
