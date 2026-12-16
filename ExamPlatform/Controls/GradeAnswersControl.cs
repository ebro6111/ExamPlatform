using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Teacher: mark the essay answers that automatic grading cannot score.</summary>
    public class GradeAnswersControl : UserControl, IRefreshable
    {
        private readonly User _user;
        private readonly DataGridView grid = UI.Grid();
        private readonly TextBox txtQuestion = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        private readonly TextBox txtAnswer = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
        private readonly NumericUpDown numMarks = new NumericUpDown { DecimalPlaces = 1, Increment = 0.5M, Minimum = 0, Maximum = 100, Width = 90 };
        private readonly Label lblMax = UI.Lbl("/ 0");
        private readonly TextBox txtFeedback = UI.Txt(420);
        private readonly Label lblEmpty = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = UI.Neutral };

        public GradeAnswersControl(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;

            var bar = UI.Bar(UI.Btn("Refresh", (s, e) => RefreshData(), UI.Neutral, 100),
                             UI.Lbl("Essay answers waiting for a mark:"));

            // ---- detail panel (bottom) ----
            var detail = new Panel { Dock = DockStyle.Bottom, Height = 300, Padding = new Padding(8) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var markRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
            markRow.Controls.Add(UI.Lbl("Marks:"));
            markRow.Controls.Add(numMarks);
            markRow.Controls.Add(lblMax);
            markRow.Controls.Add(UI.Lbl("Feedback:"));
            markRow.Controls.Add(txtFeedback);
            markRow.Controls.Add(UI.Btn("Save Grade", (s, e) => SaveGrade(), UI.Success, 120));

            layout.Controls.Add(UI.Lbl("Question", true), 0, 0);
            layout.Controls.Add(txtQuestion, 0, 1);
            layout.Controls.Add(UI.Lbl("Student's answer", true), 0, 2);
            layout.Controls.Add(txtAnswer, 0, 3);
            layout.Controls.Add(markRow, 0, 4);
            detail.Controls.Add(layout);

            Controls.Add(grid);      // Fill first, then edge-docked controls
            Controls.Add(detail);
            Controls.Add(bar);

            grid.SelectionChanged += (s, e) => ShowDetail();
        }

        public void RefreshData()
        {
            int? teacher = _user.Role == Roles.Admin ? (int?)null : _user.UserID;
            grid.DataSource = AnswerRepository.GetUngradedEssays(teacher);
            UI.HideCols(grid, "AnswerID", "SessionID");
            ShowDetail();
        }

        private void ShowDetail()
        {
            DataGridViewRow row = grid.CurrentRow;
            if (row == null || !grid.Columns.Contains("AnswerID"))
            {
                txtQuestion.Text = "";
                txtAnswer.Text = "";
                txtFeedback.Text = "";
                numMarks.Value = 0;
                lblMax.Text = "/ 0";
                return;
            }

            decimal max = Convert.ToDecimal(row.Cells["Max Marks"].Value);
            txtQuestion.Text = Convert.ToString(row.Cells["Question"].Value);
            txtAnswer.Text = Convert.ToString(row.Cells["Answer"].Value);
            txtFeedback.Text = "";
            numMarks.Maximum = max;
            numMarks.Value = 0;
            lblMax.Text = "/ " + max.ToString("0.##");
        }

        private void SaveGrade()
        {
            DataGridViewRow row = grid.CurrentRow;
            if (row == null) { UI.Warn("There is no answer selected."); return; }

            int answerId = Convert.ToInt32(row.Cells["AnswerID"].Value);
            int sessionId = Convert.ToInt32(row.Cells["SessionID"].Value);
            try
            {
                AnswerRepository.AwardMarks(answerId, numMarks.Value, txtFeedback.Text.Trim());
                ExamSessionRepository.RecalculateScore(sessionId);
                RefreshData();
            }
            catch (Exception ex)
            {
                UI.DbError(ex);
            }
        }
    }
}
