using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddValidation();
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
});

// EF Core: register a lightweight Sqlite DB for demo purposes.
// This highlights modern EF Core usage patterns: DbContext registration,
// compiled queries, ExecuteUpdate/ExecuteDelete for server-side/bulk operations,
// and simple seeding.
builder.Services.AddDbContext<WeatherDbContext>(options =>
    options.UseSqlite("Data Source=weather.db"));

var app = builder.Build();

// Ensure database is created and seeded at startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WeatherDbContext>();
    db.Database.EnsureCreated();
    if (!db.WeatherRecords.Any())
    {
        db.WeatherRecords.AddRange(
            new WeatherRecord { Date = DateOnly.FromDateTime(DateTime.Now), TemperatureC = 20, Summary = "Mild" },
            new WeatherRecord { Date = DateOnly.FromDateTime(DateTime.Now.AddDays(1)), TemperatureC = 30, Summary = "Warm" },
            new WeatherRecord { Date = DateOnly.FromDateTime(DateTime.Now.AddDays(2)), TemperatureC = -10, Summary = "Freezing" }
        );
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast = Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");

app.MapGet("/realtime-weather", (CancellationToken cancellationToken) =>
{
    async IAsyncEnumerable<WeatherForecast> GetWeatherForcast(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var heartRate = Random.Shared.Next(60, 100);
            yield return new WeatherForecast
            (
                DateOnly.FromDateTime(DateTime.Now),
                Random.Shared.Next(-20, 55),
                summaries[Random.Shared.Next(summaries.Length)]
            );
            await Task.Delay(2000, cancellationToken);
        }
    }

    return TypedResults.ServerSentEvents(GetWeatherForcast(cancellationToken),
                                                  eventType: "rate");
})
.WithName("GetRealTimeWeatherForecast");

//
// Minimal API example demonstrating validation using:
//  - Data Annotations attributes (Range, StringLength, Required, etc.)
//  - IValidatableObject for custom / cross-field validation rules
//
app.MapPost("/weather", (CreateWeatherRequest request) =>
{
    // Standard DataAnnotations validation
    var validationResults = new List<ValidationResult>();
    var validationContext = new ValidationContext(request);
    Validator.TryValidateObject(request, validationContext, validationResults, validateAllProperties: true);

    // Explicitly invoke IValidatableObject.Validate for clarity (Validator.TryValidateObject may already call it)
    if (request is IValidatableObject validatable)
    {
        validationResults.AddRange(validatable.Validate(validationContext));
    }

    if (validationResults.Any())
    {
        // Convert ValidationResult list to the shape expected by ValidationProblemDetails
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        foreach (var vr in validationResults)
        {
            var member = vr.MemberNames?.FirstOrDefault() ?? string.Empty;
            if (!errors.TryGetValue(member, out var list))
            {
                errors[member] = new[] { vr.ErrorMessage ?? string.Empty };
            }
            else
            {
                errors[member] = list.Concat(new[] { vr.ErrorMessage ?? string.Empty }).ToArray();
            }
        }

        var problem = new ValidationProblemDetails(errors)
        {
            Title = "One or more validation errors occurred.",
            Status = StatusCodes.Status400BadRequest
        };

        return Results.ValidationProblem(problem.Errors);
    }

    // On success, return created forecast (simple example)
    var created = new WeatherForecast(DateOnly.FromDateTime(DateTime.Now.AddDays(1)), request.TemperatureC, request.Summary);
    var location = $"/weather/{DateOnly.FromDateTime(DateTime.Now.AddDays(1)):yyyy-MM-dd}";

    return Results.Created(location, created);
})
.WithName("CreateWeatherForecast");

//
// EF Core feature demonstration endpoints
//

// Get all records from the EF Core-backed store
app.MapGet("/ef/weather", async (WeatherDbContext db) =>
{
    var all = await db.WeatherRecords.OrderBy(w => w.Date).ToListAsync();
    return Results.Ok(all);
})
.WithName("GetAllEfWeather");

