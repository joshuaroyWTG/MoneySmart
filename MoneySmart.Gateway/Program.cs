using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// routes are in appsettings.json
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // keep auth limits higher since login/register hit this
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 10;
    });

    options.AddSlidingWindowLimiter("sliding", opt =>
    {
        opt.PermitLimit = 50;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.SegmentsPerWindow = 6;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 5;
    });
});

builder.Services.AddHealthChecks()
    .AddUrlGroup(new Uri("http://localhost:5101/health"), name: "auth-service", tags: ["services"])
    .AddUrlGroup(new Uri("http://localhost:5102/health"), name: "transactions-service", tags: ["services"])
    .AddUrlGroup(new Uri("http://localhost:5103/health"), name: "budgets-service", tags: ["services"]);

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseRateLimiter();
app.MapReverseProxy();
app.MapHealthChecks("/health");

app.MapGet("/", () => Results.Ok(new
{
    service = "MoneySmart API Gateway",
    version = "1.0.0",
    endpoints = new
    {
        auth = "/api/auth",
        transactions = "/api/transactions",
        budgets = "/api/budgets",
        health = "/health"
    }
}));

app.Run();
