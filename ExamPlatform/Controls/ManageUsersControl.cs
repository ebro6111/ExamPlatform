using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Controls
{
    /// <summary>Admin: create, edit, deactivate, reset and delete user accounts.</summary>
    public class ManageUsersControl : UserControl, IRefreshable
    {
        private readonly DataGridView grid = UI.Grid();
        private readonly TextBox txtSearch = UI.Txt(220);
        private DataTable _table;

        public ManageUsersControl()
        {
            Dock = DockStyle.Fill;
            var bar = UI.Bar(
                UI.Btn("Add User", (s, e) => AddUser(), UI.Primary, 110),
                UI.Btn("Edit", (s, e) => EditUser(), UI.Primary, 90),
                UI.Btn("Reset Password", (s, e) => ResetPassword(), UI.Neutral, 140),
                UI.Btn("Delete", (s, e) => DeleteUser(), UI.Danger, 90),
                UI.Lbl("Search:"),
                txtSearch);
            txtSearch.TextChanged += (s, e) => ApplyFilter();

            Controls.Add(grid);     // Fill first, then the docked bar
            Controls.Add(bar);
        }

        public void RefreshData()
        {
            _table = UserRepository.GetTable();
            grid.DataSource = _table;
            UI.HideCols(grid, "UserID");
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (_table == null) return;
            string text = new string((txtSearch.Text ?? "").Where(c => "'[]%*".IndexOf(c) < 0).ToArray()).Trim();
            _table.DefaultView.RowFilter = text.Length == 0
                ? ""
                : string.Format("[Full Name] LIKE '%{0}%' OR Username LIKE '%{0}%' OR Role LIKE '%{0}%'", text);
        }

        private void AddUser()
        {
            using (var f = new UserEditorForm(null))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                try
                {
                    UserRepository.Add(f.Result, f.InitialPassword);
                    RefreshData();
                }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private void EditUser()
        {
            int id = UI.SelectedId(grid, "UserID");
            if (id == 0) { UI.Warn("Select a user first."); return; }
            User user = UserRepository.GetById(id);
            if (user == null) { RefreshData(); return; }

            using (var f = new UserEditorForm(user))
            {
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;

                User me = AppSession.CurrentUser;
                if (id == me.UserID && (f.Result.Role != me.Role || !f.Result.IsActive))
                {
                    UI.Warn("You cannot change your own role or deactivate your own account.");
                    return;
                }
                try
                {
                    UserRepository.Update(f.Result);
                    RefreshData();
                }
                catch (Exception ex) { UI.DbError(ex); }
            }
        }

        private void ResetPassword()
        {
            int id = UI.SelectedId(grid, "UserID");
            if (id == 0) { UI.Warn("Select a user first."); return; }
            if (!UI.Confirm("Reset the password of '" + UI.SelectedText(grid, "Username") + "'?")) return;

            string temp = AuthService.GenerateTemporaryPassword();
            try
            {
                UserRepository.SetPassword(id, temp, true);
                UI.Info("Temporary password: " + temp + "\n\nGive it to the user. They must choose a new password at the next login.");
            }
            catch (Exception ex) { UI.DbError(ex); }
        }

        private void DeleteUser()
        {
            int id = UI.SelectedId(grid, "UserID");
            if (id == 0) { UI.Warn("Select a user first."); return; }
            if (id == AppSession.CurrentUser.UserID) { UI.Warn("You cannot delete your own account."); return; }
            if (!UI.Confirm("Delete '" + UI.SelectedText(grid, "Username") +
                            "'? Their enrollments and exam results will also be deleted.")) return;
            try
            {
                UserRepository.Delete(id);
                RefreshData();
            }
            catch (Exception ex) { UI.DbError(ex); }
        }
    }
}
