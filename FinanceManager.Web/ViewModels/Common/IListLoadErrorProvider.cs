namespace FinanceManager.Web.ViewModels.Common
{
    /// <summary>
    /// Optional capability for list providers that can report whether loading the current first page failed.
    /// </summary>
    public interface IListLoadErrorProvider
    {
        /// <summary>
        /// Indicates whether the most recent first-page load failed. Successful reloads clear this state.
        /// </summary>
        bool HasLoadError { get; }

        /// <summary>
        /// Indicates whether loading a subsequent page failed while previously loaded items remain valid.
        /// </summary>
        bool HasLoadMoreError { get; }
    }
}
