using Microsoft.AspNetCore.Components.Authorization;
using MoneySmart.Web.Components;
using MoneySmart.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped(_ => new ApiClient(new HttpClient()));

builder.Services.AddScoped<AuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<AuthStateProvider>());

builder.Services.AddAuthentication("Blazor").AddCookie("Blazor", options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 200;
        return Task.CompletedTask;
    };
});
builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
