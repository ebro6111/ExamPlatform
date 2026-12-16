using ExamPlatform.Controls;
using ExamPlatform.Data;

namespace ExamPlatform.Forms
{
    public class StudentDashboardForm : DashboardBase
    {
        public StudentDashboardForm() : base("Student Dashboard")
        {
            var student = Services.AppSession.CurrentUser;
            AddTab("Overview", new OverviewControl("Overview", () => StatsRepository.ForStudent(student.UserID)));
            AddTab("Available Exams", new AvailableExamsControl(student));
            AddTab("My Results", new StudentResultsControl(student));
            AddTab("My Profile", new StudentProfileControl(student));
        }
    }
}
