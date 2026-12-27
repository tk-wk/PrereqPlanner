using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class GraphModel : PageModel
{
    public CourseGraph Graph => Accounts.Courses[Student.Course].Graph;
    public Student Student => Accounts.Current(HttpContext)!;
    public HashSet<string> Passed => Student.Passed;
    public Subject? Selected;
    public Dictionary<string, int> Blocked = new();
    public string Outcome = "";
    public List<string> DelayedByUnits = new();

    public List<string> Needed = new(); // what comes before the selected subject
    public GraphLayout Layout = null!;
    public bool ShowOutside;

    public void OnGet(string? subject, bool outside)
    {
        ShowOutside = outside;
        Layout = new GraphLayout(Graph, outside);
        if (subject == null || !Graph.Subjects.ContainsKey(subject)) return;

        Selected = Graph.Subjects[subject];
        Blocked = Graph.GetBlocked(subject, Passed);
        Needed = Graph.GetNeeded(subject, Passed);
        if (Passed.Contains(subject))
        {
            Outcome = "You already passed this subject.";
            return;
        }

        // Compare the normal plan with the plan where this subject is failed once
        int start = (Student.Year - 1) * 3 + Student.Term - 1;
        var plan = Graph.MakePlan(Passed, start);
        var failedPlan = Graph.MakePlan(Passed, start, subject);
        int retake = failedPlan.Last(s => s.Codes.Contains(subject)).Number;

        Outcome = "You can retake it in " + CourseGraph.SemesterName(retake) + ". ";
        if (failedPlan.Last().Number > plan.Last().Number)
            Outcome += "Graduation moves from " + CourseGraph.SemesterName(plan.Last().Number)
                + " to " + CourseGraph.SemesterName(failedPlan.Last().Number) + ".";
        else
            Outcome += "Graduation is not delayed.";

        // Unit rules have no edges, so BFS cannot find these. Compare the two plans instead.
        foreach (var s in Graph.Subjects.Values)
        {
            if (s.UnitRules.Count == 0 || s == Selected || Blocked.ContainsKey(s.Code) || Passed.Contains(s.Code)) continue;
            int before = plan.First(p => p.Codes.Contains(s.Code)).Number;
            int after = failedPlan.First(p => p.Codes.Contains(s.Code)).Number;
            if (after > before) DelayedByUnits.Add(s.Code);
        }
    }

    public string EdgeClass(string from, Edge edge)
    {
        var prereqs = Graph.Subjects[edge.To].Prereqs;
        int groupNo = prereqs.First(p => p.Code == from).GroupNo;

        string css = "edge";
        if (edge.IsCoreq) css += " coreq";
        if (prereqs.Count(p => p.GroupNo == groupNo) > 1) css += " or";

        if (Selected == null) return css;
        if (Blocked.ContainsKey(edge.To) && (from == Selected.Code || Blocked.ContainsKey(from))) return css + " blocked";
        if (Needed.Contains(from) && (edge.To == Selected.Code || Needed.Contains(edge.To))) return css + " needed";
        return css + " faded";
    }

    // ★ marks a requirement that is not a subject: consent, an equivalent, or a number of units
    public string BoxText(string code)
    {
        if (code.StartsWith("COI ")) return "★ COI";
        if (code.StartsWith("EQ ")) return "★ " + code;
        if (!Graph.Subjects.ContainsKey(code)) return code;

        var subject = Graph.Subjects[code];
        bool special = subject.UnitRules.Count > 0
            || subject.Prereqs.Any(p => p.Code.StartsWith("COI ") || p.Code.StartsWith("EQ "));
        return special ? "★ " + code : code;
    }

    public string BoxClass(string code)
    {
        string css = Passed.Contains(code) ? "box passed" : "box";
        if (Selected == null) return css;
        if (code == Selected.Code) return "box selected";
        if (Blocked.ContainsKey(code)) return "box blocked";
        return Needed.Contains(code) ? css + " needed" : css + " faded";
    }

    // Example: "CMSC 21 and CMSC 57 or MATH 102"
    public string Prerequisites()
    {
        return string.Join(" and ", Selected!.Prereqs.GroupBy(p => p.GroupNo)
            .Select(g => string.Join(" or ", g.Select(p => p.Code))));
    }

    public string Link(string? code, bool outside)
    {
        string link = "/Graph?outside=" + (outside ? "true" : "false");
        if (code != null) link += "&subject=" + Uri.EscapeDataString(code);
        return link + "#graph";
    }
}