// Create a record via EF Core
app.MapPost("/ef/weather", async (WeatherRecordCreate dto, WeatherDbContext db) =>
{
    var entity = new WeatherRecord
    {
        Date = dto.Date,
        TemperatureC = dto.TemperatureC,
        Summary = dto.Summary
    };
    db.WeatherRecords.Add(entity);
    await db.SaveChangesAsync();
    return Results.Created($"/ef/weather/{entity.Id}", entity);
})
.WithName("CreateEfWeather");

// Demonstrate server-side bulk update using ExecuteUpdateAsync
app.MapPost("/ef/weather/bulk-increment", async (int incrementBy, WeatherDbContext db) =>
{
    // This runs entirely on the database server and avoids loading entities into memory.
    var affected = await db.WeatherRecords
        .Where(w => w.Date >= DateOnly.FromDateTime(DateTime.Now))
        .ExecuteUpdateAsync(s => s.SetProperty(w => w.TemperatureC, w => w.TemperatureC + incrementBy));

    return Results.Ok(new { affected });
})
.WithName("BulkIncrementTemperature");

// Demonstrate server-side bulk delete using ExecuteDeleteAsync
app.MapDelete("/ef/weather/cleanup", async (WeatherDbContext db) =>
{
    // Remove historical rows that are older than 30 days - performed server-side
    var cutoff = DateOnly.FromDateTime(DateTime.Now.AddDays(-30));
    var deleted = await db.WeatherRecords
        .Where(w => w.Date < cutoff)
        .ExecuteDeleteAsync();

    return Results.Ok(new { deleted });
})
.WithName("BulkDeleteOldRecords");

// Demonstrate a compiled query for repeatable high?performance queries.
// Compiled queries reduce query preparation overhead for hot paths.
var compiledBySummary = EF.CompileQuery((WeatherDbContext context, string summary) =>
    context.WeatherRecords.Where(w => w.Summary == summary));

app.MapGet("/ef/weather/compiled/{summary}", (string summary, WeatherDbContext db) =>
{
    // The compiled query is executed synchronously here and returns an IQueryable-like result.
    var result = compiledBySummary(db, summary).ToList();
    return Results.Ok(result);
})
.WithName("CompiledQueryBySummary");

app.Run();

internal record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

// Request DTO that demonstrates both Data Annotations and IValidatableObject
internal class CreateWeatherRequest : IValidatableObject
{
    // Data annotation applied to property
    [Range(-100, 60, ErrorMessage = "TemperatureC must be between -100 and 60.")]
    public int TemperatureC { get; set; }

    [StringLength(100, ErrorMessage = "Summary cannot exceed 100 characters.")]
    public string? Summary { get; set; }

    // Cross-field / custom validation implemented via IValidatableObject
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Example rule: when temperature is extreme, Summary becomes required
        if (TemperatureC >= 50 && string.IsNullOrWhiteSpace(Summary))
        {
            yield return new ValidationResult(
                "Summary is required for extreme high temperatures (>= 50).",
                new[] { nameof(Summary) });
        }

        // Example rule: disallow an exact nonsensical combination
        if (TemperatureC <= -50 && !string.IsNullOrEmpty(Summary) && Summary.Contains("sunny", StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Summary 'sunny' is inconsistent with extremely low temperatures.",
                new[] { nameof(Summary), nameof(TemperatureC) });
        }
    }
}

// EF Core: Domain model and supporting DTOs
internal class WeatherRecord
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public int TemperatureC { get; set; }
    public string? Summary { get; set; }

    // Computed property that is not mapped by default (kept for convenience)
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}

internal class WeatherRecordCreate
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public int TemperatureC { get; set; }
    public string? Summary { get; set; }
}

internal class WeatherDbContext : DbContext
{
    public WeatherDbContext(DbContextOptions<WeatherDbContext> options) : base(options) { }

    public DbSet<WeatherRecord> WeatherRecords { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Map DateOnly with value converter for providers that don't support it natively
        modelBuilder.Entity<WeatherRecord>().Property(w => w.Date)
            .HasConversion(
                d => d.ToDateTime(TimeOnly.MinValue),
                dt => DateOnly.FromDateTime(dt));

        // Example: configure index for hot query paths
        modelBuilder.Entity<WeatherRecord>()
            .HasIndex(w => w.Summary);

        base.OnModelCreating(modelBuilder);
    }
}