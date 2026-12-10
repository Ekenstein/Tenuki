using Tenuki.Server;
using Tenuki.Server.Configuration;
using Tenuki.Server.Http.Routes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(Random.Shared);
builder.Services.AddRedis();
builder.Services.AddIncomingMessaging();
builder.Services.AddPresence();
builder.Services.AddTenukiSignalR(builder.Environment);
builder.Services.AddTenukiHttp();
builder.Services.AddTenukiApplication();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

AllRoutes.Register(app);

await app.RunAsync();
