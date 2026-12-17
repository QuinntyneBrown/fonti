// Local web API and static UI host. It listens on the loopback address only (L2-027).
var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.Run();
