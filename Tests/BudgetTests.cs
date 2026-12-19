namespace Stewardship.Tests;

public class BudgetTests
{
    [Fact]
    public void Only_approval_reserves_funds_and_a_retry_does_not_charge_twice()
    {
        var budget = new Budget(2000m);
        var request = budget.Submit("Craft supplies", 428.15m);
        Assert.Equal(2000m, budget.View().Available);

        budget.Decide(request.Id, true);
        budget.Decide(request.Id, true);

        Assert.Equal(428.15m, budget.View().Reserved);
        Assert.Equal(1571.85m, budget.View().Available);
    }

    [Fact]
    public void Declining_is_final_and_leaves_funds_available()
    {
        var budget = new Budget(10m);
        var request = budget.Submit("Paint", 8m);
        budget.Decide(request.Id, false);
        Assert.Throws<InvalidOperationException>(() => budget.Decide(request.Id, true));
        Assert.Equal(10m, budget.View().Available);
    }

    [Fact]
    public void Can_reserve_the_last_cent_but_no_more()
    {
        var budget = new Budget(1m);
        var first = budget.Submit("Paper", 0.99m);
        var second = budget.Submit("Ink", 0.01m);
        var third = budget.Submit("Glue", 0.01m);
        budget.Decide(first.Id, true);
        budget.Decide(second.Id, true);
        Assert.Equal(0m, budget.View().Available);
        Assert.Throws<InvalidOperationException>(() => budget.Decide(third.Id, true));
        Assert.Equal(Status.Pending, budget.View().Requests.Last().Status);
    }

    [Theory]
    [InlineData(" ", "2")]
    [InlineData("Paint", "0")]
    [InlineData("Paint", "-1")]
    [InlineData("Paint", "1.001")]
    [InlineData("Paint", "10.01")]
    public void Rejects_invalid_requests(string purpose, string amount)
    {
        var budget = new Budget(10m);
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Throws<ArgumentException>(() => budget.Submit(purpose, value));
        Assert.Empty(budget.View().Requests);
    }

    [Fact]
    public async Task Concurrent_approvals_cannot_exceed_the_budget()
    {
        var budget = new Budget(100m);
        var a = budget.Submit("Snacks", 60m);
        var b = budget.Submit("Markers", 60m);
        bool Approve(Expense request)
        {
            try { budget.Decide(request.Id, true); return true; }
            catch (InvalidOperationException) { return false; }
        }
        var results = await Task.WhenAll(Task.Run(() => Approve(a)), Task.Run(() => Approve(b)));
        Assert.Single(results, approved => approved);
        Assert.Equal(40m, budget.View().Available);
    }
}
