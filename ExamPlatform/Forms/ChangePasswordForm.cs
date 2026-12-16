using System.Windows.Forms;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Forms
{
    /// <summary>forced = true when the account must change its password before continuing (no Cancel).</summary>
    public class ChangePasswordForm : DialogBase
    {
        private readonly User _user;
        private readonly TextBox txtCurrent = UI.Txt(260, true);
        private readonly TextBox txtNew = UI.Txt(260, true);
        private readonly TextBox txtConfirm = UI.Txt(260, true);

        public ChangePasswordForm(User user, bool forced)
            : base("Change Password", 480, forced ? 330 : 300, !forced)
        {
            _user = user;
            if (forced)
            {
                var note = UI.Lbl("You must choose a new password before you can continue.", true, 9.5F);
                note.ForeColor = UI.Danger;
                AddField("", note);
            }
            AddField("Current password", txtCurrent);
            AddField("New password", txtNew);
            AddField("Confirm new", txtConfirm);
            AddField("", UI.Lbl("At least 8 characters, with letters and numbers.", false, 8.5F));
        }

        protected override bool OnSave()
        {
            if (txtNew.Text != txtConfirm.Text)
            {
                UI.Warn("The new password and its confirmation do not match.");
                return false;
            }

            string error = AuthService.ChangePassword(_user.UserID, txtCurrent.Text, txtNew.Text);
            if (error != null)
            {
                UI.Warn(error);
                return false;
            }

            UI.Info("Your password was changed.");
            return true;
        }
    }
}
