using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Student: own finished exams, with a review of every answer once the exam is fully graded.</summary>
    public class StudentResultsControl : UserControl, IRefreshable
    {
        private readonly User _student;
        private readonly DataGridView grid = UI.Grid();

        public StudentResultsControl(User student)
        {
            _student = student;
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Review Answers", (s, e) => Review(), UI.Primary, 160),
                UI.Btn("Refresh", (s, e) => RefreshData(), UI.Neutral, 100));
            Controls.Add(grid);
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            grid.DataSource = ExamSessionRepository.GetStudentResults(_student.UserID);
            UI.HideCols(grid, "SessionID");
        }

        private void Review()
        {
            int id = UI.SelectedId(grid, "SessionID");
            if (id == 0) { UI.Warn("Select a result first."); return; }
            if (UI.SelectedText(grid, "Status") != SessionStatus.Graded)
            {
                UI.Info("This exam is still waiting for your teacher to grade the essay questions.");
                return;
            }
            using (var f = new ExamReviewForm(id))
                f.ShowDialog(FindForm());
        }
    }
}
