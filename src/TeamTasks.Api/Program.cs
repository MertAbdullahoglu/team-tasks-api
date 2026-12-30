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
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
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
