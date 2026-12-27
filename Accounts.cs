using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace PrereqPlanner;

public class Student
{
    public string Number = "";
    public string PasswordHash = "";
    public string FirstName = "";
    public string LastName = "";
    public string Nickname = "";
    public bool IsGuest; // guests are only kept in the hashmap, not in the database
    public string Course = "";
    public int Year = 1;
    public int Term = 1;
    public HashSet<string> Passed = new();

    public string FullName => LastName == "" ? FirstName : LastName + ", " + FirstName;
    public string Initials => string.Concat(new[] { FirstName, LastName }.Where(n => n != "").Select(n => n.EnumerateRunes().First()));
}

public static class Accounts
{
    // Hashmap: student number -> everything about that student.
    // It is filled from the database when the app starts.
    public static Dictionary<string, Student> Students = new();

    // Hashmap: course name -> the course and its graph
    public static Dictionary<string, Course> Courses = new();

    static PasswordHasher<Student> hasher = new();

    // Returns an error message, or "" if the account was made.
    public static string SignUp(Student student, string password)
    {
        // 4 digits, a dash, then 5 digits, and nothing else
        if (!Regex.IsMatch(student.Number, @"\A[0-9]{4}-[0-9]{5}\z"))
            return "Student number must be 4 digits, a dash, then 5 digits, like 2024-12345.";
        if (student.FirstName == "" || student.LastName == "") return "Enter your first and last name.";
        if (password == "") return "Enter a password.";
        if (!Courses.ContainsKey(student.Course)) return "Pick your course.";

        student.PasswordHash = hasher.HashPassword(student, password);

        // One at a time, so clicking Sign Up twice does not add the same account twice
        lock (Students)
        {
            if (Students.ContainsKey(student.Number)) return "That student number already has an account.";
            Database.AddStudent(student);
            Students[student.Number] = student;
        }
        return "";
    }

    public static Student AddGuest()
    {
        var guest = new Student
        {
            Number = "guest-" + Guid.NewGuid(),
            FirstName = "Guest",
            Course = Courses.Keys.First(),
            IsGuest = true
        };
        lock (Students) Students[guest.Number] = guest;
        return guest;
    }

    public static bool Login(string number, string password)
    {
        if (!Students.ContainsKey(number)) return false;

        var student = Students[number];
        var result = hasher.VerifyHashedPassword(student, student.PasswordHash, password);
        return result != PasswordVerificationResult.Failed;
    }

    // The student who is logged in, or null
    public static Student? Current(HttpContext context)
    {
        string number = context.Session.GetString("student") ?? "";
        return Students.GetValueOrDefault(number);
    }
}
