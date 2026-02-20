using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_3_Ext_Adv.Pages.account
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
                // Send an email notification to the security team or IT operations
                // to warn them of the potential phishing attempt
            }

            returnUrl = Url.Content(returnUrl);

            var authenticationProperties = new AuthenticationProperties
            {
                RedirectUri = returnUrl,
            };

            return new ChallengeResult("GitHub", authenticationProperties);
        }
    }
}
