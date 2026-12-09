using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskBoard.Tests;

public class ApiTests : IClassFixture<ApiTests.Factory>
{
    public class Factory : WebApplicationFactory<Program>
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), $"tb-{Guid.NewGuid():N}.db");
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={_file}");
    }

    private readonly HttpClient _http;
    public ApiTests(Factory f) => _http = f.CreateClient();

    private async Task<int> Create(string title, string priority = "Medium")
    {
        var res = await _http.PostAsJsonAsync("/api/tasks", new { title, priority });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private async Task<List<(int Id, string Status, int Position)>> All()
    {
        var list = await _http.GetFromJsonAsync<JsonElement>("/api/tasks");
        return list.EnumerateArray()
            .Select(t => (t.GetProperty("id").GetInt32(), t.GetProperty("status").GetString()!, t.GetProperty("position").GetInt32()))
            .ToList();
    }

    [Fact]
    public async Task New_tasks_start_in_todo_in_order()
    {
        var a = await Create("First");
        var b = await Create("Second");
        var todo = (await All()).Where(t => t.Status == "Todo").OrderBy(t => t.Position).Select(t => t.Id).ToList();
        Assert.True(todo.IndexOf(a) < todo.IndexOf(b));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Empty_title_is_rejected(string title)
    {
        var res = await _http.PostAsJsonAsync("/api/tasks", new { title, priority = "Low" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Move_to_another_column_renumbers_both_columns()
    {
        var a = await Create("A");
        var b = await Create("B");
        var c = await Create("C");

        var res = await _http.PostAsJsonAsync($"/api/tasks/{b}/move", new { status = "Doing", index = 0 });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var all = await All();
        Assert.Equal("Doing", all.Single(t => t.Id == b).Status);
        var todo = all.Where(t => t.Status == "Todo").OrderBy(t => t.Position).ToList();
        Assert.Equal(Enumerable.Range(0, todo.Count), todo.Select(t => t.Position));
        Assert.Contains(todo, t => t.Id == a);
        Assert.Contains(todo, t => t.Id == c);
    }

    [Fact]
    public async Task Move_inside_a_column_changes_order()
    {
        var ids = new List<int>();
        foreach (var n in new[] { "x1", "x2", "x3" }) ids.Add(await Create(n));
        await _http.PostAsJsonAsync($"/api/tasks/{ids[2]}/move", new { status = "Done", index = 0 });
        await _http.PostAsJsonAsync($"/api/tasks/{ids[0]}/move", new { status = "Done", index = 0 });

        var done = (await All()).Where(t => t.Status == "Done").OrderBy(t => t.Position).Select(t => t.Id).ToList();
        Assert.Equal(new[] { ids[0], ids[2] }, done);
    }

    [Fact]
    public async Task Delete_removes_task_and_missing_returns_404()
    {
        var id = await Create("Temporary");
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.DeleteAsync($"/api/tasks/{id}")).StatusCode);
        Assert.DoesNotContain(await All(), t => t.Id == id);
    }

    [Fact]
    public async Task Update_changes_title_and_priority()
    {
        var id = await Create("Old title", "Low");
        var res = await _http.PutAsJsonAsync($"/api/tasks/{id}", new { title = "New title", description = "More detail", priority = "High" });
        var t = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("New title", t.GetProperty("title").GetString());
        Assert.Equal("High", t.GetProperty("priority").GetString());
    }
}
