using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

// The home page also shows the checklist, so it uses the same code.
public class IndexModel : ChecklistModel
{
    public string Greeting = "";
    public string Search = "";
    public Subject? Checked;
    public List<string> Needed = new();
    public string Finish = "";

    public void OnGet(string? subject)
    {
        int hour = DateTime.Now.Hour;
        Greeting = hour < 12 ? "Good mornin’," : hour < 18 ? "Good afternoon," : "Good evenin’,";

        var plan = Graph.MakePlan(Passed, (Student.Year - 1) * 3 + Student.Term - 1);
        if (plan.Count > 0) Finish = CourseGraph.SemesterName(plan.Last().Number);

        // Prerequisite checker. Without a search, show the next subject that has prerequisites.
        Search = (subject ?? "").Trim();
        var subjects = Graph.Subjects.Values;
        if (Search == "")
            Checked = subjects.FirstOrDefault(s => s.Prereqs.Count > 0 && !Passed.Contains(s.Code));
        else
            Checked = subjects.FirstOrDefault(s => s.Code.Equals(Search, StringComparison.OrdinalIgnoreCase))
                ?? subjects.FirstOrDefault(s => (s.Code + " " + s.Title).Contains(Search, StringComparison.OrdinalIgnoreCase));

        if (Checked != null) Needed = Graph.GetNeeded(Checked.Code, Passed);
    }
}
