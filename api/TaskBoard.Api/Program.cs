using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api;

var builder = WebApplication.CreateBuilder(args);

var conn = builder.Configuration.GetConnectionString("Default") ?? "Data Source=taskboard.db";
builder.Services.AddDbContext<AppDb>(o => o.UseSqlite(conn));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var demo = app.Configuration.GetValue<bool>("SeedDemoData");
    await scope.ServiceProvider.GetRequiredService<AppDb>().SeedAsync(demo);
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");

api.MapGet("/tasks", (AppDb db) =>
    db.Tasks.OrderBy(t => t.Status).ThenBy(t => t.Position).ToListAsync());

api.MapPost("/tasks", async (AppDb db, TaskInput input) =>
{
    var error = Validate(input);
    if (error is not null) return Results.BadRequest(error);
    var count = await db.Tasks.CountAsync(t => t.Status == Status.Todo);
    var t = new TaskItem
    {
        Title = input.Title!.Trim(),
        Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
        Priority = input.Priority,
        Status = Status.Todo,
        Position = count
    };
    db.Tasks.Add(t);
    await db.SaveChangesAsync();
    return Results.Created($"/api/tasks/{t.Id}", t);
});

api.MapPut("/tasks/{id:int}", async (AppDb db, int id, TaskInput input) =>
{
    var t = await db.Tasks.FindAsync(id);
    if (t is null) return Results.NotFound();
    var error = Validate(input);
    if (error is not null) return Results.BadRequest(error);
    t.Title = input.Title!.Trim();
    t.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
    t.Priority = input.Priority;
    await db.SaveChangesAsync();
    return Results.Ok(t);
});

// Move a card to a column at a given index. Both columns are renumbered 0..n-1.
api.MapPost("/tasks/{id:int}/move", async (AppDb db, int id, MoveInput move) =>
{
    var t = await db.Tasks.FindAsync(id);
    if (t is null) return Results.NotFound();
    if (!Enum.IsDefined(move.Status)) return Results.BadRequest("Unknown column.");

    var from = t.Status;
    var target = await db.Tasks.Where(x => x.Status == move.Status && x.Id != id)
        .OrderBy(x => x.Position).ToListAsync();
    var index = Math.Clamp(move.Index, 0, target.Count);
    t.Status = move.Status;
    target.Insert(index, t);
    for (var i = 0; i < target.Count; i++) target[i].Position = i;

    if (from != move.Status)
    {
        var source = await db.Tasks.Where(x => x.Status == from && x.Id != id).OrderBy(x => x.Position).ToListAsync();
        for (var i = 0; i < source.Count; i++) source[i].Position = i;
    }
    await db.SaveChangesAsync();
    return Results.Ok(t);
});

api.MapDelete("/tasks/{id:int}", async (AppDb db, int id) =>
{
    var t = await db.Tasks.FindAsync(id);
    if (t is null) return Results.NotFound();
    var status = t.Status;
    db.Tasks.Remove(t);
    await db.SaveChangesAsync();
    var rest = await db.Tasks.Where(x => x.Status == status).OrderBy(x => x.Position).ToListAsync();
    for (var i = 0; i < rest.Count; i++) rest[i].Position = i;
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapFallbackToFile("index.html");
app.Run();

static string? Validate(TaskInput i)
{
    if (string.IsNullOrWhiteSpace(i.Title)) return "Title is required.";
    if (i.Title.Trim().Length > 80) return "Title is too long (max 80).";
    if (i.Description is { Length: > 400 }) return "Description is too long (max 400).";
    return null;
}

public partial class Program;
