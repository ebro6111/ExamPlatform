using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;

namespace ExamPlatform.Controls
{
    /// <summary>Results of all students (admin) or of the teacher's own courses, with search, detail view and CSV export.</summary>
    public class ViewResultsControl : UserControl, IRefreshable
    {
        private readonly User _user;
        private readonly DataGridView grid = UI.Grid();
        private readonly TextBox txtSearch = UI.Txt(220);
        private DataTable _table;

        public ViewResultsControl(User user)
        {
            _user = user;
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Refresh", (s, e) => RefreshData(), UI.Neutral, 100),
                UI.Btn("View Details", (s, e) => ViewDetails(), UI.Primary, 130),
                UI.Btn("Export CSV", (s, e) => Export(), UI.Success, 120),
                UI.Lbl("Search:"),
                txtSearch);
            txtSearch.TextChanged += (s, e) => ApplyFilter();
            Controls.Add(grid);
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            int? teacher = _user.Role == Roles.Admin ? (int?)null : _user.UserID;
            _table = ExamSessionRepository.GetResults(teacher);
            grid.DataSource = _table;
            UI.HideCols(grid, "SessionID");
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (_table == null) return;
            string text = new string((txtSearch.Text ?? "").Where(c => "'[]%*".IndexOf(c) < 0).ToArray()).Trim();
            _table.DefaultView.RowFilter = text.Length == 0
                ? ""
                : string.Format("Student LIKE '%{0}%' OR Course LIKE '%{0}%' OR Exam LIKE '%{0}%' OR Status LIKE '%{0}%'", text);
        }

        private void ViewDetails()
        {
            int id = UI.SelectedId(grid, "SessionID");
            if (id == 0) { UI.Warn("Select a result first."); return; }
            using (var f = new ExamReviewForm(id))
                f.ShowDialog(FindForm());
        }

        private void Export()
        {
            if (_table == null || _table.DefaultView.Count == 0) { UI.Warn("There is nothing to export."); return; }
            try { UI.ExportCsv(_table.DefaultView, "SessionID"); }
            catch (Exception ex) { UI.Error("Export failed: " + ex.Message); }
        }
    }
}
