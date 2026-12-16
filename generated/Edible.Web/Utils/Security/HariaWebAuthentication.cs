// HARIA-WEB GENERATED sha256:1bbc1199bbb0b0921c2c9aefcce6b2dd6159440ee614ac7a88bab3b3c0329661
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Edible.Web.Utils.Security;

public static partial class HariaWebAuthentication
{
    public static async Task SignInAsync(HttpContext context, string domainClass, object identifier, object? serverEntity = null)
    {
        var id = Convert.ToString(identifier, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, domainClass + ":" + id),
            new(ClaimTypes.Name, serverEntity is Edible.Domain.Entities.Usuario usuario ? usuario.Name : id),
            new("HariaUserId", id),
            new("HariaUserClass", domainClass)
        };
        if (serverEntity is Edible.Domain.Entities.Usuario profileUser)
        {
            claims.Add(new Claim("HariaProfilePhoto", profileUser.FotoPerfil ?? string.Empty));
        }
        // Politica explicita del servidor, aplicada despues de validar credenciales
        // y cargar la entidad. Sin configuracion no se concede ningun rol.
        if (serverEntity is not null)
        {
            var mapping = context.RequestServices.GetRequiredService<IConfiguration>()
                .GetSection("HariaWeb:Authentication:RolesByUserClass").GetChildren()
                .FirstOrDefault(section => string.Equals(section.Key, domainClass, StringComparison.OrdinalIgnoreCase));
            var roles = mapping?.GetChildren().Select(section => section.Value?.Trim())
                .Where(role => !string.IsNullOrWhiteSpace(role)).Distinct(StringComparer.Ordinal);
            if (roles is not null)
                foreach (var role in roles) claims.Add(new Claim(ClaimTypes.Role, role!));
        }
        AddTrustedClaims(claims, domainClass, identifier, serverEntity);
        await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme,
                ClaimTypes.Name, ClaimTypes.Role)));
    }

    // Implementa este punto en un parcial manual con información del servidor.
    // HariaUserClass identifica el origen; los roles requieren configuracion explicita
    // o este punto manual. Los roles no proceden del formulario ni del snapshot.
    static partial void AddTrustedClaims(List<Claim> claims, string domainClass, object identifier, object? serverEntity);
}
