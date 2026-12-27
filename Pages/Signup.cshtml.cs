using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class SignupModel : PageModel
{
    public Student Form = new();
    public string Error = "";

    public IActionResult OnGet()
    {
        return Accounts.Current(HttpContext) == null ? Page() : RedirectToPage("/Index");
    }

    public IActionResult OnPost(string? number, string? firstName, string? lastName, string? password, string? course)
    {
        Form = new Student
        {
            Number = number ?? "",
            FirstName = (firstName ?? "").Trim(),
            LastName = (lastName ?? "").Trim(),
            Course = course ?? ""
        };
        Error = Accounts.SignUp(Form, password ?? "");
        if (Error != "") return Page();

        HttpContext.Session.SetString("student", Form.Number);
        return RedirectToPage("/Index");
    }
}
