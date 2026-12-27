using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class WelcomeModel : PageModel
{
    public IActionResult OnGet()
    {
        return Accounts.Current(HttpContext) == null ? Page() : RedirectToPage("/Index");
    }

    public IActionResult OnPostGuest()
    {
        HttpContext.Session.SetString("student", Accounts.AddGuest().Number);
        return RedirectToPage("/Index");
    }
}
