using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MojaMesara.Infrastructure.HttpClients.Extensions;
using MojaMesara.UI;
using MojaMesara.UI.Extensions;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddSingleton(TimeProvider.System);

// The API serves this client, so the API base address is the page's own origin.
builder.Services.AddApiClients(new Uri(builder.HostEnvironment.BaseAddress));
builder.Services.AddUiServices();

await builder.Build().RunAsync();
