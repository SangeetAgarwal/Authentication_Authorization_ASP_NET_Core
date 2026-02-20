using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages.account
{
    public class CallbackModel : PageModel
    {
        public async Task<IActionResult> OnGet()
        {
            // 1. Authenticate using the temporary cookie scheme
            var authenticateResult = await HttpContext.AuthenticateAsync("temporarygithubcookie");
            if (!authenticateResult.Succeeded)
            {
                // If authentication failed, redirect the user to the login page
                return RedirectToPage("/account/login");
            }

            // 2. Retrieve the user's unique identifier from the claims
            var nameIdentifierClaim = authenticateResult.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(nameIdentifierClaim))
            {
                throw new Exception("NameIdentifier claim is missing.");
            }

            // 3. Reconcile this user with your local database or user store
            //    This is essential in real-world applications, so you know who the user is in your system
            // var localUser = await _userRepository.FindByExternalIdAsync(nameIdentifierClaim);
            // if (localUser == null) { ... handle new user scenario ... }

            // 4. Display a UI for additional user input or consent if required
            //    Many real-world apps need extra info (e.g., email confirmations, profile setup, terms acceptance)
            // return RedirectToPage("/account/consent", new { returnUrl = Url.Page("/account/callback") });

            // 5. Transform the GitHub claims to modern equivalents (e.g., "sub", "name")
            var claims = new List<Claim>
            {
                new Claim("sub", nameIdentifierClaim),
                new Claim("name", authenticateResult.Principal.Identity?.Name ?? string.Empty)
            };

            // 6. Create a new ClaimsIdentity and sign in with the primary cookie scheme
            var claimsIdentity = new ClaimsIdentity(claims, "GitHub");
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true
            };

            await HttpContext.SignInAsync("cookie", new ClaimsPrincipal(claimsIdentity), authProperties);

            // 7. Sign out the temporary cookie, as it's no longer needed
            await HttpContext.SignOutAsync("temporarygithubcookie");

            // 8. Redirect the user to their original destination
            var returnUrl = authenticateResult.Properties.Items["ultimateReturnUrl"] ?? Url.Content("~/");
            return LocalRedirect(returnUrl);
        }
    }
}

