namespace PrereqPlanner;

public class Edge
{
    public string To = "";
    public bool IsCoreq;
}

public class PlannedSemester
{
    public int Number;
    public int Units;
    public List<string> Codes = new();
}

// Directed graph. Vertex = subject, edge = prerequisite -> subject that needs it.
public class CourseGraph
{
    public const int MaxUnits = 21;

    public Dictionary<string, Subject> Subjects = new();
    public Dictionary<string, List<Edge>> AdjList = new();

    public CourseGraph(List<Subject> subjects)
    {
        foreach (var subject in subjects)
        {
            Subjects[subject.Code] = subject;
            AdjList[subject.Code] = new List<Edge>();
        }

        foreach (var subject in subjects)
        {
            foreach (var prereq in subject.Prereqs)
            {
                // Some prerequisites are not in the study plan (like COI), so they are added here
                if (!AdjList.ContainsKey(prereq.Code))
                    AdjList[prereq.Code] = new List<Edge>();

                AdjList[prereq.Code].Add(new Edge { To = subject.Code, IsCoreq = prereq.IsCoreq });
            }
        }
    }

    // A subject can be taken if every group has at least one prerequisite that is done.
    // A corequisite is also okay if it is taken in the same semester.
    public bool CanTake(Subject subject, HashSet<string> passed, HashSet<string> taking)
    {
        foreach (var group in subject.Prereqs.GroupBy(p => p.GroupNo))
        {
            bool done = false;
            foreach (var prereq in group)
            {
                if (passed.Contains(prereq.Code)) done = true;
                if (prereq.IsCoreq && taking.Contains(prereq.Code)) done = true;
            }
            if (!done) return false;
        }

        foreach (var rule in subject.UnitRules)
            if (UnitsPassed(subject, rule, passed) < rule.MinUnits) return false;

        return true;
    }

    // Units passed toward a rule. The subject that has the rule does not count itself.
    public int UnitsPassed(Subject target, UnitRule rule, HashSet<string> passed)
    {
        int units = 0;
        foreach (var subject in Subjects.Values)
            if (subject != target && passed.Contains(subject.Code) && rule.Includes(subject)) units += subject.Units;
        return units;
    }

    // Prerequisites with no option inside the study plan, like the consent needed by STAT 197
    public List<string> OutsideOnly(Subject subject)
    {
        return subject.Prereqs.GroupBy(p => p.GroupNo)
            .Where(group => group.All(p => !Subjects.ContainsKey(p.Code)))
            .Select(group => group.First().Code)
            .ToList();
    }

    // Kahn's algorithm. O(V + E)
    public List<string> TopologicalSort()
    {
        var inDegree = new Dictionary<string, int>();
        foreach (string code in AdjList.Keys) inDegree[code] = 0;
        foreach (var edges in AdjList.Values)
            foreach (var edge in edges)
                inDegree[edge.To]++;

        var queue = new Queue<string>();
        foreach (string code in AdjList.Keys)
            if (inDegree[code] == 0) queue.Enqueue(code);

        var order = new List<string>();
        while (queue.Count > 0)
        {
            string code = queue.Dequeue();
            order.Add(code);

            foreach (var edge in AdjList[code])
            {
                inDegree[edge.To]--;
                if (inDegree[edge.To] == 0) queue.Enqueue(edge.To);
            }
        }

        // Subjects in a cycle never reach 0, so they are missing from the order
        if (order.Count < AdjList.Count)
            throw new Exception("The prerequisites have a cycle.");

        return order;
    }

    // BFS from the failed subject. Returns every blocked subject and how many steps away it is.
    public Dictionary<string, int> GetBlocked(string failed, HashSet<string> passed)
    {
        var distance = new Dictionary<string, int> { [failed] = 0 };
        var queue = new Queue<string>();
        queue.Enqueue(failed);

        while (queue.Count > 0)
        {
            string code = queue.Dequeue();
            foreach (var edge in AdjList[code])
            {
                if (distance.ContainsKey(edge.To) || passed.Contains(edge.To)) continue;

                // A corequisite can still be taken together with the retake
                if (edge.IsCoreq && code == failed) continue;

                // If it is an OR group, another subject might still satisfy it
                var subject = Subjects[edge.To];
                int groupNo = subject.Prereqs.First(p => p.Code == code).GroupNo;
                bool hasOther = false;
                foreach (var prereq in subject.Prereqs)
                {
                    if (prereq.GroupNo != groupNo || distance.ContainsKey(prereq.Code)) continue;
                    if (passed.Contains(prereq.Code) || Subjects.ContainsKey(prereq.Code)) hasOther = true;
                }
                if (hasOther) continue;

                distance[edge.To] = distance[code] + 1;
                queue.Enqueue(edge.To);
            }
        }

        distance.Remove(failed);
        return distance;
    }

    // BFS going backwards. Returns every subject that has to come before this one, earliest first.
    public List<string> GetNeeded(string code, HashSet<string> passed)
    {
        var needed = new HashSet<string>();
        var queue = new Queue<string>();
        queue.Enqueue(code);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            if (!Subjects.ContainsKey(current)) continue;

            foreach (var group in Subjects[current].Prereqs.GroupBy(p => p.GroupNo))
            {
                // Only one of an OR group is needed: the one already passed, or the one in the study plan
                var option = group.FirstOrDefault(p => passed.Contains(p.Code))
                    ?? group.FirstOrDefault(p => Subjects.ContainsKey(p.Code))
                    ?? group.First();
                if (needed.Add(option.Code)) queue.Enqueue(option.Code);
            }
        }

