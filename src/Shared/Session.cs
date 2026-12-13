using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Claims;

internal static class Session
{
    public static int StudentId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static void AddSessions(this WebApplicationBuilder builder)
    {
        var keys = builder.Services.AddDataProtection().SetApplicationName("LutzPath");
        if (builder.Configuration["SessionKeys"] is string path)
            keys.PersistKeysToFileSystem(new DirectoryInfo(path));
        builder.Services.AddHttpContextAccessor();
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(options => options.Filters.Add(new OwnerCheck()));
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "LutzPath.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.SlidingExpiration = false;
                options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
                options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
            });
    }

    public static void UseSessions(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
                && context.Request.Headers["X-LutzPath"] != "1")
            {
                context.Response.StatusCode = 403;
                return;
            }
            await next();
        });
        app.UseAuthentication();
        app.UseAuthorization();
    }

    // Check bound values, whether they came from a route, query string or request body.
    private class OwnerCheck : Microsoft.AspNetCore.Mvc.Filters.ActionFilterAttribute
    {
        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            var student = context.HttpContext.User.StudentId();
            foreach (var (name, value) in context.ActionArguments)
            {
                var owner = name == "userId" ? value : value?.GetType().GetProperty("UserId")?.GetValue(value);
                if (owner is int id && id != student)
                    context.Result = new Microsoft.AspNetCore.Mvc.ForbidResult();
            }
        }
    }

    // Only attach this handler to trusted internal API clients.
    public static IHttpClientBuilder WithSession(this IHttpClientBuilder client) => client
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
        .AddHttpMessageHandler(services => new ForwardSession(services.GetRequiredService<IHttpContextAccessor>()));

    private class ForwardSession(IHttpContextAccessor accessor) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var cookie = accessor.HttpContext?.Request.Cookies["LutzPath.Session"];
            if (cookie != null) request.Headers.Add("Cookie", "LutzPath.Session=" + cookie);
            return base.SendAsync(request, token);
        }
    }
}
