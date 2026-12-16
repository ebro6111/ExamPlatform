# ExamPlatform (C# Windows Forms, .NET 8, SQL Server LocalDB)

## Run
1. Visual Studio 2022 (17.8+) with ".NET desktop development" and
   "Data storage and processing" (SQL Server LocalDB).
2. Open `ExamPlatform.sln` and press F5. NuGet packages restore automatically
   (BCrypt.Net-Next, System.Data.SqlClient, System.Configuration.ConfigurationManager).
3. The database `ExamPlatformDb` and all tables are created on first start.
4. First login: **admin / Admin@123**. You are forced to choose a new password.

While developing set `EnableLockdown` to `false` in `App.config`
(otherwise exams open full-screen and Alt+Tab / Win key / Alt+F4 are blocked).
If you only have .NET 6/7, change `net8.0-windows` to `net6.0-windows` in the .csproj.

## Roles
| Role    | Can do |
|---------|--------|
| Admin   | Manage users (add, edit, deactivate, reset password, delete), all courses (assign teachers, enroll students), all exams, all results |
| Teacher | Own courses and enrollments, exams and questions (MCQ and essay), publish exams, grade essay answers, results of own courses, CSV export |
| Student | See published exams of enrolled courses, take an exam (timer, auto-save, resume), results and answer review, profile, change password |

## Typical workflow
1. Admin creates a Teacher and some Students (Users tab). New users must change their password at first login.
2. Admin (or the teacher) creates a Course; Enroll Students.
3. Teacher: Exams -> Add Exam -> Questions -> add questions -> Publish.
4. Student: Available Exams -> Start. MCQs are graded automatically on submit;
   essays appear under the teacher's "Grade Answers" tab. Status becomes Graded when nothing is pending.

## Project structure
```
Models/    User, Course, Exam, Question, Option, Answer, ExamSession
Data/      DatabaseHelper (reads App.config), UserRepository, CourseRepository,
           ExamRepository, QuestionRepository, AnswerRepository, ExamSessionRepository
Services/  AuthService (BCrypt), InactivityService (WinForms Timer), LockdownService (Win32 hook)
Forms/     LoginForm, ChangePasswordForm, AdminDashboardForm, TeacherDashboardForm,
           StudentDashboardForm, ExamForm, ExamReviewForm, ManageQuestionsForm,
           ExamEditorForm, CourseEditorForm, UserEditorForm, EnrollStudentsForm
           (+ DashboardBase shared by the three dashboards)
Controls/  ManageUsersControl, ManageCoursesControl, ManageExamsControl, ViewResultsControl,
           GradeAnswersControl, AvailableExamsControl, StudentResultsControl, StudentProfileControl
Helpers/   UI (factory helpers), DialogBase, AppConfig
```

## Configuration (App.config)
- `ExamDb` connection string (LocalDB by default; for SQL Express use `Server=.\SQLEXPRESS;...`)
- `InactivityTimeoutMinutes` automatic logout when idle (paused during an exam)
- `EnableLockdown` full-screen exam + keyboard lockdown

## Security notes
- Passwords: BCrypt (work factor 11), policy: 8+ characters with letters and digits.
- All SQL is parameterised. Login locks for 30 s after 5 failed attempts.
- Students can only start exams that are published and in a course they are enrolled in; one attempt per exam.
- Ctrl+Alt+Del cannot be blocked by any application; lockdown is a deterrent, not a proctoring system.
- Screens are built in code (no .Designer.cs files), so the Visual Studio designer is not used for them.
