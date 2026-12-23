using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

namespace Stewardship;

// One presenter, one fictional budget. These are never chosen by a browser parameter.
public static class LiveDemo
{
    private const int BudgetId = 1;
    private const int ChurchId = 1;

    public static bool CanAccess(ClaimsPrincipal user, string tenant, string owner, string client) =>
        user.HasClaim("tid", tenant) && user.HasClaim("oid", owner) && user.HasClaim("azp", client)
        && user.FindFirstValue("scp")?.Split(' ').Contains("Budget.Access") == true;

    public static void AddAuthentication(WebApplicationBuilder builder)
    {
        string Required(string name) => Guid.Parse(builder.Configuration["Demo:" + name]
            ?? throw new InvalidOperationException($"Missing Demo:{name}")).ToString();
        var tenant = Required("TenantId");
        var owner = Required("OwnerId");
        var client = Required("ClientId");
        var audience = Required("Audience");
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = $"https://login.microsoftonline.com/{tenant}/v2.0";
                options.Audience = audience;
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
            });
        builder.Services.AddAuthorizationBuilder().AddPolicy("Presenter", policy =>
            policy.RequireAuthenticatedUser()
                .RequireAssertion(ctx => CanAccess(ctx.User, tenant, owner, client)));
    }

    public static void Map(WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers.CacheControl = "private, no-store";
            await next();
        });
        app.UseAuthentication();
        app.UseAuthorization();
        var api = app.MapGroup("/api").RequireAuthorization("Presenter");
        api.MapGet("/budget", Read);
        api.MapPost("/requests", Submit);
        api.MapPost("/requests/{id:int}/decision", Decide);
    }

    private static IQueryable<DemoBudget> Current(StewardshipDbContext db) =>
        db.DemoBudgets.Where(b => b.Id == BudgetId && b.ChurchId == ChurchId);

    private static async Task<IResult> Read(StewardshipDbContext db, CancellationToken ct)
    {
        var budget = await Current(db).AsNoTracking().Include(b => b.Requests).SingleAsync(ct);
        var reserved = budget.Requests.Where(r => r.Status == Status.Approved).Sum(r => r.Amount);
        return Results.Ok(new
        {
            budget.Limit, reserved, available = budget.Limit - reserved, budget.Version,
            requests = budget.Requests.OrderBy(r => r.Id).Select(r => r.Snapshot())
        });
    }

    private static async Task<IResult> Submit(NewRequest input, StewardshipDbContext db, CancellationToken ct)
    {
        var budget = await Current(db).AsNoTracking().SingleAsync(ct);
        string purpose;
        try { purpose = Budget.ValidateSubmission(input.Purpose, input.Amount, budget.Limit); }
        catch (ArgumentException e) { return Results.BadRequest(new { error = e.Message }); }
        var expense = new DemoExpense
        {
            DemoBudgetId = budget.Id, Purpose = purpose, Amount = input.Amount, Status = Status.Pending
        };
        db.DemoExpenses.Add(expense);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/requests/{expense.Id}", expense.Snapshot());
    }

    private static IResult Changed() => Results.Conflict(new
    {
        error = "The budget changed. Review the updated balance before deciding again."
    });

    private static async Task<IResult> Decide(int id, Decision input, StewardshipDbContext db, CancellationToken ct)
    {
        if (input.Approve is not bool approve)
            return Results.BadRequest(new { error = "Choose approve or decline." });

        var budget = await Current(db).SingleAsync(ct);
        var expenses = db.DemoExpenses.Where(r => r.DemoBudgetId == budget.Id);
        var expense = await expenses.SingleOrDefaultAsync(r => r.Id == id, ct);
        if (expense is null) return Results.NotFound(new { error = "Request not found." });

        var available = budget.Limit;
        if (approve && expense.Status == Status.Pending)
        {
            if (input.BudgetVersion != budget.Version) return Changed();
            available -= await expenses.Where(r => r.Status == Status.Approved).SumAsync(r => r.Amount, ct);
        }
        ApprovalResult result;
        try { result = Budget.EvaluateDecision(expense.Snapshot(), available, approve); }
        catch (InvalidOperationException e) { return Results.Conflict(new { error = e.Message }); }
        if (result == ApprovalResult.InsufficientFunds)
            return Results.Conflict(new { error = "This request exceeds the remaining budget." });
        if (expense.Status != Status.Pending) return Results.Ok(result);

        expense.Status = approve ? Status.Approved : Status.Declined;
        // SaveChanges commits both writes together. Competing approvals share a version.
        if (approve) budget.Version++;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return Changed(); }
        return Results.Ok(result);
    }
}
