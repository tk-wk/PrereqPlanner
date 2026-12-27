using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PrereqPlanner.Pages;

public class ChecklistModel : PageModel
{
    public CourseGraph Graph => Accounts.Courses[Student.Course].Graph;
    public Student Student => Accounts.Current(HttpContext)!;
    public HashSet<string> Passed => Student.Passed;

    public IActionResult OnPost(HashSet<string> passed, string? course)
    {
        // An old tab can still show the previous course after shifting. Do not save that one.
        if (course != Student.Course) return RedirectToPage();

        // Only accept codes that are in this course's graph
        passed.IntersectWith(Graph.AdjList.Keys);

        // Keep passed subjects from another course, since this page has no checkbox for them
        passed.UnionWith(PassedElsewhere());

        // Unticking a subject also unticks the subjects that need it.
        // Topological order makes sure the prerequisites are checked first.
        // Repeat because a removed subject can also lower the units needed by an earlier one.
        int before;
        do
        {
            before = passed.Count;
            foreach (string code in Graph.TopologicalSort())
            {
                if (!Graph.Subjects.ContainsKey(code)) continue;
                var subject = Graph.Subjects[code];
                if (Graph.CanTake(subject, passed, AllCodes())) continue;

                // After shifting, a passed subject can have prerequisites that were never taken.
                // Keep it, because it was already like that before this change.
                if (Passed.Contains(code) && !CanBePassed(subject)) continue;
                passed.Remove(code);
            }
        } while (passed.Count < before);

        Student.Passed = passed;
        Database.SaveStudent(Student);
        return RedirectToPage();
    }

    public IActionResult OnPostMarkUpTo(int semester)
    {
        foreach (var subject in Graph.Subjects.Values)
        {
            if (subject.Semester > semester) continue;
            Passed.Add(subject.Code);
            Passed.UnionWith(Graph.OutsideOnly(subject)); // passing it means consent was given
        }

        Database.SaveStudent(Student);
        return RedirectToPage();
    }

    public IActionResult OnPostClear()
    {
        Passed.Clear();
        Database.SaveStudent(Student);
        return RedirectToPage();
    }

    // Corequisites do not matter here, because the lab can be passed even if the lecture was failed.
    public bool CanBePassed(Subject subject)
    {
        return Graph.CanTake(subject, Passed, AllCodes());
    }

    public string GetStatus(Subject subject)
    {
        if (Passed.Contains(subject.Code)) return "Passed";

        var nothing = new HashSet<string>();
        int semester = (Student.Year - 1) * 3 + Student.Term - 1;

        // Corequisites that can be taken this semester together with the subject
        var coreqs = subject.Prereqs
            .Where(p => p.IsCoreq && !Passed.Contains(p.Code))
            .Select(p => p.Code)
            .Where(c => Graph.Subjects[c].IsOffered(semester) && Graph.CanTake(Graph.Subjects[c], Passed, nothing))
            .ToHashSet();

        if (!Graph.CanTake(subject, Passed, coreqs))
        {
            var groups = subject.Prereqs.GroupBy(p => p.GroupNo)
                .Where(g => !g.Any(p => Passed.Contains(p.Code)))
                .Select(g => string.Join(" or ", g.Select(p => p.Code)));
            var units = subject.UnitRules
                .Where(r => Graph.UnitsPassed(subject, r, Passed) < r.MinUnits)
                .Select(r => $"{r.MinUnits} {r.Counts.Replace(" ", "/")} units (you have {Graph.UnitsPassed(subject, r, Passed)})");
            return "Locked, needs " + string.Join(" and ", groups.Concat(units));
        }
        if (!subject.IsOffered(semester)) return "Not offered this semester";
        if (coreqs.Count > 0) return "Available with " + string.Join(", ", coreqs);
        return "Available";
    }

    public string OutsideLabel(string code)
    {
        if (code.StartsWith("COI ")) return "★ Consent of instructor";
        if (code.StartsWith("EQ ")) return "★ Approved equivalent of " + code.Substring(3);
        return "Not offered in this program";
    }

    public List<string> PassedElsewhere() => Passed.Where(c => !Graph.AdjList.ContainsKey(c)).Order().ToList();

    HashSet<string> AllCodes() => Graph.Subjects.Keys.ToHashSet();
}
