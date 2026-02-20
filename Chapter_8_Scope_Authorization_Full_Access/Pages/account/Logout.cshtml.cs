using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages.account
{
    public class LogoutModel : PageModel
    {
        public async Task<IActionResult> OnGet()
        {
            await HttpContext.SignOutAsync("cookie");
            return SignOut(
                new AuthenticationProperties
                {
                    RedirectUri = "/Index"
                },
                "oidc");
        }
    }
}
