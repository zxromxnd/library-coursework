using System.Net;
using System.Net.Http.Json;
using Library.Api.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
namespace Library.Tests;

public class ApiTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    public Task InitializeAsync() => fixture.Reset();
    public Task DisposeAsync() => Task.CompletedTask;
    [Fact] public async Task Http_workflow_and_constraint_errors()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Library", fixture.Connection);
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        var edition = new NewEdition("Тест", "uk", 2000, [new("Автор", null, null)], [501]);
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/editions", edition)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/editions", edition)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/readers", new NewReader("Олена", "Коваль", "bad"))).StatusCode);
        var reader = await client.PostAsJsonAsync("/readers", new NewReader("Олена", "Коваль", "+380501234567"));
        Assert.Equal(HttpStatusCode.Created, reader.StatusCode);
        var issue = new IssueRequest(1, [501], new(2026,11,1), new(2026,11,15));
        var response = await client.PostAsJsonAsync("/loans", issue);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var loans = (await response.Content.ReadFromJsonAsync<LoanView[]>())!;
        Assert.Single(loans);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/loans", issue)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/copies?title=Тест&availableOnly=false&page=1&size=20")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/readers/1/loans")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/loans/{loans[0].Id}/return", new ReturnRequest(new(2026,11,5)))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync("/editions/1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync("/editions/999")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/reports/popularity?from=2026-11-01&to=2026-11-30")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/copies?size=0")).StatusCode);
    }
}
