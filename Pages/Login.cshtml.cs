using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class LoginModel : PageModel
{
    public string Number = "";
    public string Error = "";

    public IActionResult OnGet()
    {
        return Accounts.Current(HttpContext) == null ? Page() : RedirectToPage("/Index");
    }

    public IActionResult OnPost(string? number, string? password)
    {
        Number = number ?? "";
        if (!Accounts.Login(Number, password ?? ""))
        {
            Error = "Wrong student number or password.";
            return Page();
        }

        HttpContext.Session.SetString("student", Number);
        return RedirectToPage("/Index");
    }

    public IActionResult OnPostLogout()
    {
        var student = Accounts.Current(HttpContext);
        if (student != null && student.IsGuest)
            lock (Accounts.Students) Accounts.Students.Remove(student.Number);

        HttpContext.Session.Clear();
        return RedirectToPage("/Welcome");
    }
}
