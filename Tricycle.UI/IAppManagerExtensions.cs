namespace Tricycle.UI
{
    public static class IAppManagerExtensions
    {
        /// <summary>
        /// Determines whether template actions (applying or saving a template) are enabled.
        /// This is the single source of truth used by both the UI and the view models.
        /// </summary>
        public static bool IsTemplateActionsEnabled(this IAppManager appManager)
        {
            return (appManager != null) &&
                   appManager.IsValidSourceSelected &&
                   !appManager.IsBusy &&
                   !appManager.IsModalOpen;
        }
    }
}
