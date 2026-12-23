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
        var result = budget.Decide(third.Id, true);
        Assert.Equal(ApprovalResult.InsufficientFunds, result);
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
        var results = await Task.WhenAll(Task.Run(() => budget.Decide(a.Id, true)),Task.Run(() => budget.Decide(b.Id, true)));
        Assert.Single(results, result => result == ApprovalResult.Approved);
        Assert.Single(results, result => result == ApprovalResult.InsufficientFunds);
        Assert.Equal(40m, budget.View().Available);
    }

    [Fact]
    public void Approval_returns_insufficient_funds_when_budget_is_exceeded()
    {
        //Arrange
        var budget = new Budget(100m);
        var craftSupplies = budget.Submit("craft supplies", 75m);
        budget.Decide(craftSupplies.Id, true);
        var snacks = budget.Submit("snacks", 50m);
        //Act
        var result = budget.Decide(snacks.Id, true);
        var snapshot = budget.View();
        //Assert
        Assert.Equal(ApprovalResult.InsufficientFunds, result);
        Assert.Equal(25m, snapshot.Available);
        var snackRequest = snapshot.Requests.Single(request => request.Id == snacks.Id);
        Assert.Equal(Status.Pending, snackRequest.Status);
    }

    [Fact]
    public void Decision_can_evaluate_a_single_expense_without_a_list()
    {
        var expense = new Expense(47, "Transportation", 50m, Status.Pending);

        Assert.Equal(ApprovalResult.Approved, Budget.EvaluateDecision(expense, 50m, true));
        Assert.Equal(ApprovalResult.InsufficientFunds, Budget.EvaluateDecision(expense, 49.99m, true));
        Assert.Equal(ApprovalResult.Declined, Budget.EvaluateDecision(expense, 0m, false));
        Assert.Equal(Status.Pending, expense.Status);
    }

    [Fact]
    public void Approval_retry_after_spending_the_last_dollar_returns_approved()
    {
        var budget = new Budget(50m);
        var expense = budget.Submit("Transportation", 50m);

        Assert.Equal(ApprovalResult.Approved, budget.Decide(expense.Id, true));
        Assert.Equal(ApprovalResult.Approved, budget.Decide(expense.Id, true));
        Assert.Throws<InvalidOperationException>(() => budget.Decide(expense.Id, false));
        Assert.Equal(0m, budget.View().Available);
        Assert.Equal(Status.Approved, Assert.Single(budget.View().Requests).Status);
    }

    [Fact]
    public void Can_decline_an_unaffordable_request_twice_without_changing_the_balance()
    {
        var budget = new Budget(100m);
        var first = budget.Submit("Craft supplies", 75m);
        var second = budget.Submit("Snacks", 50m);
        budget.Decide(first.Id, true);

        Assert.Equal(ApprovalResult.Declined, budget.Decide(second.Id, false));
        Assert.Equal(ApprovalResult.Declined, budget.Decide(second.Id, false));
        Assert.Equal(25m, budget.View().Available);
        Assert.Equal(Status.Declined, budget.View().Requests.Single(r => r.Id == second.Id).Status);
    }

    [Fact]
    public void Missing_id_leaves_the_budget_unchanged()
    {
        var budget = new Budget(100m);
        var request = budget.Submit("Snacks", 50m);

        Assert.Throws<KeyNotFoundException>(() => budget.Decide(47, true));
        Assert.Equal(request, Assert.Single(budget.View().Requests));
        Assert.Equal(100m, budget.View().Available);
    }
}
