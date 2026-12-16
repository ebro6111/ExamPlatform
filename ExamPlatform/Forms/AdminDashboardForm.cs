using ExamPlatform.Controls;
using ExamPlatform.Data;

namespace ExamPlatform.Forms
{
    public class AdminDashboardForm : DashboardBase
    {
        public AdminDashboardForm() : base("Admin Dashboard")
        {
            var admin = Services.AppSession.CurrentUser;
            AddTab("Overview", new OverviewControl("Overview", () => StatsRepository.ForAdmin()));
            AddTab("Users", new ManageUsersControl());
            AddTab("Courses", new ManageCoursesControl(admin));
            AddTab("Exams", new ManageExamsControl(admin));
            AddTab("Results", new ViewResultsControl(admin));
        }
    }
}
