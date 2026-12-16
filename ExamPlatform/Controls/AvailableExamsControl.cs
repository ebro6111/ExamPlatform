using System;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Controls
{
    /// <summary>Student: published exams of enrolled courses that have not been submitted yet.</summary>
    public class AvailableExamsControl : UserControl, IRefreshable
    {
        private readonly User _student;
        private readonly DataGridView grid = UI.Grid();

        public AvailableExamsControl(User student)
        {
            _student = student;
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Start / Resume Exam", (s, e) => StartExam(), UI.Success, 190),
                UI.Btn("Refresh", (s, e) => RefreshData(), UI.Neutral, 100),
                UI.Lbl("One attempt per exam. The timer keeps running if you leave."));
            Controls.Add(grid);
            Controls.Add(bar);
            grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) StartExam(); };
        }

        public void RefreshData()
        {
            grid.DataSource = ExamRepository.GetAvailableForStudent(_student.UserID);
            UI.HideCols(grid, "ExamID");
        }

        private void StartExam()
        {
            int id = UI.SelectedId(grid, "ExamID");
            if (id == 0) { UI.Warn("Select an exam first."); return; }

            Exam exam = ExamRepository.GetById(id);
            if (exam == null) { RefreshData(); return; }

            bool resume = UI.SelectedText(grid, "Status") == "In progress";
            string message = (resume ? "Resume" : "Start") + " '" + exam.Title + "'?\n\n" +
                             "Duration: " + exam.DurationMinutes + " minutes. The timer cannot be paused." +
                             (AppConfig.EnableLockdown
                                 ? "\nThe exam opens full-screen; switching to other programs is blocked."
                                 : "");
            if (!UI.Confirm(message)) return;

            // No idle logout while an exam is open.
            if (AppSession.Inactivity != null) AppSession.Inactivity.Stop();
            try
            {
                using (var form = new ExamForm(exam, _student))
                    form.ShowDialog(FindForm());
            }
            catch (Exception ex)
            {
                UI.Error(ex.Message);
            }
            finally
            {
                if (AppSession.Inactivity != null) AppSession.Inactivity.Start();
            }
            RefreshData();
        }
    }
}
