using System.Text.Json.Serialization;
using Stewardship;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// Never expose the unauthenticated local demo when running on Azure App Service.
bool live = builder.Configuration.GetValue<bool>("Demo:Live")
    || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID"));
if (live) LiveDemo.AddAuthentication(builder);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<StewardshipDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("Stewardship") ?? throw new InvalidOperationException( "Stewardship connection string is missing.");
    // Do not automatically replay an INSERT after an ambiguous network error.
    if (live) options.UseSqlServer(connectionString);
    else options.UseAzureSql(connectionString);
});

if (!live)
{
    var budget = new Budget(2000.00m);
    budget.Submit("Craft supplies", 428.15m);
    builder.Services.AddSingleton(budget);
}

var app = builder.Build();
if (live)
{
    LiveDemo.Map(app);
    app.Run();
    return;
}
app.UseDefaultFiles();
app.UseStaticFiles();

// Similar to app.get in Express. ASP.NET supplies the registered Budget instance.
app.MapGet("/api/budget", (Budget budget) => budget.View());

if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/churches", async (StewardshipDbContext db) =>
    {
        return await db.Churches.AsNoTracking().ToListAsync();
    });

    app.MapPost("/api/churches", async (
        NewChurch input,
        StewardshipDbContext db) =>
    {
        if (string.IsNullOrWhiteSpace(input.Name)
            || input.Name.Trim().Length > 100)
        {
            return Results.BadRequest(new
            {
                error = "Enter a church name between 1 and 100 characters."
            });
        }

        var church = new Church { Name = input.Name.Trim() };

        db.Churches.Add(church);

        await db.SaveChangesAsync();

        return Results.Created($"/api/churches/{church.Id}", church);
    });
}
app.MapPost("/api/requests", (NewRequest input, Budget budget) =>
{
    try
    {
        return Results.Ok(budget.Submit(input.Purpose, input.Amount));
    }
    catch (ArgumentException error)
    {
        return Results.BadRequest(new { error = error.Message });
    }
});

app.MapPost("/api/requests/{id:int}/decision", (int id, Decision input, Budget budget) =>
{
    // A missing choice must never silently turn into a decline.
    if (input.Approve is not bool approve)
        return Results.BadRequest(new { error = "Choose approve or decline." });
    try
    {
        var result = budget.Decide(id, approve);
        if (result == ApprovalResult.InsufficientFunds)
        {
            return Results.Conflict(new { error = "This request exceeds the remaining budget." });
        }
        return Results.Ok(result);
    }
    catch (KeyNotFoundException error)
    {
        return Results.NotFound(new { error = error.Message });
    }
    catch (InvalidOperationException error)
    {
        return Results.Conflict(new { error = error.Message });
    }
});

var port = builder.Configuration.GetValue<int>("StewardshipPort", 5186);
app.Run($"http://127.0.0.1:{port}");
