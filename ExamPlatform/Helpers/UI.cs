using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ExamPlatform.Data;

namespace ExamPlatform.Helpers
{
    /// <summary>Small factory/helper methods so every screen looks and behaves the same.</summary>
    public static class UI
    {
        public static readonly Color Primary = Color.FromArgb(0, 102, 204);
        public static readonly Color Danger = Color.FromArgb(200, 50, 50);
        public static readonly Color Neutral = Color.FromArgb(108, 117, 125);
        public static readonly Color Success = Color.FromArgb(40, 150, 80);
        public static readonly Color Sidebar = Color.FromArgb(22, 31, 56);
        public static readonly Color SidebarHover = Color.FromArgb(38, 50, 84);
        public static readonly Color Background = Color.FromArgb(240, 243, 249);
        public static readonly Color TextDark = Color.FromArgb(33, 41, 66);

        public static Color Darken(Color c)
        {
            return Color.FromArgb(c.A, (int)(c.R * 0.85), (int)(c.G * 0.85), (int)(c.B * 0.85));
        }

        public static Button Btn(string text, EventHandler click, Color? color = null, int width = 120)
        {
            var b = new Button
            {
                Text = text,
                Width = width,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = color ?? Primary,
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 0),
                UseVisualStyleBackColor = false
            };
            b.FlatAppearance.BorderSize = 0;
            Color normal = b.BackColor;
            Color hover = Darken(normal);
            b.MouseEnter += (s, e) => { if (b.Enabled) b.BackColor = hover; };
            b.MouseLeave += (s, e) => b.BackColor = normal;
            if (click != null) b.Click += click;
            return b;
        }

        public static Label Lbl(string text, bool bold = false, float size = 10F)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                Margin = new Padding(0, 7, 8, 0)
            };
        }

        public static TextBox Txt(int width = 260, bool password = false)
        {
            return new TextBox { Width = width, UseSystemPasswordChar = password };
        }

        public static ComboBox Combo(int width = 260)
        {
            return new ComboBox { Width = width, DropDownStyle = ComboBoxStyle.DropDownList };
        }

        public static DataGridView Grid()
        {
            var g = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None
            };
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            g.RowTemplate.Height = 32;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 238, 248);
            g.ColumnHeadersDefaultCellStyle.ForeColor = TextDark;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 6, 6, 6);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 238, 248);
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextDark;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.GridColor = Color.FromArgb(228, 232, 240);
            g.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
            g.DefaultCellStyle.SelectionBackColor = Primary;
            g.DefaultCellStyle.SelectionForeColor = Color.White;
            return g;
        }

        public static void HideCols(DataGridView grid, params string[] names)
        {
            foreach (string n in names)
                if (grid.Columns.Contains(n)) grid.Columns[n].Visible = false;
        }

        /// <summary>A toolbar docked to the top. Add the grid (Fill) to the parent BEFORE adding the bar.</summary>
        public static FlowLayoutPanel Bar(params Control[] items)
        {
            var p = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 54,
                Padding = new Padding(8, 10, 0, 0),
                BackColor = Color.White,
                WrapContents = false
            };
            p.Controls.AddRange(items);
            return p;
        }

        public static int SelectedId(DataGridView grid, string column)
        {
            if (grid.CurrentRow == null || !grid.Columns.Contains(column)) return 0;
            object v = grid.CurrentRow.Cells[column].Value;
            return (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
        }

        public static string SelectedText(DataGridView grid, string column)
        {
            if (grid.CurrentRow == null || !grid.Columns.Contains(column)) return "";
            object v = grid.CurrentRow.Cells[column].Value;
            return (v == null || v == DBNull.Value) ? "" : Convert.ToString(v);
        }

        // ---------------- messages ----------------
        public static void Info(string text)
        {
            MessageBox.Show(text, "Exam Platform", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Warn(string text)
        {
            MessageBox.Show(text, "Exam Platform", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static void Error(string text)
        {
            MessageBox.Show(text, "Exam Platform", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static bool Confirm(string text)
        {
            return MessageBox.Show(text, "Exam Platform", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                   == DialogResult.Yes;
        }

        public static void DbError(Exception ex)
        {
            string message;
            if (DatabaseHelper.IsUniqueViolation(ex))
                message = "That value already exists (duplicate).";
            else if (DatabaseHelper.IsForeignKeyViolation(ex))
                message = "This record is still used by other data (for example a teacher who still has courses) " +
                          "and cannot be changed or deleted.";
            else
                message = ex.Message;
            Error(message);
        }

        // ---------------- CSV export ----------------
        public static void ExportCsv(DataView view, params string[] skipColumns)
        {
            using (var dialog = new SaveFileDialog { Filter = "CSV file (*.csv)|*.csv", FileName = "results.csv" })
            {
                if (dialog.ShowDialog() != DialogResult.OK) return;

                var cols = view.Table.Columns.Cast<DataColumn>()
                    .Where(c => !skipColumns.Contains(c.ColumnName)).ToList();

                var sb = new StringBuilder();
                sb.AppendLine(string.Join(",", cols.Select(c => Csv(c.ColumnName))));
                foreach (DataRowView row in view)
                    sb.AppendLine(string.Join(",", cols.Select(c => Csv(Convert.ToString(row[c.ColumnName])))));

                File.WriteAllText(dialog.FileName, sb.ToString(), new UTF8Encoding(true));
                Info("Exported " + view.Count + " row(s).");
            }
        }

        private static string Csv(string value)
        {
            value = value ?? "";
            // Stop spreadsheet formula injection from user-entered text.
            if (value.Length > 1 && "=+-@".IndexOf(value[0]) >= 0) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
