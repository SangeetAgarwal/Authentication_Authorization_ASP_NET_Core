using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.IdentityModel.Tokens.Jwt;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages;

[Authorize]
public class TokenInfoModel : PageModel
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public string? IdToken { get; set; }
    public DateTime? AccessTokenExpiration { get; set; }
    public DateTime? IdTokenExpiration { get; set; }
    public bool IsAccessTokenExpired { get; set; }

    public async Task OnGetAsync()
    {
        AccessToken = await HttpContext.GetTokenAsync("access_token");
        RefreshToken = await HttpContext.GetTokenAsync("refresh_token");
        IdToken = await HttpContext.GetTokenAsync("id_token");

        if (!string.IsNullOrEmpty(AccessToken))
        {
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(AccessToken);
            AccessTokenExpiration = token.ValidTo;
            IsAccessTokenExpired = DateTime.UtcNow > token.ValidTo;
        }

        if (!string.IsNullOrEmpty(IdToken))
        {
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(IdToken);
            IdTokenExpiration = token.ValidTo;
        }
    }
}