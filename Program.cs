using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using FamilyBuilder;
using FamilyBuilder.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddLocalization();
builder.Services.AddSingleton<LocalizationService>();
builder.Services.AddSingleton<FamilyTreeService>();
builder.Services.AddSingleton<TreeLayoutService>();

var host = builder.Build();
var loc = host.Services.GetRequiredService<LocalizationService>();

try
{
    var js = host.Services.GetRequiredService<IJSRuntime>();
    var savedLang = await js.InvokeAsync<string?>("familyTreeInterop.loadLocal", "family_builder_lang");
    loc.SetLanguage(savedLang == "id" ? "id" : "en");
}
catch
{
    loc.SetLanguage("en");
}

await host.RunAsync();
