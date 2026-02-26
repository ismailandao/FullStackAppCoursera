using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ClientApp;
using ClientApp.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// HTTP Client configuration
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("http://localhost:5245") });

// Register services
builder.Services.AddSingleton<IClientCacheService, ClientCacheService>();
builder.Services.AddScoped<ProductService>();

await builder.Build().RunAsync();
