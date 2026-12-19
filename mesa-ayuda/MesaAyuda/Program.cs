using MesaAyuda.Components;
using MesaAyuda.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<CategoriaService>();
builder.Services.AddScoped<TecnicoService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<ReporteService>();

var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.Run();
