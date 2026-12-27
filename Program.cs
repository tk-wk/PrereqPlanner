using PrereqPlanner;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddSession(options => options.IdleTimeout = TimeSpan.FromHours(4));

var app = builder.Build();
Database.Create();
Accounts.Courses = Database.GetCourses();
Accounts.Students = Database.GetStudents();

app.UseStaticFiles();
app.UseSession();

// Every page except Welcome, Login and Signup needs a logged in student
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    bool isPublic = path.StartsWithSegments("/Welcome") || path.StartsWithSegments("/Login") || path.StartsWithSegments("/Signup");

    if (!isPublic && Accounts.Current(context) == null)
        context.Response.Redirect("/Welcome");
    else
        await next();
});

app.MapRazorPages();
app.Run();
