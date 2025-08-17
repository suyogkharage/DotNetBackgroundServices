using BGServiceExample;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.Configure<HostOptions>(options =>
{
    // Set the timeout for graceful shutdown to 30 seconds
    options.ServicesStartConcurrently = true; // Optional: allows services to start concurrently
    options.ServicesStopConcurrently = false; // Optional: stops services sequentially
});

builder.Services.AddHostedService<HostedLifecycleServiceExample>();
builder.Services.AddHostedService<HostedServiceExample>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();
