using System;
using System.Windows.Forms;
using ExamPlatform.Data;
using ExamPlatform.Forms;

namespace ExamPlatform
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                // Creates the database, tables and the default admin on first run.
                DatabaseHelper.EnsureDatabase();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "The database could not be prepared.\n\n" + ex.Message,
                    "Database error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new LoginForm());
        }
    }
}
