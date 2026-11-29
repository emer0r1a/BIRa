using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using BIRa.Components;
using BIRa.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Supabase. Put your project URL and anon (public) key in wwwroot/appsettings.json.
// Never put the service_role key here: it would be visible to every visitor.
var url = builder.Configuration["Supabase:Url"]!;
var key = builder.Configuration["Supabase:Key"]!;
builder.Services.AddSingleton<LocalStorageSessionHandler>();
builder.Services.AddSingleton(sp => new Supabase.Client(url, key, new Supabase.SupabaseOptions
{
    AutoConnectRealtime = false,
    SessionHandler = sp.GetRequiredService<LocalStorageSessionHandler>(),
}));

builder.Services.AddScoped<AuthState>();
builder.Services.AddScoped<IAuthService, SupabaseAuthService>();
builder.Services.AddScoped<WorkspaceState>();
builder.Services.AddScoped<CommunityState>();
builder.Services.AddScoped<NotificationState>();
builder.Services.AddScoped<AdminState>();
builder.Services.AddSingleton<ThemeState>();

await builder.Build().RunAsync();
