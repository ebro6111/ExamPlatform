using System;
using System.Drawing;
using System.Windows.Forms;

namespace ExamPlatform.Helpers
{
    /// <summary>
    /// Base class for small modal editors: a two-column field table plus OK / Cancel.
    /// Override OnSave(); return true to close with DialogResult.OK.
    /// </summary>
    public class DialogBase : Form
    {
        protected readonly TableLayoutPanel Table = new TableLayoutPanel();

        public DialogBase(string title, int width, int height, bool showCancel = true)
        {
            Text = title;
            ClientSize = new Size(width, height);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ControlBox = showCancel;
            Font = new Font("Segoe UI", 10F);

            Table.Dock = DockStyle.Fill;
            Table.ColumnCount = 2;
            Table.Padding = new Padding(16);
            Table.AutoScroll = true;
            Table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            Table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(12, 10, 12, 0)
            };
            Button ok = UI.Btn("OK", (s, e) => TrySave(), UI.Primary, 100);
            bar.Controls.Add(ok);
            AcceptButton = ok;
            if (showCancel)
            {
                Button cancel = UI.Btn("Cancel", (s, e) => { DialogResult = DialogResult.Cancel; }, UI.Neutral, 100);
                bar.Controls.Add(cancel);
                CancelButton = cancel;
            }

            Controls.Add(Table);   // Fill first, then the docked bar
            Controls.Add(bar);
        }

        protected void AddField(string label, Control control)
        {
            int row = Table.RowCount;
            Table.RowCount = row + 1;
            Table.Controls.Add(UI.Lbl(label), 0, row);
            control.Margin = new Padding(0, 3, 0, 8);
            Table.Controls.Add(control, 1, row);
        }

        private void TrySave()
        {
            try
            {
                if (OnSave()) DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                UI.DbError(ex);
            }
        }

        protected virtual bool OnSave()
        {
            return true;
        }
    }
}
