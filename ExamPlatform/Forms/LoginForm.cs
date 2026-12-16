using System;
using System.Drawing;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Forms
{
    public class LoginForm : Form
    {
        private readonly TextBox txtUser = UI.Txt(280);
        private readonly TextBox txtPass = UI.Txt(280, true);
        private readonly Label lblStatus = new Label();
        private int _failedAttempts;
        private DateTime _lockedUntil = DateTime.MinValue;

        public LoginForm()
        {
            Text = "Exam Platform - Login";
            ClientSize = new Size(860, 520);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            // ---------- left brand panel ----------
            var brand = new Panel { Dock = DockStyle.Left, Width = 380, BackColor = UI.Sidebar };
            var accent = new Panel { BackColor = UI.Primary, Location = new Point(44, 140), Size = new Size(60, 5) };
            var brandTitle = new Label
            {
                Text = "Exam\nPlatform",
                Font = new Font("Segoe UI", 30F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(40, 156),
                Size = new Size(320, 120)
            };
            var brandText = new Label
            {
                Text = "Create, take and grade exams\nsecurely - all in one place.",
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(170, 185, 215),
                Location = new Point(44, 290),
                Size = new Size(320, 70)
            };
            brand.Controls.AddRange(new Control[] { accent, brandTitle, brandText });

            // ---------- right sign-in panel ----------
            var form = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            var hello = new Label
            {
                Text = "Welcome back",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = UI.TextDark,
                Location = new Point(60, 66),
                Size = new Size(380, 46)
            };
            var sub = new Label
            {
                Text = "Sign in to continue",
                ForeColor = UI.Neutral,
                Location = new Point(62, 116),
                Size = new Size(360, 26)
            };

            Label l1 = MakeCaption("USERNAME", 172);
            txtUser.Font = new Font("Segoe UI", 12F);
            txtUser.Width = 360;
            txtUser.Location = new Point(60, 196);

            Label l2 = MakeCaption("PASSWORD", 252);
            txtPass.Font = new Font("Segoe UI", 12F);
            txtPass.Width = 360;
            txtPass.Location = new Point(60, 276);

            Button btnLogin = UI.Btn("Login", (s, e) => DoLogin(), UI.Primary, 360);
            btnLogin.Height = 46;
            btnLogin.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnLogin.Location = new Point(60, 340);

            Button btnExit = UI.Btn("Exit", (s, e) => Close(), UI.Neutral, 360);
            btnExit.Height = 38;
            btnExit.Location = new Point(60, 396);

            lblStatus.ForeColor = UI.Danger;
            lblStatus.Location = new Point(60, 450);
            lblStatus.Size = new Size(360, 44);

            form.Controls.AddRange(new Control[] { hello, sub, l1, txtUser, l2, txtPass, btnLogin, btnExit, lblStatus });

            Controls.Add(form);      // Fill first, then the docked brand panel
            Controls.Add(brand);
            AcceptButton = btnLogin;
            Shown += (s, e) => ShowLogoutReason();
        }

        private static Label MakeCaption(string text, int top)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = UI.Neutral,
                Location = new Point(62, top)
            };
        }

        private void ShowLogoutReason()
        {
            if (!string.IsNullOrEmpty(AppSession.LogoutReason))
            {
                lblStatus.Text = AppSession.LogoutReason;
                AppSession.LogoutReason = null;
            }
        }

        private void DoLogin()
        {
            if (DateTime.Now < _lockedUntil)
            {
                int seconds = (int)Math.Ceiling((_lockedUntil - DateTime.Now).TotalSeconds);
                lblStatus.Text = "Too many failed attempts. Try again in " + seconds + " s.";
                return;
            }

            string username = txtUser.Text.Trim();
            string password = txtPass.Text;
            if (username.Length == 0 || password.Length == 0)
            {
                lblStatus.Text = "Enter your username and password.";
                return;
            }

            User user;
            try
            {
                Cursor = Cursors.WaitCursor;
                user = AuthService.Login(username, password);
            }
            catch (InvalidOperationException ex)       // disabled account
            {
                lblStatus.Text = ex.Message;
                return;
            }
            catch (Exception ex)
            {
                UI.Error(ex.Message);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (user == null)
            {
                _failedAttempts++;
                txtPass.Clear();
                if (_failedAttempts >= 5)
                {
                    _failedAttempts = 0;
                    _lockedUntil = DateTime.Now.AddSeconds(30);
                    lblStatus.Text = "Too many failed attempts. Locked for 30 seconds.";
                }
                else
                {
                    lblStatus.Text = "Invalid username or password.";
                }
                return;
            }

            _failedAttempts = 0;
            lblStatus.Text = "";
            EnterApplication(user);
        }

        private void EnterApplication(User user)
        {
            AppSession.CurrentUser = user;

            if (user.MustChangePassword)
            {
                using (var change = new ChangePasswordForm(user, true))
                {
                    if (change.ShowDialog(this) != DialogResult.OK)
                    {
                        AppSession.CurrentUser = null;
                        txtPass.Clear();
                        return;
                    }
                }
            }

            Hide();
            try
            {
                Form dashboard;
                switch (user.Role)
                {
                    case Roles.Admin: dashboard = new AdminDashboardForm(); break;
                    case Roles.Teacher: dashboard = new TeacherDashboardForm(); break;
                    default: dashboard = new StudentDashboardForm(); break;
                }
                using (dashboard)
                {
                    dashboard.ShowDialog();
                }
            }
            finally
            {
                AppSession.CurrentUser = null;
                txtUser.Clear();
                txtPass.Clear();
                Show();
                txtUser.Focus();
                ShowLogoutReason();
            }
        }
    }
}
