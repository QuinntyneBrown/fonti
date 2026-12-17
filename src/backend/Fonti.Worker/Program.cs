// Campaigns and scheduled jobs run here (L2-018, L2-044). The workers arrive in later slices.
var builder = Host.CreateApplicationBuilder(args);

var host = builder.Build();
host.Run();
