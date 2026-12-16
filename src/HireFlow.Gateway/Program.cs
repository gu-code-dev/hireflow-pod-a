// YARP reverse proxy is added in the integration milestone (see GITHUB_ISSUES.md).
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok("ok"));

app.Run();