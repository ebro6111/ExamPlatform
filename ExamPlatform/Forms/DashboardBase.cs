using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Controls;
using ExamPlatform.Helpers;
using ExamPlatform.Models;
using ExamPlatform.Services;

namespace ExamPlatform.Forms
{
    /// <summary>
    /// Shared shell of the three dashboards: dark sidebar with navigation, top bar with the page title,
    /// content area, logout and inactivity timeout. Derived classes only call AddTab().
    /// </summary>
    public abstract class DashboardBase : Form
    {
        private readonly Panel _sidebar = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = UI.Sidebar };
        private readonly FlowLayoutPanel _nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = UI.Sidebar,
            Padding = new Padding(0, 6, 0, 0)
        };
        private readonly Panel _top = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Color.White };
        private readonly Panel _content = new Panel { Dock = DockStyle.Fill, BackColor = UI.Background, Padding = new Padding(20) };
        private readonly Label _lblPage = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            ForeColor = UI.TextDark,
            Location = new Point(24, 18)
        };
        private readonly Label _lblUser = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = UI.Neutral,
            Top = 24
        };

        private readonly List<string> _titles = new List<string>();
        private readonly List<Control> _views = new List<Control>();
        private readonly List<Panel> _cards = new List<Panel>();
        private readonly List<Button> _navButtons = new List<Button>();
        private int _selected = -1;
        private InactivityService _inactivity;

        protected DashboardBase(string title)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 640);
            Font = new Font("Segoe UI", 10F);

            User u = AppSession.CurrentUser;

            // ---------- sidebar: brand (top), navigation (fill), user box (bottom) ----------
            var brand = new Label
            {
                Dock = DockStyle.Top,
                Height = 84,
                Text = "Exam Platform",
                Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(24, 0, 0, 0)
            };

            var userBox = new Panel { Dock = DockStyle.Bottom, Height = 170, BackColor = UI.Sidebar };
            var lblName = new Label
            {
                Text = u.FullName,
                AutoSize = false,
                Location = new Point(24, 14),
                Size = new Size(204, 26),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White
            };
            var lblRole = new Label
            {
                Text = u.Role,
                AutoSize = false,
                Location = new Point(24, 40),
                Size = new Size(204, 22),
                ForeColor = Color.FromArgb(150, 165, 200)
            };
            Button btnPassword = UI.Btn("Change Password", (s, e) => ChangePassword(), UI.SidebarHover, 204);
            Button btnLogout = UI.Btn("Logout", (s, e) => Logout(), UI.Danger, 204);
            btnPassword.Location = new Point(24, 78);
            btnLogout.Location = new Point(24, 122);
            btnPassword.Height = 36;
            btnLogout.Height = 36;
            btnPassword.Font = new Font("Segoe UI", 9.5F);
            btnLogout.Font = new Font("Segoe UI", 9.5F);
            userBox.Controls.AddRange(new Control[] { lblName, lblRole, btnPassword, btnLogout });

            _sidebar.Controls.Add(_nav);        // Fill first, then Bottom, then Top
            _sidebar.Controls.Add(userBox);
            _sidebar.Controls.Add(brand);

            // ---------- top bar ----------
            _lblUser.Text = u.FullName + "  (" + u.Role + ")";
            _top.Controls.Add(_lblPage);
            _top.Controls.Add(_lblUser);
            _top.Resize += (s, e) => PositionTopBar();

            // Fill first; Top docks next, the Left sidebar (added last) takes the full height.
            Controls.Add(_content);
            Controls.Add(_top);
            Controls.Add(_sidebar);

            Shown += (s, e) =>
            {
                PositionTopBar();
                StartInactivity();
                ShowView(0);
            };
            FormClosed += (s, e) => StopInactivity();
        }

        private void PositionTopBar()
        {
            _lblUser.Left = _top.Width - _lblUser.Width - 24;
        }

        /// <summary>Adds a page to the sidebar menu. The first page added is shown first.</summary>
        protected void AddTab(string title, Control content)
        {
            content.Dock = DockStyle.Fill;
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(6) };
            card.Controls.Add(content);

            int index = _views.Count;
            _titles.Add(title);
            _views.Add(content);
            _cards.Add(card);

            var button = new Button
            {
                Text = "   " + title,
                Width = 250,
                Height = 50,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = UI.Sidebar,
                ForeColor = Color.Gainsboro,
                Font = new Font("Segoe UI", 11F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(14, 0, 0, 0),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.Click += (s, e) => ShowView(index);
            button.MouseEnter += (s, e) => { if (_selected != index) button.BackColor = UI.SidebarHover; };
            button.MouseLeave += (s, e) => { if (_selected != index) button.BackColor = UI.Sidebar; };
            _navButtons.Add(button);
            _nav.Controls.Add(button);
        }

        private void ShowView(int index)
        {
            if (index < 0 || index >= _views.Count) return;
            _selected = index;

            _content.SuspendLayout();
            _content.Controls.Clear();
            _content.Controls.Add(_cards[index]);
            _content.ResumeLayout();

            _lblPage.Text = _titles[index];
            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool active = i == index;
                _navButtons[i].BackColor = active ? UI.Primary : UI.Sidebar;
                _navButtons[i].ForeColor = active ? Color.White : Color.Gainsboro;
                _navButtons[i].Font = new Font("Segoe UI", 11F, active ? FontStyle.Bold : FontStyle.Regular);
            }

            var refreshable = _views[index] as IRefreshable;
            if (refreshable == null) return;
            try
            {
                refreshable.RefreshData();
            }
            catch (Exception ex)
            {
                UI.DbError(ex);
            }
        }

        private void ChangePassword()
        {
            using (var f = new ChangePasswordForm(AppSession.CurrentUser, false))
                f.ShowDialog(this);
        }

        private void Logout()
        {
            if (UI.Confirm("Do you want to log out?")) Close();
        }

        // ---------------- inactivity ----------------
        private void StartInactivity()
        {
            _inactivity = new InactivityService(TimeSpan.FromMinutes(AppConfig.InactivityMinutes));
            _inactivity.TimedOut += (s, e) => ForceLogout();
            AppSession.Inactivity = _inactivity;
            _inactivity.Start();
        }

        private void StopInactivity()
        {
            if (_inactivity != null)
            {
                _inactivity.Dispose();
                _inactivity = null;
            }
            AppSession.Inactivity = null;
        }

        private void ForceLogout()
        {
            AppSession.LogoutReason = "You were logged out after " + AppConfig.InactivityMinutes + " minutes of inactivity.";
            // Close open dialogs first (newest first), then this dashboard. The login form stays.
            foreach (Form f in Application.OpenForms.Cast<Form>().Reverse().ToList())
            {
                if (f is LoginForm) continue;
                f.Close();
            }
        }
    }
}
