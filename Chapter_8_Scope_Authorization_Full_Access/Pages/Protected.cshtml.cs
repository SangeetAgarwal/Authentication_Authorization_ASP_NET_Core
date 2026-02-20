using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages
{
    [Authorize]
    public class ProtectedModel : PageModel
    {
        private readonly ILogger<ProtectedModel> _logger;
        public SessionData? Session { get; private set; }
        public ProtectedModel(ILogger<ProtectedModel> logger)
        {
            _logger = logger;
        }
        public async Task OnGet()
        {
            var authenticateResult = await HttpContext.AuthenticateAsync();

            var userClaims = authenticateResult?.Principal?.Claims;
            var metaData = authenticateResult?.Properties?.Items;

            Session = new SessionData(userClaims, metaData);

            var rawIdToken = await HttpContext.GetTokenAsync("id_token") ?? "Not found";

            // Decode the raw ID token to see ALL claims the IdP sent
            if (!string.IsNullOrEmpty(rawIdToken) && rawIdToken != "Not found")
            {
                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadJwtToken(rawIdToken);

                var idTokenClaims = jsonToken.Claims
                    .Select(c => (c.Type, c.Value))
                    .OrderBy(c => c.Type)
                    .ToList();
            }
        }
    }

    public record SessionData(
        IEnumerable<Claim>? Claims,
        IDictionary<string, string>? MetaData
    );
}
