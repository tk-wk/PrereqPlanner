using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class PlannerModel : PageModel
{
    public List<PlannedSemester> Plan = new();
    public List<string> Chain = new();
    public List<string> NeedsConsent = new();

    public void OnGet()
    {
        var student = Accounts.Current(HttpContext)!;
        var graph = Accounts.Courses[student.Course].Graph;
        int start = (student.Year - 1) * 3 + student.Term - 1;

        Plan = graph.MakePlan(student.Passed, start);
        Chain = graph.LongestChain(student.Passed, start);
        NeedsConsent = graph.Subjects.Values
            .Where(s => !student.Passed.Contains(s.Code) && graph.OutsideOnly(s).Any(c => !student.Passed.Contains(c)))
            .Select(s => s.Code)
            .ToList();
    }
}