        return TopologicalSort().Where(needed.Contains)
            .OrderBy(c => Subjects.ContainsKey(c) ? Subjects[c].Semester : -1)
            .ToList();
    }

    // How many subjects have to wait for this one, through edges or through a unit rule.
    int CountWaiting(Subject subject, HashSet<string> passed)
    {
        var waiting = GetBlocked(subject.Code, passed).Keys.ToHashSet();
        foreach (var other in Subjects.Values)
        {
            if (passed.Contains(other.Code) || other.Semester <= subject.Semester) continue;
            if (!other.UnitRules.Any(rule => rule.Includes(subject))) continue;
            waiting.Add(other.Code);
            waiting.UnionWith(GetBlocked(other.Code, passed).Keys);
        }
        return waiting.Count;
    }

    // Fills one semester at a time (greedy). Subjects that block the most others go first.
    // If "failed" is given, that subject is failed once and has to be taken again.
    public List<PlannedSemester> MakePlan(HashSet<string> passed, int startSemester, string? failed = null)
    {
        var done = new HashSet<string>(passed);
        var remaining = TopologicalSort()
            .Where(code => Subjects.ContainsKey(code) && !done.Contains(code))
            .Select(code => Subjects[code])
            .OrderByDescending(s => CountWaiting(s, passed))
            .ThenBy(s => s.AnySemester) // false first: missing these means waiting a year
            .ThenBy(s => s.Semester)
            .ToList();

        // No subject in the plan can unlock these, so assume the student will get them
        foreach (var subject in remaining)
            done.UnionWith(OutsideOnly(subject));

        var plan = new List<PlannedSemester>();
        for (int number = startSemester; remaining.Count > 0; number++)
        {
            // Follow the study plan, but take subjects early if the student is behind
            bool behind = remaining.Any(s => s.Semester < number);
            var semester = new PlannedSemester { Number = number };
            var taking = new HashSet<string>();
            bool hasPE = false;

            // Add one subject, then start over from the most important one, because
            // adding a subject can unlock its corequisite (PHYSICS 81 and 81.1)
            bool added = true;
            while (added)
            {
                added = false;
                foreach (var subject in remaining)
                {
                    if (taking.Contains(subject.Code)) continue;
                    if (!subject.IsOffered(number)) continue;
                    if (!behind && subject.Semester > number) continue;
                    if (subject.Category == "PE" && hasPE) continue;
                    // Not a listed prerequisite, but NSTP 1 should still come first
                    if (subject.Code == "NSTP 2" && !done.Contains("NSTP 1")) continue;
                    if (subject.CountsUnits && semester.Units + subject.Units > MaxUnits) continue;
                    if (!CanTake(subject, done, taking)) continue;

                    taking.Add(subject.Code);
                    semester.Codes.Add(subject.Code);
                    if (subject.CountsUnits) semester.Units += subject.Units;
                    if (subject.Category == "PE") hasPE = true;
                    added = true;
                    break;
                }
            }

            if (taking.Count > 0) plan.Add(semester);

            foreach (string code in taking)
            {
                if (code == failed) failed = null; // failed this time, passes on the retake
                else done.Add(code);
            }
            remaining.RemoveAll(s => done.Contains(s.Code));
        }
        return plan;
    }

    // Longest path in the DAG. Going in topological order means the prerequisites
    // of a subject are always computed before the subject itself.
    public List<string> LongestChain(HashSet<string> passed, int startSemester)
    {
        var earliest = new Dictionary<string, int>(); // earliest semester it can be taken
        var length = new Dictionary<string, int>();
        var previous = new Dictionary<string, string>();
        string last = "";

        foreach (string code in TopologicalSort())
        {
            if (!Subjects.ContainsKey(code) || passed.Contains(code)) continue;
            var subject = Subjects[code];

            earliest[code] = NextOffered(subject, startSemester);
            length[code] = 1;

            foreach (var prereq in subject.Prereqs)
            {
                if (!earliest.ContainsKey(prereq.Code)) continue;
                if (subject.Prereqs.Any(p => p.GroupNo == prereq.GroupNo && passed.Contains(p.Code))) continue;

                int gap = prereq.IsCoreq ? 0 : 1;
                int semester = NextOffered(subject, earliest[prereq.Code] + gap);
                int newLength = length[prereq.Code] + 1;

                if (semester > earliest[code] || (semester == earliest[code] && newLength > length[code]))
                {
                    earliest[code] = semester;
                    length[code] = newLength;
                    previous[code] = prereq.Code;
                }
            }

            if (last == "" || earliest[code] > earliest[last]
                || (earliest[code] == earliest[last] && length[code] > length[last]))
                last = code;
        }

        // Walk back from the last subject to get the chain
        var chain = new List<string>();
        while (last != "")
        {
            chain.Insert(0, last);
            last = previous.GetValueOrDefault(last, "");
        }
        return chain;
    }

    static int NextOffered(Subject subject, int semester)
    {
        while (!subject.IsOffered(semester)) semester++;
        return semester;
    }

    public static string SemesterName(int semester)
    {
        string[] terms = { "1st semester", "2nd semester", "Midyear" };
        return "Year " + (semester / 3 + 1) + ", " + terms[semester % 3];
    }
}
