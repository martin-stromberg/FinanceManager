using FinanceManager.Application;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System;

namespace FinanceManager.Web.ViewModels.Common
{
    /// <summary>
    /// Non-generic base type for list view models. Allows other viewmodels (for example card viewmodels)
    /// to hold a reference to an embedded list without knowing the concrete item type parameter.
    /// </summary>
    public abstract class BaseListViewModel : BaseViewModel, IListLoadErrorProvider
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BaseListViewModel"/> class.
        /// </summary>
        /// <param name="serviceProvider">Service provider used to resolve dependencies.</param>
        protected BaseListViewModel(IServiceProvider serviceProvider) : base(serviceProvider) { }

        /// <summary>
        /// Indicates whether the most recent first-page load failed. Successful reloads clear this state.
        /// </summary>
        public bool HasLoadError { get; protected set; }

        /// <summary>
        /// Indicates whether loading a subsequent page failed while previously loaded items remain valid.
        /// Successful reloads and successful subsequent-page loads clear this state.
        /// </summary>
        public bool HasLoadMoreError { get; protected set; }
    }

    /// <summary>
    /// Generic base class for list view models providing common paging, filtering and record building functionality.
    /// Derived classes must implement page loading logic via <see cref="LoadPageAsync(bool, long)"/> and may override record building.
    /// </summary>
    /// <typeparam name="TItem">Type of the items contained in the list.</typeparam>
    public abstract class BaseListViewModel<TItem> : BaseListViewModel, IListProvider
    {
        private long _loadGeneration;
        private long _activeFirstPageGeneration;
        private int _loadMoreInProgress;

        /// <summary>
        /// Initializes a new instance of the <see cref="BaseListViewModel{TItem}"/> class.
        /// </summary>
        /// <param name="serviceProvider">Service provider used to resolve dependencies (API client, localizer, etc.).</param>
        protected BaseListViewModel(IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
        }

        /// <summary>
        /// The list of items currently loaded by the view model. Derived classes append to this collection when pages are loaded.
        /// </summary>
        /// <returns>The result.</returns>
        public List<TItem> Items { get; } = new();

        IReadOnlyList<object> IListProvider.Items => Items.Cast<object>().ToList();

        /// <summary>
        /// Indicates whether more pages are available to load.
        /// </summary>
        public bool CanLoadMore { get; protected set; }

        /// <summary>
        /// Current search string used to filter items. Use <see cref="SetSearch(string)"/> to update.
        /// </summary>
        public string Search { get; private set; } = string.Empty;

        /// <summary>
        /// Optional start date used for range filtering.
        /// </summary>
        public DateTime? RangeFrom { get; private set; }

        /// <summary>
        /// Optional end date used for range filtering.
        /// </summary>
        public DateTime? RangeTo { get; private set; }

        /// <summary>
        /// Column metadata used by the generic list renderer.
        /// </summary>
        /// <returns>The result.</returns>
        public IReadOnlyList<ListColumn> Columns { get; protected set; }
            = Array.Empty<ListColumn>();

        /// <summary>
        /// Rendered records derived from <see cref="Items"/> and <see cref="Columns"/>.
        /// </summary>
        /// <returns>The result.</returns>
        public IReadOnlyList<ListRecord> Records { get; protected set; }
            = Array.Empty<ListRecord>();

        /// <summary>
        /// Controls whether date range filtering is allowed for this list. Default is <c>true</c>.
        /// Derived classes may override to disable range filtering.
        /// </summary>
        public virtual bool AllowRangeFiltering { get; protected set; } = true;

        /// <summary>
        /// Controls whether search filtering is allowed for this list. Default is <c>true</c>.
        /// </summary>
        public virtual bool AllowSearchFiltering { get; protected set; } = true;

        /// <summary>
        /// Indicates whether the initial load has completed.
        /// Many pages and tests use this flag to detect initial load completion.
        /// </summary>
        public bool Loaded { get; protected set; }

        /// <summary>
        /// Performs initial initialization and triggers loading of the first page.
        /// The default implementation checks authentication and then calls <see cref="LoadAsync"/>
        /// </summary>
        /// <returns>A task that completes when initialization and the first load have finished.</returns>
        public virtual async Task InitializeAsync()
        {
            if (!CheckAuthentication())
            {
                return;
            }

            await LoadAsync();
        }

        /// <summary>
        /// Backwards-compatible initialization entry point that forwards to <see cref="InitializeAsync"/>
        /// </summary>
        /// <returns>A task that completes when initialization has finished.</returns>
        public virtual async Task InitializeAsyncWithAuth()
        {
            // kept for compatibility but forwards to InitializeAsync
            await InitializeAsync();
        }

        /// <summary>
        /// Loads the first page of items, clearing existing items and rebuilding records.
        /// Any exceptions thrown by <see cref="LoadPageAsync(bool, long)"/> propagate to the caller unless the load
        /// has already been superseded by a newer load generation.
        /// </summary>
        /// <returns>A task that completes when loading has finished.</returns>
        public async Task LoadAsync()
        {
            var loadGeneration = Interlocked.Increment(ref _loadGeneration);
            Interlocked.Exchange(ref _activeFirstPageGeneration, loadGeneration);
            Loading = true;
            Loaded = false;
            HasLoadError = false;
            HasLoadMoreError = false;
            SetError(null, null);
            RaiseStateChanged();
            try
            {
                Items.Clear();
                CanLoadMore = false;
                try
                {
                    await LoadPageAsync(resetPaging: true, loadGeneration);
                }
                catch
                {
                    if (!IsCurrentLoadGeneration(loadGeneration))
                    {
                        return;
                    }

                    HasLoadError = true;
                    throw;
                }

                if (!IsCurrentLoadGeneration(loadGeneration))
                {
                    return;
                }

                HasLoadError = !string.IsNullOrWhiteSpace(LastError) || !string.IsNullOrWhiteSpace(LastErrorCode);
                BuildRecords();
            }
            finally
            {
                if (IsCurrentLoadGeneration(loadGeneration))
                {
                    Loading = false;
                    Loaded = true;
                    Interlocked.CompareExchange(ref _activeFirstPageGeneration, 0, loadGeneration);
                }
                RaiseStateChanged();
            }
        }

        /// <summary>
        /// Loads the next page of items and appends them to <see cref="Items"/>. If no more pages are available this is a no-op.
        /// A failed subsequent-page load remains retryable instead of being presented as the end of the list.
        /// </summary>
        /// <returns>A task that completes when the page load has finished.</returns>
        public async Task LoadMoreAsync()
        {
            if ((!CanLoadMore && !HasLoadMoreError) || Interlocked.Read(ref _activeFirstPageGeneration) != 0)
            {
                return;
            }

            if (Interlocked.CompareExchange(ref _loadMoreInProgress, 1, 0) != 0)
            {
                return;
            }

            var loadGeneration = Interlocked.Read(ref _loadGeneration);
            Loading = true;
            HasLoadMoreError = false;
            SetError(null, null);
            RaiseStateChanged();
            try
            {
                try
                {
                    await LoadPageAsync(resetPaging: false, loadGeneration);
                }
                catch (Exception ex)
                {
                    if (!IsCurrentLoadGeneration(loadGeneration))
                    {
                        return;
                    }

                    SetError("Error_Unhandled", ex.Message);
                }

                if (!IsCurrentLoadGeneration(loadGeneration))
                {
                    return;
                }

                HasLoadMoreError = !string.IsNullOrWhiteSpace(LastError) || !string.IsNullOrWhiteSpace(LastErrorCode);
                if (HasLoadMoreError)
                {
                    CanLoadMore = true;
                }
                BuildRecords();
            }
            finally
            {
                if (IsCurrentLoadGeneration(loadGeneration))
                {
                    Loading = false;
                }
                Interlocked.Exchange(ref _loadMoreInProgress, 0);
                RaiseStateChanged();
            }
        }

        /// <summary>
        /// Determines whether a captured load generation is still the newest list-load generation.
        /// </summary>
        /// <param name="loadGeneration">Generation captured by the running load operation.</param>
        /// <returns><c>true</c> while results of the operation may still be applied.</returns>
        protected bool IsCurrentLoadGeneration(long loadGeneration)
            => Interlocked.Read(ref _loadGeneration) == loadGeneration;

        /// <summary>
        /// Starts an independent full-list load outside the base-class first-page pipeline and invalidates older list loads.
        /// This is intended for legacy public load methods that delegate their core logic back into paged list state.
        /// </summary>
        /// <returns>The generation that the independent load must pass to <see cref="IsCurrentLoadGeneration(long)"/>.</returns>
        protected long BeginIndependentListLoad()
        {
            var generation = Interlocked.Increment(ref _loadGeneration);
            Interlocked.Exchange(ref _activeFirstPageGeneration, generation);
            return generation;
        }

        /// <summary>
        /// Completes an independent full-list load started with <see cref="BeginIndependentListLoad"/>.
        /// </summary>
        /// <param name="loadGeneration">Generation returned by <see cref="BeginIndependentListLoad"/>.</param>
        protected void CompleteIndependentListLoad(long loadGeneration)
        {
            if (IsCurrentLoadGeneration(loadGeneration))
            {
                Interlocked.CompareExchange(ref _activeFirstPageGeneration, 0, loadGeneration);
            }
        }

        /// <summary>
        /// Loads a page of items from the underlying data source.
        /// Implementations should append results to <see cref="Items"/> and set <see cref="CanLoadMore"/> accordingly,
        /// but only while <see cref="IsCurrentLoadGeneration(long)"/> still accepts the captured generation.
        /// </summary>
        /// <param name="resetPaging">When <c>true</c> the implementation should reset any paging offset and load from the first page; otherwise load the next page.</param>
        /// <param name="loadGeneration">Generation assigned centrally to this page load.</param>
        /// <returns>A task that completes when the page load has completed.</returns>
        protected abstract Task LoadPageAsync(bool resetPaging, long loadGeneration);

        /// <summary>
        /// Builds <see cref="Columns"/> and <see cref="Records"/> from the current <see cref="Items"/>.
        /// Derived classes should override to provide column definitions and record mapping. The default implementation
        /// maps the item's ToString() into a single text column.
        /// </summary>
        protected virtual void BuildRecords()
        {
            // Default: map Items.ToString into single text cell
            Columns = new[] { new ListColumn("__default", "Item") };
            Records = Items.Select(i => new ListRecord(new[] { new ListCell(ListCellKind.Text, Text: i?.ToString() ?? string.Empty) }, i)).ToList();
        }

        void IListProvider.SetSearch(string value)
            => SetSearch(value);
        void IListProvider.SetRange(DateTime? from, DateTime? to)
            => SetRange(from, to);

        /// <summary>
        /// Sets the search string used to filter results. This only updates the internal state; callers must trigger loading.
        /// </summary>
        /// <param name="value">Search string to apply; may be <c>null</c> to clear.</param>
        public void SetSearch(string value)
        {
            Search = value ?? string.Empty;
        }

        /// <summary>
        /// Clears the current search string.
        /// </summary>
        public void ClearSearch()
            => SetSearch(string.Empty);

        /// <summary>
        /// Sets the inclusive date range used for filtering items.
        /// </summary>
        /// <param name="from">Optional start date of the range.</param>
        /// <param name="to">Optional end date of the range.</param>
        public void SetRange(DateTime? from, DateTime? to)
        {
            RangeFrom = from; RangeTo = to;
        }

        /// <summary>
        /// Clears any applied date range filters.
        /// </summary>
        public void ClearRange()
            => SetRange(null, null);

        /// <summary>
        /// Resets internal items and marks the list as able to load more pages. Callers typically call this before performing a search.
        /// </summary>
        public void ResetAndSearch()
        {
            Items.Clear();
            CanLoadMore = true;
        }

        #region QuickEdit API

        /// <summary>
        /// Gets the list of field keys that are editable in quick-edit mode.
        /// Derived classes override to expose the editable field keys (e.g. "BookingDate", "Subject").
        /// Default: empty (no editable fields).
        /// </summary>
        /// <returns>The result.</returns>
        public virtual IReadOnlyList<string> EditableFields { get; } = Array.Empty<string>();

        /// <summary>
        /// When true the list is currently in quick-edit mode (UI should render editable controls).
        /// </summary>
        public bool IsQuickEditActive { get; protected set; }

        /// <summary>
        /// Returns whether the specified row/item is editable in quick-edit mode.
        /// Default implementation returns <c>false</c> — override in derived classes.
        /// </summary>
        /// <param name="item">Item instance as <see cref="object"/>.</param>
        /// <returns>Whether the operation succeeded.</returns>
        public virtual bool IsRowEditable(object item) => false;

        /// <summary>
        /// Begins quick-edit session. Default implementation flips <see cref="IsQuickEditActive"/> and completes.
        /// Derived classes should override to initialize per-row edit tracking state.
        /// </summary>
        public virtual Task BeginQuickEditAsync()
        {
            IsQuickEditActive = true;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Ends quick-edit session. Default implementation clears the active flag. Derived classes may persist or discard changes.
        /// </summary>
        public virtual Task EndQuickEditAsync()
        {
            IsQuickEditActive = false;
            return Task.CompletedTask;
        }

        /// <summary>
        /// Collects changed rows as a mapping: EntryId -> (field -> newValue).
        /// Default implementation returns an empty dictionary.
        /// Derived classes providing quick-edit capabilities must override to return actual changed values.
        /// </summary>
        /// <returns>The result.</returns>
        public virtual IReadOnlyDictionary<Guid, IDictionary<string, object?>> CollectChangedRows()
        {
            return new Dictionary<Guid, IDictionary<string, object?>>();
        }

        /// <summary>
        /// Validates a single row on the client side and returns field-level validation messages.
        /// Default implementation returns no validation messages. Derived classes should implement domain-specific checks.
        /// </summary>
        /// <param name="item">The row item to validate.</param>
        /// <returns>Enumerable of (Field, Message) tuples describing validation errors.</returns>
        public virtual IEnumerable<(string Field, string Message)> ValidateRow(object item)
        {
            return Enumerable.Empty<(string, string)>();
        }

        #endregion
    }
}
