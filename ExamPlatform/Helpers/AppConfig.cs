using System.Configuration;

namespace ExamPlatform.Helpers
{
    /// <summary>Typed access to the appSettings section of App.config.</summary>
    public static class AppConfig
    {
        public static int InactivityMinutes
        {
            get
            {
                int minutes;
                return int.TryParse(ConfigurationManager.AppSettings["InactivityTimeoutMinutes"], out minutes) && minutes > 0
                    ? minutes : 10;
            }
        }

        public static bool EnableLockdown
        {
            get
            {
                bool enabled;
                return !bool.TryParse(ConfigurationManager.AppSettings["EnableLockdown"], out enabled) || enabled;
            }
        }
    }
}
