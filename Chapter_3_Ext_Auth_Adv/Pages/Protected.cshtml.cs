using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chapter_3_Ext_Adv.Pages
{
    [Authorize]
    public class ProtectedModel : PageModel
    {
        private readonly ILogger<ProtectedModel> _logger;

        public ProtectedModel(ILogger<ProtectedModel> logger)
        {
            _logger = logger;
        }


        public void OnGet()
        {
        }
    }

}
