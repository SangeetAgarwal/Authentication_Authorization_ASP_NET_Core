using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_8_Scope_Authorization_Full_Access.Pages.account
{
    public class LoginModel : PageModel
    {
        [BindProperty]
        public LoginInputModel Input { get; set; }

        [BindProperty(SupportsGet = true)]
        public string ReturnUrl { get; set; }
        public void OnGet()
        {
        }
        public async Task<IActionResult> OnPost()
        {
            if (ModelState.IsValid)
            {
                // mock authenticating user, in real world you'll make 
                // a call to the database to authenticate the user
                var email = new EmailAddressAttribute();
                if (email.IsValid(Input.Email))
                {
                    // These claims are usually fetched from the database
                    var claims = new List<Claim>
                    {
                        new Claim("sub",  "ce05ae29-d52c-43da-a44a-09d4f656b569"),
                        new Claim("name", "John Doe"),
                        new Claim("email", Input.Email),
                        new Claim("role", "Administrator"),
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, "pwd");

                    var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                    await HttpContext.SignInAsync("cookie", claimsPrincipal);

                    return LocalRedirect(ReturnUrl);
                }
                return RedirectToPage("/Index");
            }

            return Page();
        }

        public class LoginInputModel
        {
            public string Email { get; set; }
            public string Password { get; set; }
        }
    }
}

