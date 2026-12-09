// Interfața de test: servește doar fișierele statice din wwwroot.
// Pagina apelează direct cele trei API-uri din browser (vezi Cors:AllowedOrigins în configurația lor).
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
WebApplication app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.Run();
