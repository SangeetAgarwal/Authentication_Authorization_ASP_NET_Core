using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_4_Ext_Auth_Flexible.Pages.account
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
            if (!Url.IsLocalUrl(returnUrl))
            {
                _logger.LogWarning("Potential phishing attempt detected with returnUrl: {ReturnUrl}", returnUrl);
                returnUrl = "~/";
            }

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
