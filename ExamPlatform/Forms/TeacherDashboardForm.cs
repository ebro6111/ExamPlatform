using ExamPlatform.Controls;
using ExamPlatform.Data;

namespace ExamPlatform.Forms
{
    public class TeacherDashboardForm : DashboardBase
    {
        public TeacherDashboardForm() : base("Teacher Dashboard")
        {
            var teacher = Services.AppSession.CurrentUser;
            AddTab("Overview", new OverviewControl("Overview", () => StatsRepository.ForTeacher(teacher.UserID)));
            AddTab("My Courses", new ManageCoursesControl(teacher));
            AddTab("My Exams", new ManageExamsControl(teacher));
            AddTab("Grade Answers", new GradeAnswersControl(teacher));
            AddTab("Results", new ViewResultsControl(teacher));
        }
    }
}
