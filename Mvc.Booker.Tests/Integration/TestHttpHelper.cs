using System.Text.RegularExpressions;

namespace Mvc.Booker.Tests.Integration;

public static class TestHttpHelper
{
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();

        var match = Regex.Match(html, "__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"");
        if (!match.Success)
        {
            throw new InvalidOperationException("Antiforgery token not found in HTML response.");
        }

        return match.Groups["token"].Value;
    }
}
