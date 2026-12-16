using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Helpers;

namespace ExamPlatform.Controls
{
    /// <summary>A page of statistic cards. The numbers come from the loader delegate each time it is shown.</summary>
    public class OverviewControl : UserControl, IRefreshable
    {
        private static readonly Color[] Accents =
        {
            UI.Primary, UI.Success, Color.FromArgb(230, 126, 34),
            Color.FromArgb(142, 68, 173), Color.FromArgb(22, 160, 133), UI.Danger
        };

        private readonly Func<List<StatItem>> _loader;
        private readonly FlowLayoutPanel _flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(14)
        };

        public OverviewControl(string heading, Func<List<StatItem>> loader)
        {
            _loader = loader;
            Dock = DockStyle.Fill;

            var title = new Label
            {
                Dock = DockStyle.Top,
                Height = 60,
                Text = heading,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = UI.TextDark,
                Padding = new Padding(22, 16, 0, 0)
            };
            Controls.Add(_flow);      // Fill first, then the docked heading
            Controls.Add(title);
        }

        public void RefreshData()
        {
            List<StatItem> items = _loader();
            _flow.SuspendLayout();
            foreach (Control old in _flow.Controls.Cast<Control>().ToList()) old.Dispose();
            for (int i = 0; i < items.Count; i++)
                _flow.Controls.Add(MakeCard(items[i], Accents[i % Accents.Length]));
            _flow.ResumeLayout();
        }

        private static Control MakeCard(StatItem item, Color accent)
        {
            var card = new Panel
            {
                Size = new Size(250, 122),
                Margin = new Padding(10),
                BackColor = UI.Background
            };
            var strip = new Panel { Dock = DockStyle.Left, Width = 7, BackColor = accent };
            var value = new Label
            {
                Text = item.Value,
                AutoSize = false,
                Location = new Point(24, 14),
                Size = new Size(215, 56),
                Font = new Font("Segoe UI", 26F, FontStyle.Bold),
                ForeColor = accent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var caption = new Label
            {
                Text = item.Title,
                AutoSize = false,
                Location = new Point(24, 74),
                Size = new Size(215, 30),
                Font = new Font("Segoe UI", 11F),
                ForeColor = UI.Neutral
            };
            card.Controls.Add(value);
            card.Controls.Add(caption);
            card.Controls.Add(strip);
            return card;
        }
    }
}
