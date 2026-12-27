using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class ProfileModel : PageModel
{
    public Student Student => Accounts.Current(HttpContext)!;
    public string Error = "";
    [TempData] public string? Message { get; set; }

    public IActionResult OnPost(string? firstName, string? lastName, string? nickname, int year, int term)
    {
        if (string.IsNullOrWhiteSpace(firstName)) Error = "Enter your first name.";
        else if (year < 1 || year > 8 || term < 1 || term > 3) Error = "Pick your year and semester.";
        if (Error != "") return Page();

        Student.FirstName = firstName!.Trim();
        Student.LastName = (lastName ?? "").Trim();
        Student.Nickname = (nickname ?? "").Trim();
        Student.Year = year;
        Student.Term = term;
        Database.SaveStudent(Student);
        Message = "Your details are saved.";
        return RedirectToPage();
    }

    // Shifting only changes the course. The passed subjects stay.
    public IActionResult OnPostShift(string? course)
    {
        if (Accounts.Courses.ContainsKey(course ?? ""))
        {
            Student.Course = course!;
            Database.SaveStudent(Student);
            Message = "You are now in " + course + ".";
        }
        return RedirectToPage();
    }
}
