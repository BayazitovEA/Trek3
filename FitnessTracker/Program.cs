using FitnessTracker.Components;
using FitnessTracker.Data;
using FitnessTracker.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var path = builder.Configuration["Tracker:Database"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data", "fitness.db");
builder.Services.AddSingleton(new FitnessRepository(path));
builder.Services.AddScoped<Tracker>();

var app = builder.Build();
app.Services.GetRequiredService<FitnessRepository>().Initialize();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error", createScopeForErrors: true);

app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
