# Prerequisite Planner

Shows students which subjects they can take next, what happens if they fail one, and a plan for their remaining semesters. Covers BS Computer Science, BS Biology and BS Mathematics and BS Statistics of UP Cebu. Based on the 2018 study plans of each course.

## How to run

1. Install the .NET 10 SDK.
2. Open a terminal in this folder and run `dotnet run`.
3. Open the `http://` address shown in the terminal. The `https://` one can show a certificate warning.

Keep the project in a folder with a short path, like `C:\Projects\PrereqPlanner`. On Windows, SQLite does not load if the path is too long.

The SQLite database (`planner.db`) is created from `database.sql` on the first run. If you change `database.sql`, delete `planner.db` so it is made again. This also deletes the accounts.

## Accounts

Sign up with a student number (4 digits, a dash, 5 digits, like `2024-12345`), a name, a password and a course. Each student has their own year, semester and passed subjects. Students can shift to another course on the profile page and keep their passed subjects.

Accounts are kept in a hashmap (`Dictionary<string, Student>` in `Accounts.cs`) with the student number as the key. They are saved in `planner.db`, and passwords are saved as hashes. There is no password reset. Guests are only kept in the hashmap, so their data is gone when they leave.

## Graph

- Vertex: a subject
- Edge: prerequisite -> subject that needs it (directed, unweighted)
- Stored as an adjacency list in `CourseGraph.cs`, one graph per course
- Unit rules (like 47 Foundation units before BIO 200a) are not edges. `CanTake` checks them separately.

## Algorithms (`CourseGraph.cs`)

- `TopologicalSort`: Kahn's algorithm, also detects cycles
- `GetBlocked`: BFS from a failed subject
- `GetNeeded`: BFS going backwards, used by the prerequisite checker
- `MakePlan`: greedy, fills one semester at a time
- `LongestChain`: longest path in a DAG, using the topological order

## Limitations

- Subjects are assumed to be offered only in the semester shown in the study plan.
- The planner is greedy, so it does not always give the shortest plan.
- Electives are 3-unit slots. The app does not check the prerequisites of the elective you pick.
