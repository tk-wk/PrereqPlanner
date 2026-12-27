namespace PrereqPlanner;

// Decides where every box and line of the graph is drawn. One column per semester.
public class GraphLayout
{
    public const int BoxWidth = 118;
    public const int BoxHeight = 34;
    const int ColumnWidth = 186;

    public Dictionary<string, int> Column = new();
    public Dictionary<string, double> Y = new(); // middle of the box
    public List<string> Headings = new();
    public int Width;
    public int Height;

    // A line that passes over other semesters gets its own lane there, so it does not run behind boxes.
    // Lanes are named like "CMSC 123@5". Lines from the same subject share their lanes.
    static string Lane(string from, int column) => from + "@" + column;
    static bool IsLane(string name) => name.Contains('@');

    CourseGraph graph;
    List<List<string>> columns = new();
    Dictionary<string, List<string>> before = new(); // connected boxes and lanes, one column to the left
    Dictionary<string, List<string>> after = new();  // same, one column to the right

    public GraphLayout(CourseGraph graph, bool showOutside)
    {
        this.graph = graph;
        PutInColumns(showOutside);
        AddLanes();

        // Go back and forth a few times. Each time, boxes move closer to what they connect to.
        for (int i = 0; i < 12; i++)
        {
            for (int c = 1; c < columns.Count; c++) Arrange(columns[c], before);
            for (int c = columns.Count - 2; c >= 0; c--) Arrange(columns[c], after);
        }

        // Start at the top and remove empty space between groups that are not connected
        double oldY = Y.Values.Min();
        double newY = 66;
        foreach (string name in Y.Keys.OrderBy(name => Y[name]).ToList())
        {
            newY += Math.Min(Y[name] - oldY, 46);
            oldY = Y[name];
            Y[name] = newY;
        }

        Width = X(columns.Count - 1) + BoxWidth + 34;
        Height = (int)Y.Values.Max() + 40;
    }

    public int X(int column) => 16 + column * ColumnWidth;

    void PutInColumns(bool showOutside)
    {
        var semesters = graph.Subjects.Values.Select(s => s.Semester).Distinct().ToList();
        string[] terms = { "1st sem", "2nd sem", "Midyear" };
        if (showOutside) Headings.Add("Outside plan");
        foreach (int s in semesters) Headings.Add("Year " + (s / 3 + 1) + ", " + terms[s % 3]);
        foreach (string heading in Headings) columns.Add(new List<string>());

        foreach (var (code, edges) in graph.AdjList)
        {
            int column = 0;
            if (graph.Subjects.TryGetValue(code, out var subject))
            {
                // Subjects that are not connected to anything are not shown
                if (edges.Count == 0 && subject.Prereqs.Count == 0 && subject.UnitRules.Count == 0) continue;
                column = semesters.IndexOf(subject.Semester) + (showOutside ? 1 : 0);
            }
            else if (!showOutside) continue;

            Column[code] = column;
            Y[code] = columns[column].Count * 54;
            columns[column].Add(code);
        }
    }

    void AddLanes()
    {
        foreach (string from in Column.Keys.ToList())
        {
            foreach (var edge in graph.AdjList[from])
            {
                string last = from;
                for (int c = Column[from] + 1; c < Column[edge.To]; c++)
                {
                    string lane = Lane(from, c);
                    if (!Y.ContainsKey(lane))
                    {
                        Y[lane] = columns[c].Count * 54;
                        columns[c].Add(lane);
                        Connect(last, lane);
                    }
                    last = lane;
                }
                if (Column[from] != Column[edge.To]) Connect(last, edge.To);
            }
        }
    }

    void Connect(string left, string right)
    {
        if (!after.ContainsKey(left)) after[left] = new();
        if (!before.ContainsKey(right)) before[right] = new();
        after[left].Add(right);
        before[right].Add(left);
    }

    // Sorts one column by the average height of what each item connects to, then spaces it out.
    void Arrange(List<string> column, Dictionary<string, List<string>> neighbors)
    {
        var target = new Dictionary<string, double>();
        foreach (string name in column)
            target[name] = neighbors.ContainsKey(name) ? neighbors[name].Average(n => Y[n]) : Y[name];

        var sorted = column.OrderBy(name => target[name]).ToList();

        // Keep a corequisite right below its partner
        foreach (string name in sorted.ToList())
        {
            if (IsLane(name)) continue;
            foreach (var edge in graph.AdjList[name])
            {
                if (!edge.IsCoreq || !sorted.Contains(edge.To)) continue;
                sorted.Remove(edge.To);
                sorted.Insert(sorted.IndexOf(name) + 1, edge.To);
            }
        }

        for (int i = 0; i < sorted.Count; i++)
        {
            Y[sorted[i]] = target[sorted[i]];
            if (i == 0) continue;
            // Boxes need more space than lanes
            int gap = 14 + (IsLane(sorted[i]) ? 3 : 20) + (IsLane(sorted[i - 1]) ? 3 : 20);
            Y[sorted[i]] = Math.Max(target[sorted[i]], Y[sorted[i - 1]] + gap);
        }

        // Spacing pushes everything down, so move the whole column back up
        double shift = sorted.Average(name => Y[name] - target[name]);
        foreach (string name in sorted) Y[name] -= shift;

        column.Clear();
        column.AddRange(sorted);
    }

    // SVG path from one box to another
    public string Line(string from, string to)
    {
        int x = X(Column[from]) + BoxWidth;
        double y = Y[from];

        // Corequisites are in the same column, so the line loops around the right side
        if (Column[from] == Column[to])
            return FormattableString.Invariant($"M{x} {y:0} C{x + 28} {y:0} {x + 28} {Y[to]:0} {x} {Y[to]:0}");

        string path = FormattableString.Invariant($"M{x} {y:0}");
        for (int c = Column[from] + 1; c <= Column[to]; c++)
        {
            double nextY = c == Column[to] ? Y[to] : Y[Lane(from, c)];
            int nextX = X(c);
            path += FormattableString.Invariant($" C{x + 34} {y:0} {nextX - 34} {nextY:0} {nextX} {nextY:0}");
            y = nextY;
            x = nextX + BoxWidth;
            if (c < Column[to]) path += " H" + x; // straight across this semester
        }
        return path;
    }
}
