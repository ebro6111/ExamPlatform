using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Forms
{
    public class UserEditorForm : DialogBase
    {
        private readonly User _existing;
        private readonly TextBox txtName = UI.Txt();
        private readonly TextBox txtUser = UI.Txt();
        private readonly TextBox txtPass = UI.Txt(260, true);
        private readonly ComboBox cmbRole = UI.Combo();
        private readonly CheckBox chkActive = new CheckBox { Text = "Account is active", Checked = true, AutoSize = true };

        public User Result { get; private set; }
        public string InitialPassword { get { return txtPass.Text; } }

        public UserEditorForm(User existing)
            : base(existing == null ? "Add User" : "Edit User", 500, existing == null ? 380 : 300)
        {
            _existing = existing;
            cmbRole.Items.AddRange(Roles.All);

            AddField("Full name", txtName);
            AddField("Username", txtUser);
            AddField("Role", cmbRole);
            if (existing == null)
            {
                AddField("Initial password", txtPass);
                AddField("", UI.Lbl("The user must change it at first login.", false, 8.5F));
            }
            AddField("", chkActive);

            if (existing != null)
            {
                txtName.Text = existing.FullName;
                txtUser.Text = existing.Username;
                cmbRole.SelectedItem = existing.Role;
                chkActive.Checked = existing.IsActive;
            }
            else
            {
                cmbRole.SelectedItem = Roles.Student;
            }
        }

        protected override bool OnSave()
        {
            string name = txtName.Text.Trim();
            string username = txtUser.Text.Trim();

            if (name.Length == 0) { UI.Warn("Enter the full name."); return false; }
            if (username.Length < 3 || username.Contains(" "))
            {
                UI.Warn("The username must be at least 3 characters and contain no spaces.");
                return false;
            }
            if (cmbRole.SelectedItem == null) { UI.Warn("Choose a role."); return false; }

            if (_existing == null)
            {
                string error = AuthService.ValidatePassword(txtPass.Text);
                if (error != null) { UI.Warn(error); return false; }
            }

            int id = _existing == null ? 0 : _existing.UserID;
            if (UserRepository.UsernameExists(username, id))
            {
                UI.Warn("That username is already taken.");
                return false;
            }

            Result = new User
            {
                UserID = id,
                FullName = name,
                Username = username,
                Role = (string)cmbRole.SelectedItem,
                IsActive = chkActive.Checked
            };
            return true;
        }
    }
}
