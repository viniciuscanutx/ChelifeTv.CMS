using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace XerifeTv.CMS.Shared.Filters;

// Exige o header X-Api-Key igual a SecuritySettings:AppApiKey (chave fixa do app Android)
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireAppApiKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expectedKey = configuration["SecuritySettings:AppApiKey"];
        var receivedKey = context.HttpContext.Request.Headers[HeaderName].ToString();

        if (IsValidKey(expectedKey, receivedKey))
            return;

        // Corpo JSON evita o redirect do UseStatusCodePages para a tela de login
        context.Result = new JsonResult(new { message = "API key inválida ou ausente." })
        {
            StatusCode = StatusCodes.Status401Unauthorized
        };
    }

    private static bool IsValidKey(string? expectedKey, string receivedKey)
    {
        if (string.IsNullOrWhiteSpace(expectedKey) || string.IsNullOrEmpty(receivedKey))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedKey),
            Encoding.UTF8.GetBytes(receivedKey));
    }
}
