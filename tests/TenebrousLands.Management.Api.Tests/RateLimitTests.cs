using System.Net;
using System.Net.Http.Json;
using TenebrousLands.Management.Api.Admin;

namespace TenebrousLands.Management.Api.Tests;

/// <summary>
/// Uses up the sign-in and guest limits, so it has a factory of its own: the test server's requests all share one
/// address, and in a shared factory the other tests could no longer sign in.
/// </summary>
public class RateLimitTests(FishApiFactory api) : IClassFixture<FishApiFactory>
{
    [Fact]
    public async Task Sign_in_attempts_past_the_limit_get_429()
    {
        var client = api.CreateClient();
        var wrongPassword = new AdminLogin(FishApiFactory.AdminUsername, "not-the-password");

        for (var attempt = 1; attempt <= AdminSignIn.SignInsPerMinute; attempt++)
        {
            var allowed = await client.PostAsJsonAsync("/admin/login", wrongPassword);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }
        var refused = await client.PostAsJsonAsync("/admin/login", wrongPassword);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }

    [Fact]
    public async Task Guest_visits_past_the_limit_get_429()
    {
        var client = api.CreateClient();

        for (var visit = 1; visit <= AdminSignIn.GuestVisitsPerMinute; visit++)
        {
            var allowed = await client.PostAsync("/admin/guest", null);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }
        var refused = await client.PostAsync("/admin/guest", null);

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
    }
}
