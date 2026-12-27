namespace PrereqPlanner;

public class Subject
{
    public string Code = "";
    public string Title = "";
    public int Units;
    public string Category = "";
    public int Year;
    public int Term; // 1 = 1st sem, 2 = 2nd sem, 3 = midyear
    public bool CountsUnits;
    public bool AnySemester;
    public List<Prereq> Prereqs = new();
    public List<UnitRule> UnitRules = new();

    // Semesters are numbered 0, 1, 2, 3... so they can be compared.
    // Year 1 is 0 to 2, Year 2 is 3 to 5, and so on.
    public int Semester => (Year - 1) * 3 + Term - 1;

    public bool IsOffered(int semester)
    {
        int term = semester % 3 + 1;
        if (AnySemester) return term != 3;
        return term == Term;
    }
}

public class Prereq
{
    public string Code = "";
    public int GroupNo; // same group = OR, different group = AND
    public bool IsCoreq;
}

// A number of units that must be passed first, like 47 units of Foundation subjects.
public class UnitRule
{
    public int MinUnits;
    public string Counts = ""; // categories or prefixes, like "Core" or "MATH STAT"
    public string NotCounted = "";

    public bool Includes(Subject subject)
    {
        if (!subject.CountsUnits || subject.Code == NotCounted) return false;
        string prefix = subject.Code.Split(' ')[0];
        string[] counts = Counts.Split(' ');
        return counts.Contains(subject.Category) || counts.Contains(prefix);
    }
}

public class Course
{
    public string Name = "";
    public string Curriculum = "";
    public string Retention = "";
    public CourseGraph Graph = null!;
}
