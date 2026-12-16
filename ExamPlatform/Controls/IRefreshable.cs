namespace ExamPlatform.Controls
{
    /// <summary>Implemented by dashboard tabs; called whenever the tab is shown.</summary>
    public interface IRefreshable
    {
        void RefreshData();
    }
}
