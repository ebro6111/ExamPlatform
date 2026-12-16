using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Student: account details, enrolled courses, simple statistics and password change.</summary>
    public class StudentProfileControl : UserControl, IRefreshable
    {
        private readonly User _student;
        private readonly Label lblInfo = new Label { AutoSize = true, Font = new Font("Segoe UI", 11F), Location = new Point(16, 16) };
        private readonly Label lblStats = new Label { AutoSize = true, Font = new Font("Segoe UI", 11F), Location = new Point(16, 100) };
        private readonly DataGridView grid = UI.Grid();

        public StudentProfileControl(User student)
        {
            _student = student;
            Dock = DockStyle.Fill;

            var top = new Panel { Dock = DockStyle.Top, Height = 200 };
            var btn = UI.Btn("Change Password", (s, e) => ChangePassword(), UI.Neutral, 160);
            btn.Location = new Point(16, 150);
            top.Controls.Add(lblInfo);
            top.Controls.Add(lblStats);
            top.Controls.Add(btn);

            var caption = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "My courses",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Padding = new Padding(16, 4, 0, 0)
            };

            Controls.Add(grid);      // Fill first, then edge-docked controls
            Controls.Add(caption);
            Controls.Add(top);
        }

        public void RefreshData()
        {
            User fresh = UserRepository.GetById(_student.UserID) ?? _student;
            lblInfo.Text = "Name: " + fresh.FullName + "\nUsername: " + fresh.Username + "\nRole: " + fresh.Role;

            DataTable results = ExamSessionRepository.GetStudentResults(_student.UserID);
            object avg = results.Compute("AVG([Percent])", "Status = 'Graded'");
            string average = (avg == null || avg == DBNull.Value) ? "-" : Convert.ToDouble(avg).ToString("0.0") + "%";
            lblStats.Text = "Exams taken: " + results.Rows.Count + "\nAverage score (graded exams): " + average;

            grid.DataSource = CourseRepository.GetForStudentTable(_student.UserID);
        }

        private void ChangePassword()
        {
            using (var f = new ChangePasswordForm(_student, false))
                f.ShowDialog(FindForm());
        }
    }
}
