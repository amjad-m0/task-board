using Microsoft.EntityFrameworkCore;

namespace TaskBoard.Api;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public async Task SeedAsync(bool demo)
    {
        await Database.EnsureCreatedAsync();
        // Sample cards are only for trying the app out. They are made up.
        if (demo && !await Tasks.AnyAsync())
        {
            var rows = new (string, string, Status, Priority)[]
            {
                ("Plan the sprint", "List what fits in two weeks", Status.Todo, Priority.Medium),
                ("Write API docs", "Describe the endpoints in the README", Status.Todo, Priority.Low),
                ("Fix login redirect", "Users land on a blank page after sign-in", Status.Todo, Priority.High),
                ("Build the board column component", "Cards, counts and an add button", Status.Doing, Priority.High),
                ("Add integration tests", "Cover create, move and delete", Status.Doing, Priority.Medium),
                ("Set up the project", "API, database and Angular app", Status.Done, Priority.Medium),
                ("Choose colors and fonts", null!, Status.Done, Priority.Low),
            };
            var pos = new Dictionary<Status, int>();
            foreach (var (title, desc, status, prio) in rows)
            {
                pos[status] = pos.GetValueOrDefault(status);
                Tasks.Add(new TaskItem { Title = title, Description = desc, Status = status, Priority = prio, Position = pos[status]++ });
            }
            await SaveChangesAsync();
        }
    }
}
