using Microsoft.Extensions.FileProviders;
using Scalar.AspNetCore;
using System.Globalization;
using XerifeTv.CMS.Shared.Database.MongoDB;
using XerifeTv.CMS.Modules.WatchParty;
using XerifeTv.CMS.Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Evita o uso de FileSystemWatcher (inotify) para o wwwroot: em ambientes como o Render,
// o limite de instâncias inotify do container estoura e derruba o app com 500 ao renderizar
// tags com asp-append-version. O wwwroot não muda em runtime, então polling é seguro aqui.
builder.Environment.WebRootFileProvider = new PhysicalFileProvider(builder.Environment.WebRootPath)
{
	UsePollingFileWatcher = true,
	UseActivePolling = false
};

var defaultCulture = new CultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
CultureInfo.DefaultThreadCurrentUICulture = defaultCulture;

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var authApiAllowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
	options.AddPolicy("AllowAnyOrigin", builder =>
	{
		builder
			   .AllowAnyOrigin()
			   .AllowAnyMethod()
			   .AllowAnyHeader();
	});

	options.AddPolicy("AuthApi", policy =>
	{
		policy
			   .WithOrigins(authApiAllowedOrigins)
			   .AllowAnyMethod()
			   .AllowAnyHeader()
			   .AllowCredentials();
	});
});

builder.Services.Configure<DBSettings>(
	builder.Configuration.GetSection("MongoDBConfig"));

builder.Services.AddConfiguration(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
	app.Urls.Add("http://*:80");
	app.UseHsts();
}

app.UseStatusCodePages(context =>
{
	var response = context.HttpContext.Response;
    var path = context.HttpContext.Request.Path;
    if (path.StartsWithSegments("/Api/Profile") || path.StartsWithSegments("/Api/Reviews") || path.StartsWithSegments("/Api/Friends")
        || path.StartsWithSegments("/hubs"))
        return Task.CompletedTask;

	if (response.StatusCode == 401)
	{
		var originalUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
		response.Redirect($"/Users/RefreshSession?successRedirectUrl={originalUrl}");
	}

	if (response.StatusCode == 403)
		response.Redirect("/Users/UserUnauthorized");

	if (response.StatusCode == 404)
		response.Redirect("/");

	return Task.CompletedTask;
});

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("AllowAnyOrigin");

app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger(options =>
{
	options.RouteTemplate = "openapi/{documentName}.json";
});

app.MapScalarApiReference("/Api", options =>
{
	options
		.WithTitle("Content API")
		.WithTheme(ScalarTheme.Moon)
		.WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.Axios);
});

// Endpoint leve para o keep-alive do Render
app.MapMethods("/health", ["GET", "HEAD"], () => Results.Text("ok")).AllowAnonymous();

// Assistir Junto: o cliente manda credenciais, por isso a política AuthApi (a global aceita qualquer origem sem credencial)
app.MapHub<WatchPartyHub>("/hubs/watch-party").RequireCors("AuthApi");

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();