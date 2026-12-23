using System.Security.Claims;

namespace Stewardship.Tests;

public class PresenterTests
{
    [Theory]
    [InlineData("church", "presenter", "dashboard", "Budget.Access", true)]
    [InlineData("other", "presenter", "dashboard", "Budget.Access", false)]
    [InlineData("church", "other", "dashboard", "Budget.Access", false)]
    [InlineData("church", "presenter", "other", "Budget.Access", false)]
    [InlineData("church", "presenter", "dashboard", "Other", false)]
    public void Only_the_presenter_using_the_demo_client_has_access(
        string tenant, string owner, string client, string scope, bool expected)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("tid", tenant), new Claim("oid", owner),
            new Claim("azp", client), new Claim("scp", scope)
        }, "test"));
        Assert.Equal(expected, LiveDemo.CanAccess(user, "church", "presenter", "dashboard"));
    }
}
