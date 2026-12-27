using Microsoft.Data.Sqlite;

namespace PrereqPlanner;

public static class Database
{
    const string FileName = "planner.db";

    static SqliteConnection Open()
    {
        var connection = new SqliteConnection("Data Source=" + FileName);
        connection.Open();
        return connection;
    }

    // Makes the database from database.sql the first time the app runs.
    public static void Create()
    {
        if (File.Exists(FileName))
        {
            AddNames();
            return;
        }

        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = File.ReadAllText("database.sql");
        command.ExecuteNonQuery();
    }

    // Databases made before the profile page do not have names yet.
    static void AddNames()
    {
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Students') WHERE name = 'FirstName'";
        if ((long)command.ExecuteScalar()! > 0) return;

        command.CommandText = "ALTER TABLE Students ADD COLUMN FirstName TEXT NOT NULL DEFAULT '';"
            + "ALTER TABLE Students ADD COLUMN LastName TEXT NOT NULL DEFAULT '';"
            + "ALTER TABLE Students ADD COLUMN Nickname TEXT NOT NULL DEFAULT '';"
            + "UPDATE Students SET FirstName = Number;";
        command.ExecuteNonQuery();
    }

    // Loads every course into a hashmap with the name as the key. Each course has its own graph.
    public static Dictionary<string, Course> GetCourses()
    {
        var courses = new Dictionary<string, Course>();
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "SELECT Name, Curriculum, Retention FROM Courses ORDER BY rowid";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0);
            courses[name] = new Course
            {
                Name = name,
                Curriculum = reader.GetString(1),
                Retention = reader.GetString(2),
                Graph = new CourseGraph(GetSubjects(name))
            };
        }
        return courses;
    }

    static List<Subject> GetSubjects(string course)
    {
        var subjects = new List<Subject>();
        using var connection = Open();

        var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$course", course);
        command.CommandText = "SELECT Code, Title, Units, Category, Year, Term, CountsUnits, AnySemester "
            + "FROM Subjects WHERE Course = $course ORDER BY Year, Term, rowid";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                subjects.Add(new Subject
                {
                    Code = reader.GetString(0),
                    Title = reader.GetString(1),
                    Units = reader.GetInt32(2),
                    Category = reader.GetString(3),
                    Year = reader.GetInt32(4),
                    Term = reader.GetInt32(5),
                    CountsUnits = reader.GetBoolean(6),
                    AnySemester = reader.GetBoolean(7)
                });
            }
        }

        command.CommandText = "SELECT SubjectCode, PrereqCode, GroupNo, IsCoreq FROM Prerequisites WHERE Course = $course";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                var subject = subjects.First(s => s.Code == reader.GetString(0));
                subject.Prereqs.Add(new Prereq
                {
                    Code = reader.GetString(1),
                    GroupNo = reader.GetInt32(2),
                    IsCoreq = reader.GetBoolean(3)
                });
            }
        }

        command.CommandText = "SELECT SubjectCode, MinUnits, Counts, NotCounted FROM UnitRules WHERE Course = $course";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                var subject = subjects.First(s => s.Code == reader.GetString(0));
                subject.UnitRules.Add(new UnitRule
                {
                    MinUnits = reader.GetInt32(1),
                    Counts = reader.GetString(2),
                    NotCounted = reader.GetString(3)
                });
            }
        }

        return subjects;
    }

    // Loads every account into a hashmap with the student number as the key.
    public static Dictionary<string, Student> GetStudents()
    {
        var students = new Dictionary<string, Student>();
        using var connection = Open();

        var command = connection.CreateCommand();
        command.CommandText = "SELECT Number, PasswordHash, Course, Year, Term, FirstName, LastName, Nickname FROM Students";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                students[reader.GetString(0)] = new Student
                {
                    Number = reader.GetString(0),
                    PasswordHash = reader.GetString(1),
                    Course = reader.GetString(2),
                    Year = reader.GetInt32(3),
                    Term = reader.GetInt32(4),
                    FirstName = reader.GetString(5),
                    LastName = reader.GetString(6),
                    Nickname = reader.GetString(7)
                };
            }
        }

        command.CommandText = "SELECT StudentNumber, Code FROM Passed";
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read()) students[reader.GetString(0)].Passed.Add(reader.GetString(1));
        }

        return students;
    }

    public static void AddStudent(Student student)
    {
        using var connection = Open();
        var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Students VALUES ($number, $hash, $course, $year, $term, $first, $last, $nickname)";
        command.Parameters.AddWithValue("$number", student.Number);
        command.Parameters.AddWithValue("$hash", student.PasswordHash);
        command.Parameters.AddWithValue("$first", student.FirstName);
        command.Parameters.AddWithValue("$last", student.LastName);
        command.Parameters.AddWithValue("$nickname", student.Nickname);
        command.Parameters.AddWithValue("$course", student.Course);
        command.Parameters.AddWithValue("$year", student.Year);
        command.Parameters.AddWithValue("$term", student.Term);
        command.ExecuteNonQuery();
    }

    // Saves everything except the student number and password.
    public static void SaveStudent(Student student)
    {
        if (student.IsGuest) return;

        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        var command = connection.CreateCommand();
        command.Parameters.AddWithValue("$number", student.Number);
        command.Parameters.AddWithValue("$course", student.Course);
        command.Parameters.AddWithValue("$year", student.Year);
        command.Parameters.AddWithValue("$term", student.Term);
        command.CommandText = "UPDATE Students SET Course = $course, Year = $year, Term = $term, "
            + "FirstName = $first, LastName = $last, Nickname = $nickname WHERE Number = $number";
        command.Parameters.AddWithValue("$first", student.FirstName);
        command.Parameters.AddWithValue("$last", student.LastName);
        command.Parameters.AddWithValue("$nickname", student.Nickname);
        command.ExecuteNonQuery();

        command.CommandText = "DELETE FROM Passed WHERE StudentNumber = $number";
        command.ExecuteNonQuery();

        command.CommandText = "INSERT INTO Passed VALUES ($number, $code)";
        var code = command.Parameters.Add("$code", SqliteType.Text);
        foreach (string item in student.Passed)
        {
            code.Value = item;
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
