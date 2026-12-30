using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Data;
using TeamTasks.Api.Errors;
using TeamTasks.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ReportService>();

// Enums are sent and received as text, for example "Manager" instead of 1.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(allowIntegerValues: false)));

// All errors are returned in the same format (ProblemDetails).
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddOpenApi();

var app = builder.Build();

// Creates the database and the four initial users on the first run.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // "dotnet run -- seed" adds sample tasks and exits without starting the API.
    if (args.Contains("seed"))
    {
        SampleDataSeeder.AddTasks(db, count: 10_000);
        Console.WriteLine($"Sample tasks added. Total tasks: {db.Tasks.Count()}");
        return;
    }
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Only API addresses need a user. The OpenAPI document stays open.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api"),
    api => api.UseMiddleware<CurrentUserMiddleware>());

app.MapControllers();

app.Run();
