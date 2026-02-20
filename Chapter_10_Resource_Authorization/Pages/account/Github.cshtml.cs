using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_10_Resource_Authorization.Pages.account
{
    public class GithubModel : PageModel
    {
        private readonly ILogger<GithubModel> _logger;

        public GithubModel(ILogger<GithubModel> logger)
        {
            _logger = logger;
        }

        public IActionResult OnGet(string returnUrl)
        {
            var callback = Url.Content("/account/callback");

            var authenticationProperties = new AuthenticationProperties
            {
                RedirectUri = callback,
                Items = { { "ultimateReturnUrl", returnUrl } }
            };

            return new ChallengeResult("GitHub", authenticationProperties);
        }
    }
}
