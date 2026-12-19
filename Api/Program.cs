using System.Text.Json.Serialization;
using Stewardship;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// One shared budget, seeded with an example request each time the app starts.
var budget = new Budget(2000.00m);
budget.Submit("Craft supplies", 428.15m);
builder.Services.AddSingleton(budget);

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

// Similar to app.get in Express. ASP.NET supplies the registered Budget instance.
app.MapGet("/api/budget", (Budget budget) => budget.View());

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
        return Results.Ok(budget.Decide(id, approve));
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

app.Run("http://127.0.0.1:5186");

record NewRequest(string? Purpose, decimal Amount);
record Decision(bool? Approve);
