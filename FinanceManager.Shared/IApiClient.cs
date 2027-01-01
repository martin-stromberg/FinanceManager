using static FinanceManager.Shared.ApiClient;
using FinanceManager.Shared.Dtos.Postings;
using FinanceManager.Shared.Dtos.Budget;
using FinanceManager.Shared.Dtos.Update;
using FinanceManager.Shared.Dtos.Admin;

namespace FinanceManager.Shared;

/// <summary>
/// Abstraction for the typed FinanceManager API client used via DI by Blazor view models and services.
/// Provides strongly-typed asynchronous methods for calling backend endpoints.
/// Implementations wrap an <see cref="System.Net.Http.HttpClient"/> and translate HTTP responses to DTOs.
/// </summary>
public interface IApiClient
{
    /// <summary>
    /// Holds the last error message returned by the server when a method returns false/null due to a non-success HTTP status.
    /// Implementations should set this when an operation fails but returns a non-exceptional result (e.g. validation/bad request).
    /// </summary>
    string? LastError { get; }

    /// <summary>
    /// Optional machine-readable error code extracted from the most recent failed HTTP response.
    /// </summary>
    string? LastErrorCode { get; }

    /// <summary>
    /// Raised when an API response indicates that the current authentication is missing, expired or invalid.
    /// Implementations raise this for HTTP 401 and for HTTP 403 only when the response carries an explicit
    /// authentication-related machine-readable signal.
    /// </summary>
    event EventHandler<ApiAuthenticationRequiredEventArgs>? AuthenticationRequired;

    // Accounts

    /// <summary>
    /// Lists accounts for the current user with optional bank contact filtering and paging.
    /// </summary>
    /// <param name="skip">Number of items to skip for paging (>= 0).</param>
    /// <param name="take">Maximum number of items to return.</param>
    /// <param name="bankContactId">Optional bank contact id to filter accounts.</param>
    /// <param name="q">Optional account search text.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>Read-only list of <see cref="AccountDto"/>.</returns>
    /// <exception cref="System.Net.Http.HttpRequestException">When the HTTP request fails.</exception>
    Task<IReadOnlyList<AccountDto>> GetAccountsAsync(int skip = 0, int take = 100, Guid? bankContactId = null, string? q = null, CancellationToken ct = default);

    /// <summary>
    /// Gets account statistics for the current user and optional account search text.
    /// </summary>
    /// <param name="q">Optional account search text.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>Statistics for the filtered account scope.</returns>
    Task<AccountStatisticsDto> GetAccountStatisticsAsync(string? q = null, CancellationToken ct = default);

    /// <summary>
    /// Gets a single account by id.
    /// </summary>
    /// <param name="id">Account identifier.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>The account DTO when found; otherwise <c>null</c> when not found.</returns>
    Task<AccountDto?> GetAccountAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets the monthly income/expense split series of a single account including current/previous
    /// month sums and year-to-date sums of the current calendar year.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="take">Maximum number of months to return.</param>
    /// <param name="maxYearsBack">Optional maximum number of years to include.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>The split series DTO when found; otherwise <c>null</c> (e.g. when the account is not owned).</returns>
    Task<AggregateSplitSeriesDto?> Accounts_GetAggregateSplitAsync(Guid accountId, int take = 36, int? maxYearsBack = null, CancellationToken ct = default);

    /// <summary>
    /// Creates a new account.
    /// </summary>
    /// <param name="request">Account creation request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created <see cref="AccountDto"/>.</returns>
    Task<AccountDto> CreateAccountAsync(AccountCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing account.
    /// </summary>
    /// <param name="id">Account id to update.</param>
    /// <param name="request">Update request with new values.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The updated <see cref="AccountDto"/> when found; otherwise <c>null</c> when not found.</returns>
    Task<AccountDto?> UpdateAccountAsync(Guid id, AccountUpdateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deletes an account.
    /// </summary>
    /// <param name="id">Account id to delete.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when deletion succeeded; false when not found.</returns>
    Task<bool> DeleteAccountAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Assigns a symbol attachment to an account. Implementation may set <see cref="LastError"/> on failure.
    /// </summary>
    /// <param name="id">Account identifier.</param>
    /// <param name="attachmentId">Attachment id to assign as symbol.</param>
    /// <param name="ct">Cancellation token.</param>
    Task SetAccountSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);

    /// <summary>
    /// Clears the symbol attachment from an account.
    /// </summary>
    /// <param name="id">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    Task ClearAccountSymbolAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Returns the list of linked sub-IBANs for a collection account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of IBAN strings.</returns>
    Task<IReadOnlyList<string>> GetLinkedIbansAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Adds a linked sub-IBAN to a collection account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="request">Request payload containing the IBAN to add.</param>
    /// <param name="ct">Cancellation token.</param>
    Task AddLinkedIbanAsync(Guid accountId, AccountLinkedIbanUpsertRequest request, CancellationToken ct = default);

    /// <summary>
    /// Removes a linked sub-IBAN from a collection account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="iban">The IBAN to remove.</param>
    /// <param name="ct">Cancellation token.</param>
    Task RemoveLinkedIbanAsync(Guid accountId, string iban, CancellationToken ct = default);

    /// <summary>
    /// Returns the identifiers of the savings plans linked to the account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of savings plan ids, or <c>null</c> when the account was not found.</returns>
    Task<IReadOnlyList<Guid>?> GetSavingsPlanLinksAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Returns the posting rules of the account ordered by their evaluation index.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of <see cref="AccountPostingRuleDto"/>.</returns>
    Task<IReadOnlyList<AccountPostingRuleDto>> GetPostingRulesAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Creates or updates a posting rule of the account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="request">Request payload with the rule data.</param>
    /// <param name="ct">Cancellation token.</param>
    Task UpsertPostingRuleAsync(Guid accountId, AccountPostingRuleUpsertRequest request, CancellationToken ct = default);

    /// <summary>
    /// Removes a posting rule of the account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ruleId">Identifier of the rule to remove.</param>
    /// <param name="ct">Cancellation token.</param>
    Task RemovePostingRuleAsync(Guid accountId, Guid ruleId, CancellationToken ct = default);

    /// <summary>
    /// Enqueues a background task that re-evaluates the posting type of all bank postings of the account.
    /// </summary>
    /// <param name="accountId">Account identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The enqueued <see cref="BackgroundTaskInfo"/>.</returns>
    Task<BackgroundTaskInfo> EnqueuePostingTypeReevaluationAsync(Guid accountId, CancellationToken ct = default);

    // Auth

    /// <summary>
    /// Authenticates an existing user and sets the auth cookie.
    /// </summary>
    /// <param name="request">Login request containing credentials.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Authentication result containing user info and token details.</returns>
    Task<AuthOkResponse> Auth_LoginAsync(LoginRequest request, CancellationToken ct = default);

    /// <summary>
    /// Registers a new user and sets the auth cookie.
    /// </summary>
    /// <param name="request">Registration request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Authentication result for the newly created user.</returns>
    Task<AuthOkResponse> Auth_RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>
    /// Logs out the current user and clears the auth cookie.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when logout succeeded.</returns>
    Task<bool> Auth_LogoutAsync(CancellationToken ct = default);

    // Background tasks

    /// <summary>
    /// Enqueues a background task of the specified type.
    /// </summary>
    /// <param name="type">Background task type to enqueue.</param>
    /// <param name="allowDuplicate">When true, allows enqueuing duplicate tasks.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Information about the enqueued background task.</returns>
    Task<BackgroundTaskInfo> BackgroundTasks_EnqueueAsync(BackgroundTaskType type, bool allowDuplicate = false, CancellationToken ct = default);

    /// <summary>
    /// Gets currently active background tasks.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of active background tasks.</returns>
    Task<IReadOnlyList<BackgroundTaskInfo>> BackgroundTasks_GetActiveAsync(CancellationToken ct = default);

    /// <summary>Gets active tasks for passive polling without requesting a login redirect.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The active background tasks.</returns>
    Task<IReadOnlyList<BackgroundTaskInfo>> BackgroundTasks_GetActiveForPollingAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets details for a background task.
    /// </summary>
    /// <param name="id">Background task id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Background task info or null when not found.</returns>
    Task<BackgroundTaskInfo?> BackgroundTasks_GetDetailAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Cancels or removes a background task.
    /// </summary>
    /// <param name="id">Background task id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when task was cancelled/removed; false when not found or invalid request.</returns>
    Task<bool> BackgroundTasks_CancelOrRemoveAsync(Guid id, CancellationToken ct = default);

    // Account reconciliation protocol (read-only)

    /// <summary>
    /// Gets the one-time account reconciliation run of the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The run DTO, or <c>null</c> when no reconciliation was required for the user.</returns>
    Task<AccountReconciliationRunDto?> AccountReconciliation_GetRunAsync(CancellationToken ct = default);

    /// <summary>
    /// Lists a page of the reconciliation protocol entries of the current user, accounts with deviations first.
    /// </summary>
    /// <param name="skip">Number of items to skip for paging (>= 0).</param>
    /// <param name="take">Maximum number of items to return (1..200).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Read-only list of <see cref="AccountReconciliationEntryDto"/>.</returns>
    Task<IReadOnlyList<AccountReconciliationEntryDto>> AccountReconciliation_ListEntriesAsync(int skip = 0, int take = 100, CancellationToken ct = default);

    /// <summary>
    /// Gets one reconciliation protocol entry of the current user, including the account context
    /// (name, balances, difference and deviation counts) of the protocol detail view.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The <see cref="AccountReconciliationEntryDto"/>, or <c>null</c> when the entry does not exist
    /// or does not belong to the current user.
    /// </returns>
    Task<AccountReconciliationEntryDto?> AccountReconciliation_GetEntryAsync(Guid entryId, CancellationToken ct = default);

    /// <summary>
    /// Lists the diverging aggregate period values of one reconciliation protocol entry of the current user.
    /// </summary>
    /// <param name="entryId">Identifier of the protocol entry.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Read-only list of <see cref="AccountReconciliationAggregateEntryDto"/> (empty when no period values
    /// were corrected), or <c>null</c> when the entry does not exist or does not belong to the current user.
    /// </returns>
    Task<IReadOnlyList<AccountReconciliationAggregateEntryDto>?> AccountReconciliation_ListAggregatesAsync(Guid entryId, CancellationToken ct = default);

    // Aggregates (Background tasks specialized endpoints)

    /// <summary>Starts an aggregates rebuild background task.</summary>
    /// <param name="allowDuplicate">The allow duplicate.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AggregatesRebuildStatusDto> Aggregates_RebuildAsync(bool allowDuplicate = false, CancellationToken ct = default);
    /// <summary>Gets current status of the aggregates rebuild task.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AggregatesRebuildStatusDto> Aggregates_GetRebuildStatusAsync(CancellationToken ct = default);

    // Admin - Users

    /// <summary>Lists users (admin only).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<UserAdminDto>> Admin_ListUsersAsync(CancellationToken ct = default);
    /// <summary>Gets a user (admin only) or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UserAdminDto?> Admin_GetUserAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new user (admin only).</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UserAdminDto> Admin_CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    /// <summary>Updates a user (admin only). Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UserAdminDto?> Admin_UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default);
    /// <summary>Resets a user's password (admin only). Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_ResetPasswordAsync(Guid id, ResetPasswordRequest request, CancellationToken ct = default);
    /// <summary>Unlocks a user (admin only). Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_UnlockUserAsync(Guid id, CancellationToken ct = default);
    /// <summary>Deletes a user (admin only). Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_DeleteUserAsync(Guid id, CancellationToken ct = default);

    // Admin - IP Blocks

    /// <summary>Lists IP block entries with optional filter.</summary>
    /// <param name="onlyBlocked">The only blocked.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<IpBlockDto>> Admin_ListIpBlocksAsync(bool? onlyBlocked = null, CancellationToken ct = default);
    /// <summary>Creates a new IP block entry.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IpBlockDto> Admin_CreateIpBlockAsync(IpBlockCreateRequest request, CancellationToken ct = default);
    /// <summary>Gets a single IP block entry or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IpBlockDto?> Admin_GetIpBlockAsync(Guid id, CancellationToken ct = default);
    /// <summary>Updates an IP block entry. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IpBlockDto?> Admin_UpdateIpBlockAsync(Guid id, IpBlockUpdateRequest request, CancellationToken ct = default);
    /// <summary>Blocks an IP. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="reason">The reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_BlockIpAsync(Guid id, string? reason, CancellationToken ct = default);
    /// <summary>Unblocks an IP. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_UnblockIpAsync(Guid id, CancellationToken ct = default);
    /// <summary>Resets counters for an IP block entry. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_ResetCountersAsync(Guid id, CancellationToken ct = default);
    /// <summary>Deletes an IP block entry. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Admin_DeleteIpBlockAsync(Guid id, CancellationToken ct = default);

    // Admin - Security.txt

    /// <summary>Reads the current security.txt settings.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityTxtSettingsDto?> GetSecurityTxtSettingsAsync(CancellationToken ct = default);
    /// <summary>Updates the current security.txt settings.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    Task UpdateSecurityTxtSettingsAsync(SecurityTxtSettingsUpdateRequest request, CancellationToken ct = default);

    // Admin - Well-known

    /// <summary>Reads the current well-known settings.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<WellKnownSettingsDto?> GetWellKnownSettingsAsync(CancellationToken ct = default);
    /// <summary>Updates the current well-known settings.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    Task UpdateWellKnownSettingsAsync(WellKnownSettingsUpdateRequest request, CancellationToken ct = default);

    // Attachments

    /// <summary>Lists attachments for an entity with optional filters.</summary>
    /// <param name="entityKind">The entity kind.</param>
    /// <param name="entityId">The entity id.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="isUrl">The is url.</param>
    /// <param name="q">The q.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<PageResult<AttachmentDto>> Attachments_ListAsync(short entityKind, Guid entityId, int skip = 0, int take = 50, Guid? categoryId = null, bool? isUrl = null, string? q = null, CancellationToken ct = default);
    /// <summary>Uploads a file as an attachment.</summary>
    /// <param name="entityKind">The entity kind.</param>
    /// <param name="entityId">The entity id.</param>
    /// <param name="fileStream">The file stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="role">The role.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AttachmentDto> Attachments_UploadFileAsync(short entityKind, Guid entityId, Stream fileStream, string fileName, string contentType, Guid? categoryId = null, short? role = null, CancellationToken ct = default);
    /// <summary>Creates a URL attachment.</summary>
    /// <param name="entityKind">The entity kind.</param>
    /// <param name="entityId">The entity id.</param>
    /// <param name="url">The url.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AttachmentDto> Attachments_CreateUrlAsync(short entityKind, Guid entityId, string url, Guid? categoryId = null, CancellationToken ct = default);
    /// <summary>Deletes an attachment. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Attachments_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Updates core properties of an attachment. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Attachments_UpdateCoreAsync(Guid id, string? fileName, Guid? categoryId, CancellationToken ct = default);
    /// <summary>Updates the category of an attachment. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Attachments_UpdateCategoryAsync(Guid id, Guid? categoryId, CancellationToken ct = default);
    /// <summary>Lists all attachment categories.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AttachmentCategoryDto>> Attachments_ListCategoriesAsync(CancellationToken ct = default);
    /// <summary>Creates a new attachment category.</summary>
    /// <param name="name">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AttachmentCategoryDto> Attachments_CreateCategoryAsync(string name, CancellationToken ct = default);
    /// <summary>Updates the name of an attachment category. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="name">The name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AttachmentCategoryDto?> Attachments_UpdateCategoryNameAsync(Guid id, string name, CancellationToken ct = default);
    /// <summary>Deletes an attachment category. Returns false on not found or when conflicting.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Attachments_DeleteCategoryAsync(Guid id, CancellationToken ct = default);

    // Setup - Backups

    /// <summary>Lists backups owned by the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<BackupDto>> Backups_ListAsync(CancellationToken ct = default);
    /// <summary>Creates a new backup for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BackupDto> Backups_CreateAsync(CancellationToken ct = default);
    /// <summary>Uploads a backup file and returns its metadata.</summary>
    /// <param name="fileStream">The file stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BackupDto> Backups_UploadAsync(Stream fileStream, string fileName, CancellationToken ct = default);
    /// <summary>Downloads a backup file stream or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<Stream?> Backups_DownloadAsync(Guid id, CancellationToken ct = default);
    /// <summary>Immediately applies the specified backup. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Backups_ApplyAsync(Guid id, BackupRestoreRequestDto request, CancellationToken ct = default);
    /// <summary>Starts a background restore task for a backup and returns status.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BackupRestoreStatusDto> Backups_StartApplyAsync(Guid id, BackupRestoreRequestDto request, CancellationToken ct = default);
    /// <summary>Gets the status of the current or last backup restore task.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BackupRestoreStatusDto> Backups_GetStatusAsync(CancellationToken ct = default);
    /// <summary>Cancels the currently running backup restore task.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Backups_CancelAsync(CancellationToken ct = default);
    /// <summary>Deletes a backup entry. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Backups_DeleteAsync(Guid id, CancellationToken ct = default);

    // Setup - Updates

    /// <summary>Gets current self-update status.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateStatusDto> Updates_GetStatusAsync(CancellationToken ct = default);
    /// <summary>Gets self-update settings.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateSettingsDto> Updates_GetSettingsAsync(CancellationToken ct = default);
    /// <summary>Updates self-update settings.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateSettingsDto> Updates_UpdateSettingsAsync(UpdateSettingsUpdateRequest request, CancellationToken ct = default);
    /// <summary>Lists service names for self-update service autocomplete.</summary>
    /// <param name="query">The query.</param>
    /// <param name="take">The take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<string>> Updates_GetServiceNamesAsync(string? query, int take = 20, CancellationToken ct = default);
    /// <summary>Runs an immediate update check.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateCheckResultDto> Updates_CheckAsync(CancellationToken ct = default);
    /// <summary>Stores the scheduled installation time.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateSettingsDto> Updates_ScheduleAsync(UpdateScheduleRequest request, CancellationToken ct = default);
    /// <summary>Starts installing a ready update package.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UpdateStatusDto?> Updates_StartInstallAsync(UpdateStartRequest request, CancellationToken ct = default);
    /// <summary>Resets a hanging self-update lock.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Updates_ResetLockAsync(UpdateLockResetRequest request, CancellationToken ct = default);

    // Contact Categories

    /// <summary>Lists contact categories for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<ContactCategoryDto>> ContactCategories_ListAsync(CancellationToken ct = default);
    /// <summary>Gets a single contact category by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactCategoryDto?> ContactCategories_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new contact category.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactCategoryDto> ContactCategories_CreateAsync(ContactCategoryCreateRequest request, CancellationToken ct = default);
    /// <summary>Updates a contact category name. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> ContactCategories_UpdateAsync(Guid id, ContactCategoryUpdateRequest request, CancellationToken ct = default);
    /// <summary>Deletes a contact category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> ContactCategories_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Assigns a symbol attachment to a contact category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> ContactCategories_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);
    /// <summary>Clears any symbol attachment from a contact category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> ContactCategories_ClearSymbolAsync(Guid id, CancellationToken ct = default);

    // Security Categories

    /// <summary>Lists security categories for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<SecurityCategoryDto>> SecurityCategories_ListAsync(CancellationToken ct = default);
    /// <summary>Gets a single security category by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityCategoryDto?> SecurityCategories_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new security category.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityCategoryDto?> SecurityCategories_CreateAsync(SecurityCategoryRequest request, CancellationToken ct = default);
    /// <summary>Updates the name of a security category. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityCategoryDto?> SecurityCategories_UpdateAsync(Guid id, SecurityCategoryRequest request, CancellationToken ct = default);
    /// <summary>Deletes a security category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SecurityCategories_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Assigns a symbol attachment to a security category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SecurityCategories_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);
    /// <summary>Clears any symbol attachment from a security category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SecurityCategories_ClearSymbolAsync(Guid id, CancellationToken ct = default);

    // Contacts

    /// <summary>Lists contacts with optional paging/filtering, or all when all=true.</summary>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="type">The type.</param>
    /// <param name="all">The all.</param>
    /// <param name="nameFilter">The name filter.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<ContactDto>> Contacts_ListAsync(int skip = 0, int take = 50, ContactType? type = null, bool all = false, string? nameFilter = null, CancellationToken ct = default);
    /// <summary>Gets a single contact by id or null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactDto?> Contacts_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new contact.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactDto> Contacts_CreateAsync(ContactCreateRequest request, CancellationToken ct = default);
    /// <summary>Updates an existing contact. Returns null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactDto?> Contacts_UpdateAsync(Guid id, ContactUpdateRequest request, CancellationToken ct = default);
    /// <summary>Deletes a contact. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Contacts_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Lists alias patterns for a contact.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AliasNameDto>> Contacts_GetAliasesAsync(Guid id, CancellationToken ct = default);
    /// <summary>Adds a new alias pattern to a contact.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Contacts_AddAliasAsync(Guid id, AliasCreateRequest request, CancellationToken ct = default);
    /// <summary>Deletes an alias from a contact.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="aliasId">The alias id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Contacts_DeleteAliasAsync(Guid id, Guid aliasId, CancellationToken ct = default);
    /// <summary>Merges a source contact into a target contact and returns the updated target.</summary>
    /// <param name="sourceId">The source id.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ContactDto> Contacts_MergeAsync(Guid sourceId, ContactMergeRequest request, CancellationToken ct = default);
    /// <summary>Returns the total number of contacts for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<int> Contacts_CountAsync(CancellationToken ct = default);
    /// <summary>Assigns a symbol attachment to a contact. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Contacts_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);
    /// <summary>Clears the symbol attachment from a contact. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Contacts_ClearSymbolAsync(Guid id, CancellationToken ct = default);

    // Home KPIs

    /// <summary>Lists home KPIs for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<HomeKpiDto>> HomeKpis_ListAsync(CancellationToken ct = default);
    /// <summary>Gets a single home KPI by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<HomeKpiDto?> HomeKpis_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new home KPI.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<HomeKpiDto> HomeKpis_CreateAsync(HomeKpiCreateRequest request, CancellationToken ct = default);
    /// <summary>Updates an existing home KPI. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<HomeKpiDto?> HomeKpis_UpdateAsync(Guid id, HomeKpiUpdateRequest request, CancellationToken ct = default);
    /// <summary>Deletes a home KPI. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> HomeKpis_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>
    /// Gets the Home Monthly Budget KPI values (planned/actual income and expenses).
    /// </summary>
    /// <param name="date">The date.</param>
    /// <param name="dateBasis">The date basis.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<MonthlyBudgetKpiDto> Budgets_GetMonthlyKpiAsync(DateOnly? date = null, BudgetReportDateBasis dateBasis = BudgetReportDateBasis.BookingDate, CancellationToken ct = default);

    /// <summary>
    /// Clears cached report data for the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    Task Budgets_ResetReportCacheAsync(CancellationToken ct = default);

    // Meta Holidays

    /// <summary>
    /// Returns the list of available holiday provider kinds as strings.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Array of provider kind names.</returns>
    Task<string[]> Meta_GetHolidayProvidersAsync(CancellationToken ct = default);
    /// <summary>
    /// Returns supported country ISO codes for holiday data.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Array of country codes (ISO).</returns>
    Task<string[]> Meta_GetHolidayCountriesAsync(CancellationToken ct = default);
    /// <summary>
    /// Returns subdivision (state/region) codes for the given provider and country.
    /// </summary>
    /// <param name="provider">Holiday provider kind (enum name, case insensitive).</param>
    /// <param name="country">ISO country code.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Array of subdivision codes or empty when unsupported.</returns>
    Task<string[]> Meta_GetHolidaySubdivisionsAsync(string provider, string country, CancellationToken ct = default);

    // User Settings - Notifications

    /// <summary>Gets the current user's notification settings.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<NotificationSettingsDto?> User_GetNotificationSettingsAsync(CancellationToken ct = default);
    /// <summary>Updates the current user's notification settings.</summary>
    /// <param name="monthlyEnabled">Monthly reminder enabled flag.</param>
    /// <param name="hour">Monthly reminder hour (0-23) or null.</param>
    /// <param name="minute">Monthly reminder minute (0-59) or null.</param>
    /// <param name="provider">Holiday provider name.</param>
    /// <param name="country">Holiday country ISO code.</param>
    /// <param name="subdivision">Holiday subdivision code.</param>
    /// <param name="goldenCrossEnabled">Whether golden cross notifications are enabled (default: true).</param>
    /// <param name="trendReversalEnabled">Whether trend reversal notifications are enabled (default: true).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True on success.</returns>
    Task<bool> User_UpdateNotificationSettingsAsync(bool monthlyEnabled, int? hour, int? minute, string? provider, string? country, string? subdivision, bool goldenCrossEnabled = true, bool trendReversalEnabled = true, CancellationToken ct = default);

    // Notifications

    /// <summary>
    /// Lists currently active notifications for the signed-in user (filtered server-side by current UTC time).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Active notifications.</returns>
    Task<IReadOnlyList<NotificationDto>> Notifications_ListAsync(CancellationToken ct = default);

    /// <summary>
    /// Dismisses a notification by its id for the current user.
    /// </summary>
    /// <param name="id">Notification id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True if the notification existed and was dismissed.</returns>
    Task<bool> Notifications_DismissAsync(Guid id, CancellationToken ct = default);

    // Postings

    /// <summary>Gets a single posting by id or null if not found or not owned by the current user.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<PostingServiceDto?> Postings_GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Lists postings for an account. Returns empty on not found or unauthorized.</summary>
    /// <param name="accountId">The account id.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="q">The q.</param>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<PostingServiceDto>> Postings_GetAccountAsync(Guid accountId, int skip = 0, int take = 50, string? q = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
    /// <summary>Lists postings for a contact. Returns empty on not found or unauthorized.</summary>
    /// <param name="contactId">The contact id.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="q">The q.</param>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<PostingServiceDto>> Postings_GetContactAsync(Guid contactId, int skip = 0, int take = 50, string? q = null, DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
    /// <summary>Lists postings for a savings plan. Returns empty on not found or unauthorized.</summary>
    /// <param name="planId">The plan id.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="q">The q.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<PostingServiceDto>> Postings_GetSavingsPlanAsync(Guid planId, int skip = 0, int take = 50, DateTime? from = null, DateTime? to = null, string? q = null, CancellationToken ct = default);
    /// <summary>Lists postings for a security. Returns empty on not found or unauthorized.</summary>
    /// <param name="securityId">The security id.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<PostingServiceDto>> Postings_GetSecurityAsync(Guid securityId, int skip = 0, int take = 50, DateTime? from = null, DateTime? to = null, CancellationToken ct = default);
    /// <summary>Returns first entity links for a posting group or null when not found or unauthorized.</summary>
    /// <param name="groupId">The group id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<GroupLinksDto?> Postings_GetGroupLinksAsync(Guid groupId, CancellationToken ct = default);
    /// <summary>Reverses a posting by creating a counter-posting with negated amount.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReversalResultDto?> Postings_ReverseAsync(Guid id, CancellationToken ct = default);
    /// <summary>Validates whether a posting can be reversed.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReversalValidationDto?> Postings_ValidateReversalAsync(Guid id, CancellationToken ct = default);

    // Reports

    /// <summary>Executes a report aggregation query.</summary>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportAggregationResult> Reports_QueryAggregatesAsync(ReportAggregatesQueryRequest req, CancellationToken ct = default);
    /// <summary>Lists the individual postings composing a single report cell.</summary>
    /// <param name="req">Request payload (cell coordinates plus aggregation context).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportPostingsResult> Reports_QueryPostingsAsync(ReportPostingsQueryRequest req, CancellationToken ct = default);
    /// <summary>Lists all report favorites for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<ReportFavoriteDto>> Reports_ListFavoritesAsync(CancellationToken ct = default);
    /// <summary>Gets a single report favorite by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportFavoriteDto?> Reports_GetFavoriteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new report favorite.</summary>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportFavoriteDto> Reports_CreateFavoriteAsync(ReportFavoriteCreateApiRequest req, CancellationToken ct = default);
    /// <summary>Updates an existing report favorite. Returns null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportFavoriteDto?> Reports_UpdateFavoriteAsync(Guid id, ReportFavoriteUpdateApiRequest req, CancellationToken ct = default);
    /// <summary>Deletes a report favorite. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Reports_DeleteFavoriteAsync(Guid id, CancellationToken ct = default);

    /// <summary>Lists the expected postings suppressed for the given report favorite.</summary>
    /// <param name="favoriteId">Identifier of the report favorite.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<ReportSuppressedExpectationDto>> Reports_ListSuppressedExpectationsAsync(Guid favoriteId, CancellationToken ct = default);
    /// <summary>Suppresses one expected posting for the given report favorite.</summary>
    /// <param name="favoriteId">Identifier of the report favorite.</param>
    /// <param name="req">Request payload identifying the expected item.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReportSuppressedExpectationDto?> Reports_SuppressExpectationAsync(Guid favoriteId, ReportSuppressedExpectationRequest req, CancellationToken ct = default);
    /// <summary>Removes a suppression so the expected posting is projected again. Returns false when not found.</summary>
    /// <param name="favoriteId">Identifier of the report favorite.</param>
    /// <param name="suppressionId">Identifier of the suppression.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Reports_UnsuppressExpectationAsync(Guid favoriteId, Guid suppressionId, CancellationToken ct = default);

    // Savings Plan Categories

    /// <summary>Lists saving plan categories for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<SavingsPlanCategoryDto>> SavingsPlanCategories_ListAsync(CancellationToken ct = default);
    /// <summary>Gets a single saving plan category by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SavingsPlanCategoryDto?> SavingsPlanCategories_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new saving plan category.</summary>
    /// <param name="dto">The dto.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SavingsPlanCategoryDto?> SavingsPlanCategories_CreateAsync(SavingsPlanCategoryDto dto, CancellationToken ct = default);
    /// <summary>Updates an existing saving plan category. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="dto">The dto.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SavingsPlanCategoryDto?> SavingsPlanCategories_UpdateAsync(Guid id, SavingsPlanCategoryDto dto, CancellationToken ct = default);
    /// <summary>Deletes a saving plan category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SavingsPlanCategories_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Assigns a symbol attachment to a saving plan category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SavingsPlanCategories_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);
    /// <summary>Clears the symbol attachment from a saving plan category. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> SavingsPlanCategories_ClearSymbolAsync(Guid id, CancellationToken ct = default);

    // Savings Plans

    /// <summary>
    /// Lists savings plans for the current user.
    /// </summary>
    /// <param name="onlyActive">When <c>true</c>, returns only active plans; when <c>false</c>, returns all plans.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>Read-only list of <see cref="SavingsPlanDto"/>.</returns>
    Task<IReadOnlyList<SavingsPlanDto>> SavingsPlans_ListAsync(bool onlyActive = true, CancellationToken ct = default);

    /// <summary>
    /// Returns the total count of savings plans (optionally only active plans).
    /// </summary>
    /// <param name="onlyActive">When <c>true</c>, counts only active plans.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>Integer count of matching savings plans.</returns>
    Task<int> SavingsPlans_CountAsync(bool onlyActive = true, CancellationToken ct = default);

    /// <summary>
    /// Gets a savings plan by its identifier.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>The <see cref="SavingsPlanDto"/> when found; otherwise <c>null</c>.</returns>
    Task<SavingsPlanDto?> SavingsPlans_GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a new savings plan.
    /// </summary>
    /// <param name="req">Creation request containing plan details.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>The created <see cref="SavingsPlanDto"/>.</returns>
    Task<SavingsPlanDto> SavingsPlans_CreateAsync(SavingsPlanCreateRequest req, CancellationToken ct = default);

    /// <summary>
    /// Updates an existing savings plan.
    /// </summary>
    /// <param name="id">Identifier of the savings plan to update.</param>
    /// <param name="req">Update request containing new values.</param>
    /// <param name="ct">Cancellation token to cancel the request.</param>
    /// <returns>The updated <see cref="SavingsPlanDto"/> when the plan exists; otherwise <c>null</c>.</returns>
    Task<SavingsPlanDto?> SavingsPlans_UpdateAsync(Guid id, SavingsPlanCreateRequest req, CancellationToken ct = default);

    /// <summary>
    /// Returns analysis data for a savings plan.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Analysis DTO for the savings plan.</returns>
    Task<SavingsPlanAnalysisDto> SavingsPlans_AnalyzeAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Archives a savings plan.
    /// </summary>
    /// <param name="id">Identifier of the savings plan to archive.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when archived, <c>false</c> when the plan was not found.</returns>
    Task<bool> SavingsPlans_ArchiveAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Deletes a savings plan.
    /// </summary>
    /// <param name="id">Identifier of the savings plan to delete.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when deleted; <c>false</c> when not found.</returns>
    Task<bool> SavingsPlans_DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Assigns a symbol attachment to a savings plan.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="attachmentId">Attachment identifier to set as symbol.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the symbol was set; otherwise <c>false</c>.</returns>
    Task<bool> SavingsPlans_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);

    /// <summary>
    /// Clears the symbol attachment from a savings plan.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when cleared; otherwise <c>false</c>.</returns>
    Task<bool> SavingsPlans_ClearSymbolAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Lists the identifiers of the bank accounts linked to a savings plan.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The linked account ids, or <c>null</c> when the plan was not found.</returns>
    Task<IReadOnlyList<Guid>?> SavingsPlans_GetLinkedAccountsAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Links a bank account to a savings plan.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="accountId">Identifier of the account to link.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the link was created; <c>false</c> when the plan or account was not found or the request was rejected.</returns>
    Task<bool> SavingsPlans_AddAccountLinkAsync(Guid id, Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Removes the link between a savings plan and a bank account.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="accountId">Identifier of the account to unlink.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>true</c> when the link was removed; <c>false</c> when the plan or link was not found.</returns>
    Task<bool> SavingsPlans_RemoveAccountLinkAsync(Guid id, Guid accountId, CancellationToken ct = default);

    /// <summary>
    /// Captures an actual-balance report ("Istmeldung") for a savings plan without linked accounts.
    /// </summary>
    /// <param name="id">Savings plan identifier.</param>
    /// <param name="req">Request payload containing the reported balance.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The report result, or <c>null</c> when the plan was not found or the request was rejected (see <see cref="ApiClient.LastError"/>).</returns>
    Task<SavingsPlanActualReportResponse?> SavingsPlans_ReportActualBalanceAsync(Guid id, SavingsPlanActualReportRequest req, CancellationToken ct = default);

    // Securities

    /// <summary>Lists securities for the current user.</summary>
    /// <param name="onlyActive">The only active.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<SecurityDto>> Securities_ListAsync(bool onlyActive = true, CancellationToken ct = default);
    /// <summary>Counts all or active securities.</summary>
    /// <param name="onlyActive">The only active.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<int> Securities_CountAsync(bool onlyActive = true, CancellationToken ct = default);
    /// <summary>Gets a single security by id or null if not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityDto?> Securities_GetAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates a new security.</summary>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityDto> Securities_CreateAsync(SecurityRequest req, CancellationToken ct = default);
    /// <summary>Updates an existing security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityDto?> Securities_UpdateAsync(Guid id, SecurityRequest req, CancellationToken ct = default);
    /// <summary>Archives a security. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Securities_ArchiveAsync(Guid id, CancellationToken ct = default);
    /// <summary>Deletes a security. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Securities_DeleteAsync(Guid id, CancellationToken ct = default);
    /// <summary>Assigns a symbol attachment to a security. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="attachmentId">The attachment id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Securities_SetSymbolAsync(Guid id, Guid attachmentId, CancellationToken ct = default);
    /// <summary>Clears the symbol attachment from a security. Returns false when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Securities_ClearSymbolAsync(Guid id, CancellationToken ct = default);
    /// <summary>Uploads a new symbol file for a security.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="fileStream">The file stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="categoryId">The category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<AttachmentDto> Securities_UploadSymbolAsync(Guid id, Stream fileStream, string fileName, string? contentType = null, Guid? categoryId = null, CancellationToken ct = default);
    /// <summary>Gets historical aggregate data for a security.</summary>
    /// <param name="securityId">The security id.</param>
    /// <param name="period">The period.</param>
    /// <param name="take">The take.</param>
    /// <param name="maxYearsBack">The max years back.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AggregatePointDto>?> Securities_GetAggregatesAsync(Guid securityId, string period = "Month", int take = 36, int? maxYearsBack = null, CancellationToken ct = default);
    /// <summary>Gets historical price data for a security.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<SecurityPriceDto>?> Securities_GetPricesAsync(Guid id, int skip = 0, int take = 50, CancellationToken ct = default);
    /// <summary>Imports security prices from an uploaded provider file.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="fileStream">The file stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="contentType">The content type.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SecurityPriceImportResultDto> Securities_ImportPricesAsync(
        Guid id,
        Stream fileStream,
        string fileName,
        string provider = "ing",
        string? contentType = null,
        CancellationToken ct = default);
    /// <summary>Enqueues a background task to backfill missing security data.</summary>
    /// <param name="securityId">The security id.</param>
    /// <param name="fromDateUtc">The from date utc.</param>
    /// <param name="toDateUtc">The to date utc.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BackgroundTaskInfo> Securities_EnqueueBackfillAsync(Guid? securityId, DateTime? fromDateUtc, DateTime? toDateUtc, CancellationToken ct = default);
    /// <summary>Lists upcoming or past dividends for a security.</summary>
    /// <param name="period">The period.</param>
    /// <param name="take">The take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<AggregatePointDto>> Securities_GetDividendsAsync(string? period = null, int? take = null, CancellationToken ct = default);
    /// <summary>Gets the compact return summary for a security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReturnSummaryDto?> Securities_GetReturnSummaryAsync(Guid id, CancellationToken ct = default);

    /// <summary>Gets the golden cross statistics (short-/long-term moving averages and phase) for a security.</summary>
    /// <param name="id">Security identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <see cref="GoldenCrossDto"/> when found; otherwise null.</returns>
    Task<GoldenCrossDto?> Securities_GetGoldenCrossAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets the trend reversal (bearish signal) analysis for a security.</summary>
    /// <param name="id">Security identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The <see cref="TrendReversalDto"/> when found; otherwise null.</returns>
    Task<TrendReversalDto?> Securities_GetTrendReversalAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets detailed return metrics for a security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<DetailedReturnMetricsDto?> Securities_GetReturnMetricsAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets periodic return data (annual/monthly) for a security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<PeriodicReturnsDto?> Securities_GetPeriodicReturnsAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets cashflow timeline data for a security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<CashflowTimelineDto?> Securities_GetCashflowTimelineAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets performance chart data for a security and time range. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="timeRange">The time range.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<PerformanceChartDataDto?> Securities_GetPerformanceChartAsync(Guid id, ChartTimeRange timeRange = ChartTimeRange.All, CancellationToken ct = default);
    /// <summary>Gets benchmark comparison data for a security. Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BenchmarkComparisonDto?> Securities_GetBenchmarkComparisonAsync(Guid id, CancellationToken ct = default);
    /// <summary>Gets return analysis settings for the current user. Returns null when not found.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ReturnAnalysisSettingsResponse?> Securities_GetReturnAnalysisSettingsAsync(CancellationToken ct = default);
    /// <summary>Updates return analysis settings for the current user. Returns true on success.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Securities_UpdateReturnAnalysisSettingsAsync(ReturnAnalysisSettingsUpdateRequest request, CancellationToken ct = default);
    /// <summary>Gets the KPI formula and cashflow breakdowns for a security (info side panel). Returns null when not found.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<KpiBreakdownDto>?> Securities_GetKpiBreakdownsAsync(Guid id, CancellationToken ct = default);
    /// <summary>Invalidates the return analysis cache for all securities of the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    Task Securities_ResetReturnCacheAsync(CancellationToken ct = default);
    /// <summary>Returns sparkline data for the security widget mini-chart.</summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<SparklineDataDto?> Securities_GetSparklineAsync(Guid id, CancellationToken ct = default);

    // Statement Drafts

    /// <summary>Lists open statement drafts for the current user.</summary>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<StatementDraftDto>> StatementDrafts_ListOpenAsync(int skip = 0, int take = 3, CancellationToken ct = default);
    /// <summary>Gets the count of open statement drafts.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<int> StatementDrafts_GetOpenCountAsync(CancellationToken ct = default);
    /// <summary>Deletes all statement drafts. Caution: irreversible!</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> StatementDrafts_DeleteAllAsync(CancellationToken ct = default);
    /// <summary>Uploads a statement file for processing.</summary>
    /// <param name="stream">The stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftUploadResult?> StatementDrafts_UploadAsync(Stream stream, string fileName, CancellationToken ct = default);
    /// <summary>Analyzes or executes a start page mass import batch.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<MassImportBatchResultDto?> StatementDrafts_ProcessMassImportAsync(MassImportBatchRequestDto request, CancellationToken ct = default);
    /// <summary>Creates an empty statement draft (no file) for the current user and returns its detail.</summary>
    /// <param name="fileName">The file name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_CreateAsync(string? fileName = null, CancellationToken ct = default);
    /// <summary>Gets the detail of a statement draft by id.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="headerOnly">The header only.</param>
    /// <param name="src">The src.</param>
    /// <param name="fromEntryDraftId">The from entry draft id.</param>
    /// <param name="fromEntryId">The from entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_GetAsync(Guid draftId, bool headerOnly = false, string? src = null, Guid? fromEntryDraftId = null, Guid? fromEntryId = null, CancellationToken ct = default);
    /// <summary>Gets the detail of a specific entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDetailDto?> StatementDrafts_GetEntryAsync(Guid draftId, Guid entryId, CancellationToken ct = default);
    /// <summary>
    /// Updates core fields of a draft entry (dates, amount, textual fields).
    /// </summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_UpdateEntryCoreAsync(Guid draftId, Guid entryId, StatementDraftUpdateEntryCoreRequest req, CancellationToken ct = default);
    /// <summary>Adds a new entry to a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_AddEntryAsync(Guid draftId, StatementDraftAddEntryRequest req, CancellationToken ct = default);
    /// <summary>Classifies a statement draft (automatic processing).</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_ClassifyAsync(Guid draftId, CancellationToken ct = default);
    /// <summary>Sets the account for a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="accountId">The account id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_SetAccountAsync(Guid draftId, Guid accountId, CancellationToken ct = default);
    /// <summary>Commits (books) a statement draft, creating postings.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<object?> StatementDrafts_CommitAsync(Guid draftId, StatementDraftCommitRequest req, CancellationToken ct = default);
    /// <summary>Sets the contact for an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_SetEntryContactAsync(Guid draftId, Guid entryId, StatementDraftSetContactRequest req, CancellationToken ct = default);
    /// <summary>Sets a cost-neutral flag for an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_SetEntryCostNeutralAsync(Guid draftId, Guid entryId, StatementDraftSetCostNeutralRequest req, CancellationToken ct = default);
    /// <summary>Sets the savings plan for an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_SetEntrySavingsPlanAsync(Guid draftId, Guid entryId, StatementDraftSetSavingsPlanRequest req, CancellationToken ct = default);
    /// <summary>Sets the security for an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_SetEntrySecurityAsync(Guid draftId, Guid entryId, StatementDraftSetEntrySecurityRequest req, CancellationToken ct = default);
    /// <summary>Sets an entry in a statement draft to archive on booking.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftEntryDto?> StatementDrafts_SetEntryArchiveOnBookingAsync(Guid draftId, Guid entryId, StatementDraftSetArchiveSavingsPlanOnBookingRequest req, CancellationToken ct = default);
    /// <summary>Validates a statement draft (checks for errors).</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<DraftValidationResultDto?> StatementDrafts_ValidateAsync(Guid draftId, CancellationToken ct = default);
    /// <summary>Validates an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<DraftValidationResultDto?> StatementDrafts_ValidateEntryAsync(Guid draftId, Guid entryId, CancellationToken ct = default);
    /// <summary>Books (commits) a statement draft, creating postings.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="forceWarnings">The force warnings.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BookingResult?> StatementDrafts_BookAsync(Guid draftId, bool forceWarnings = false, CancellationToken ct = default);
    /// <summary>Books (commits) an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="forceWarnings">The force warnings.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<BookingResult?> StatementDrafts_BookEntryAsync(Guid draftId, Guid entryId, bool forceWarnings = false, CancellationToken ct = default);
    /// <summary>Saves all details of an entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<object?> StatementDrafts_SaveEntryAllAsync(Guid draftId, Guid entryId, StatementDraftSaveEntryAllRequest req, CancellationToken ct = default);
    /// <summary>Deletes an entry from a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> StatementDrafts_DeleteEntryAsync(Guid draftId, Guid entryId, CancellationToken ct = default);
    /// <summary>Resets a duplicate entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<object?> StatementDrafts_ResetDuplicateEntryAsync(Guid draftId, Guid entryId, CancellationToken ct = default);
    /// <summary>Classifies a specific entry in a statement draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="entryId">The entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_ClassifyEntryAsync(Guid draftId, Guid entryId, CancellationToken ct = default);
    /// <summary>Downloads the original statement file for a draft.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<Stream?> StatementDrafts_DownloadOriginalAsync(Guid draftId, CancellationToken ct = default);
    /// <summary>Starts the classification of statement drafts as a background task.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftsClassifyStatus?> StatementDrafts_StartClassifyAsync(CancellationToken ct = default);
    /// <summary>Gets the status of the ongoing or last classification task for statement drafts.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftsClassifyStatus?> StatementDrafts_GetClassifyStatusAsync(CancellationToken ct = default);
    /// <summary>Starts the booking of all statement drafts as a background task.</summary>
    /// <param name="ignoreWarnings">The ignore warnings.</param>
    /// <param name="abortOnFirstIssue">The abort on first issue.</param>
    /// <param name="bookEntriesIndividually">The book entries individually.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftMassBookStatusDto?> StatementDrafts_StartBookAllAsync(bool ignoreWarnings, bool abortOnFirstIssue, bool bookEntriesIndividually, CancellationToken ct = default);
    /// <summary>Gets the status of the booking all task for statement drafts.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftMassBookStatusDto?> StatementDrafts_GetBookAllStatusAsync(CancellationToken ct = default);
    /// <summary>Cancels the booking all task for statement drafts.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> StatementDrafts_CancelBookAllAsync(CancellationToken ct = default);
    /// <summary>Deletes a statement draft. Returns false when not found.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> StatementDrafts_DeleteAsync(Guid draftId, CancellationToken ct = default);
    /// <summary>
    /// Applies a batch update for entries belonging to the specified draft. Returns success DTO on 200.
    /// On validation failure the underlying implementation should set <see cref="LastError"/>, <see cref="LastErrorCode"/>
    /// and return <c>null</c> (the raw error body may be available in <see cref="LastError"/>).
    /// </summary>
    /// <summary>
    /// Calls batch update endpoint and returns either a success DTO or an error DTO containing per-entry validation failures.
    /// </summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="req">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<(FinanceManager.Shared.Dtos.Statements.BatchUpdateSuccessResponseDto? Success, FinanceManager.Shared.Dtos.Statements.BatchUpdateErrorResponseDto? Error)> StatementDrafts_BatchUpdateDetailedAsync(Guid draftId, FinanceManager.Shared.Dtos.Statements.BatchUpdateRequestDto req, CancellationToken ct = default);
    // Add to IApiClient interface in the Statement Drafts region:
    /// <summary>
    /// Assigns or clears a split draft group for a draft entry and returns updated split difference.
    /// </summary>
    /// <param name="draftId">Draft identifier.</param>
    /// <param name="entryId">Entry identifier within the draft.</param>
    /// <param name="req">Split draft assignment request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Result DTO with updated split information or <c>null</c> when not found or invalid.</returns>
    Task<StatementDraftSetEntrySplitDraftResultDto?> StatementDrafts_SetEntrySplitDraftAsync(Guid draftId, Guid entryId, StatementDraftSetSplitDraftRequest req, CancellationToken ct = default);
    /// <summary>Sets the description of a statement draft and returns updated detail or null when not found.</summary>
    /// <param name="draftId">The draft id.</param>
    /// <param name="description">The description.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDetailDto?> StatementDrafts_SetDescriptionAsync(Guid draftId, string? description, CancellationToken ct = default);
    /// <summary>Creates a new preliminary (provisional) statement draft for the specified bank account.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<StatementDraftDto?> StatementDrafts_CreatePreliminaryAsync(CreatePreliminaryStatementDraftRequest request, CancellationToken ct = default);
    // Users
    /// <summary>Checks if any users exist in the system.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Users_HasAnyAsync(CancellationToken ct = default);

    // User Settings
    /// <summary>Gets the profile settings for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<UserProfileSettingsDto?> UserSettings_GetProfileAsync(CancellationToken ct = default);
    /// <summary>Updates the profile settings for the current user.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> UserSettings_UpdateProfileAsync(UserProfileSettingsUpdateRequest request, CancellationToken ct = default);
    /// <summary>Gets the import split settings for the current user.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<ImportSplitSettingsDto?> UserSettings_GetImportSplitAsync(CancellationToken ct = default);
    /// <summary>Updates the import split settings for the current user.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> UserSettings_UpdateImportSplitAsync(ImportSplitSettingsUpdateRequest request, CancellationToken ct = default);
    /// <summary>Changes the current user's password.</summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> UserSettings_ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);

    // Budgets

    /// <summary>
    /// Lists budget purposes for the current user.
    /// When <paramref name="from"/> and <paramref name="to"/> are provided, the server returns an overview that includes
    /// rule count and computed budget sum for the given period.
    /// </summary>
    /// <param name="skip">The skip.</param>
    /// <param name="take">The take.</param>
    /// <param name="sourceType">The source type.</param>
    /// <param name="q">The q.</param>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Budget.BudgetPurposeOverviewDto>> Budgets_ListPurposesAsync(
        int skip = 0,
        int take = 200,
        FinanceManager.Shared.Dtos.Budget.BudgetSourceType? sourceType = null,
        string? q = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default);

    /// <summary>
    /// Gets a budget purpose by id or null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetPurposeDto?> Budgets_GetPurposeAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a budget purpose.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetPurposeDto> Budgets_CreatePurposeAsync(FinanceManager.Shared.Dtos.Budget.BudgetPurposeCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates a budget purpose. Returns null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetPurposeDto?> Budgets_UpdatePurposeAsync(Guid id, FinanceManager.Shared.Dtos.Budget.BudgetPurposeUpdateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deletes a budget purpose. Returns false when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Budgets_DeletePurposeAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Lists rules for a budget purpose.
    /// </summary>
    /// <param name="budgetPurposeId">The budget purpose id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Budget.BudgetRuleDto>> Budgets_ListRulesByPurposeAsync(Guid budgetPurposeId, CancellationToken ct = default);

    /// <summary>
    /// Lists budget rules that apply to a budget category.
    /// </summary>
    /// <param name="budgetCategoryId">The budget category id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Budget.BudgetRuleDto>> Budgets_ListRulesByCategoryAsync(Guid budgetCategoryId, CancellationToken ct = default);

    /// <summary>
    /// Gets a budget rule by id or null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetRuleDto?> Budgets_GetRuleAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a budget rule.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetRuleDto> Budgets_CreateRuleAsync(FinanceManager.Shared.Dtos.Budget.BudgetRuleCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates a budget rule. Returns null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetRuleDto?> Budgets_UpdateRuleAsync(Guid id, FinanceManager.Shared.Dtos.Budget.BudgetRuleUpdateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deletes a budget rule. Returns false when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Budgets_DeleteRuleAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Lists overrides for a budget purpose.
    /// </summary>
    /// <param name="budgetPurposeId">The budget purpose id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Budget.BudgetOverrideDto>> Budgets_ListOverridesByPurposeAsync(Guid budgetPurposeId, CancellationToken ct = default);

    /// <summary>
    /// Gets a budget override by id or null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetOverrideDto?> Budgets_GetOverrideAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a budget override.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetOverrideDto> Budgets_CreateOverrideAsync(FinanceManager.Shared.Dtos.Budget.BudgetOverrideCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates a budget override. Returns null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetOverrideDto?> Budgets_UpdateOverrideAsync(Guid id, FinanceManager.Shared.Dtos.Budget.BudgetOverrideUpdateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deletes a budget override. Returns false when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Budgets_DeleteOverrideAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Lists budget categories for the current user.
    /// </summary>
    /// <param name="from">The from.</param>
    /// <param name="to">The to.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Budget.BudgetCategoryOverviewDto>> Budgets_ListCategoriesAsync(DateOnly? from = null, DateOnly? to = null, CancellationToken ct = default);

    /// <summary>
    /// Gets a budget category by id or null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetCategoryDto?> Budgets_GetCategoryAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Creates a budget category.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetCategoryDto> Budgets_CreateCategoryAsync(FinanceManager.Shared.Dtos.Budget.BudgetCategoryCreateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Updates a budget category. Returns null when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetCategoryDto?> Budgets_UpdateCategoryAsync(Guid id, FinanceManager.Shared.Dtos.Budget.BudgetCategoryUpdateRequest request, CancellationToken ct = default);

    /// <summary>
    /// Deletes a budget category. Returns false when not found.
    /// </summary>
    /// <param name="id">Identifier of the entity.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<bool> Budgets_DeleteCategoryAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Gets the budget report for a given period.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetReportDto> Budgets_GetReportAsync(FinanceManager.Shared.Dtos.Budget.BudgetReportRequest request, CancellationToken ct = default);

    /// <summary>
    /// Gets raw budget report data for a given period.
    /// </summary>
    /// <param name="request">Request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<FinanceManager.Shared.Dtos.Budget.BudgetReportRawDataDto> Budgets_GetReportRawAsync(FinanceManager.Shared.Dtos.Budget.BudgetReportRequest request, CancellationToken ct = default);


    /// <summary>
    /// Lists postings that are not covered by any budget purpose for the given range.
    /// </summary>
    /// <param name="from">Start of the range (inclusive).</param>
    /// <param name="to">End of the range (inclusive).</param>
    /// <param name="dateBasis">Whether booking date or valuta date is used for filtering/sorting.</param>
    /// <param name="kind">Optional discriminator to split unbudgeted postings (e.g. "selfCostNeutral" or "remaining").</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Postings.PostingServiceDto>> Budgets_GetUnbudgetedPostingsAsync(DateTime? from, DateTime? to, FinanceManager.Shared.Dtos.Budget.BudgetReportDateBasis dateBasis, string? kind = null, CancellationToken ct = default);

    // Portfolio Analysis Report

    /// <summary>
    /// Gets the portfolio analysis report for the current user (server-side cached, monthly validity).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The portfolio analysis report.</returns>
    Task<FinanceManager.Shared.Dtos.Portfolio.PortfolioAnalysisReportDto> Portfolio_GetAnalysisReportAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets the current user's portfolio KPI tile configuration (or defaults when none saved yet).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The current KPI tile configuration.</returns>
    Task<FinanceManager.Shared.Dtos.Portfolio.PortfolioKpiConfigurationDto> Portfolio_GetKpiConfigurationAsync(CancellationToken ct = default);

    /// <summary>
    /// Saves the current user's portfolio KPI tile configuration and invalidates the report cache.
    /// Returns <c>null</c> when the request payload was rejected as invalid.
    /// </summary>
    /// <param name="request">KPI configuration request payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The persisted configuration, or <c>null</c> on validation failure.</returns>
    Task<FinanceManager.Shared.Dtos.Portfolio.PortfolioKpiConfigurationDto?> Portfolio_SaveKpiConfigurationAsync(FinanceManager.Shared.Dtos.Portfolio.PortfolioKpiConfigurationRequest request, CancellationToken ct = default);

    /// <summary>
    /// Manually resets (invalidates) the portfolio analysis report cache for the current user.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the cache has been invalidated.</returns>
    Task Portfolio_ResetCacheAsync(CancellationToken ct = default);

    // Manual Currency Exchange Rates

    /// <summary>
    /// Lists the current user's manually entered foreign-exchange rates.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user's manual exchange rates.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Securities.ManualCurrencyExchangeRateDto>> CurrencyExchangeRates_GetManualAsync(CancellationToken ct = default);

    /// <summary>
    /// Creates or corrects one of the current user's manual foreign-exchange rates.
    /// Returns <c>null</c> when the request payload was rejected as invalid.
    /// </summary>
    /// <param name="request">Manual exchange-rate payload.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The persisted rate, or <c>null</c> on validation failure.</returns>
    Task<FinanceManager.Shared.Dtos.Securities.ManualCurrencyExchangeRateDto?> CurrencyExchangeRates_UpsertManualAsync(FinanceManager.Shared.Dtos.Securities.ManualCurrencyExchangeRateRequest request, CancellationToken ct = default);

    // MCP Accesses

    /// <summary>Returns the lightweight MCP feature status (whether the endpoint is enabled).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The status DTO.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpStatusDto> Mcp_GetStatusAsync(CancellationToken ct = default);

    /// <summary>Lists the MCP accesses of the current user.</summary>
    /// <param name="search">Optional name search text.</param>
    /// <param name="skip">Items to skip.</param>
    /// <param name="take">Items to take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The list of access list items.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Mcp.McpAccessListItemDto>> Mcp_ListAccessesAsync(string? search = null, int skip = 0, int take = 100, CancellationToken ct = default);

    /// <summary>Gets one MCP access detail or null when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The detail DTO or null.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessDetailDto?> Mcp_GetAccessAsync(Guid id, CancellationToken ct = default);

    /// <summary>Creates a new MCP access; the response contains the plaintext token once.</summary>
    /// <param name="request">Creation request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The created access plus plaintext token.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessCreatedDto> Mcp_CreateAccessAsync(FinanceManager.Shared.Dtos.Mcp.McpAccessCreateRequest request, CancellationToken ct = default);

    /// <summary>Updates an MCP access. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="request">Update request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when updated.</returns>
    Task<bool> Mcp_UpdateAccessAsync(Guid id, FinanceManager.Shared.Dtos.Mcp.McpAccessUpdateRequest request, CancellationToken ct = default);

    /// <summary>Replaces the individual scope profile of an access. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="request">Scope set request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when applied.</returns>
    Task<bool> Mcp_SetScopesAsync(Guid id, FinanceManager.Shared.Dtos.Mcp.McpScopeSetRequest request, CancellationToken ct = default);

    /// <summary>Replaces the filters of one scope row. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="scopeId">Scope row id.</param>
    /// <param name="request">Filter set request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when applied.</returns>
    Task<bool> Mcp_SetFiltersAsync(Guid id, Guid scopeId, FinanceManager.Shared.Dtos.Mcp.McpFilterSetRequest request, CancellationToken ct = default);

    /// <summary>Replaces the approval-grant profile of an access (granular mode).
    /// Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="request">Grant set request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when applied.</returns>
    Task<bool> Mcp_SetApprovalGrantsAsync(Guid id, FinanceManager.Shared.Dtos.Mcp.McpApprovalGrantSetRequest request, CancellationToken ct = default);

    /// <summary>Activates an access. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when changed.</returns>
    Task<bool> Mcp_ActivateAccessAsync(Guid id, CancellationToken ct = default);

    /// <summary>Deactivates an access. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when changed.</returns>
    Task<bool> Mcp_DeactivateAccessAsync(Guid id, CancellationToken ct = default);

    /// <summary>Rotates the token of an access; returns the new plaintext token once, or null when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The rotation result or null.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessRotatedDto?> Mcp_RotateTokenAsync(Guid id, CancellationToken ct = default);

    /// <summary>Revokes (deletes) an access. Returns false when not found.</summary>
    /// <param name="id">Access id.</param>
    /// <param name="reason">Optional revocation reason.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when revoked.</returns>
    Task<bool> Mcp_RevokeAccessAsync(Guid id, string? reason = null, CancellationToken ct = default);

    /// <summary>Lists the server-side access level definitions with their default scope profiles.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The level definitions.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Mcp.McpAccessLevelDto>> Mcp_GetLevelsAsync(CancellationToken ct = default);

    /// <summary>Loads the UI options of the access management (scope matrix, categories, TLS flag).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The options DTO.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessOptionsDto?> Mcp_GetOptionsAsync(CancellationToken ct = default);

    /// <summary>Lists the audit entries of the current user (newest first, filters AND-combined).</summary>
    /// <param name="from">Optional inclusive lower bound (UTC).</param>
    /// <param name="to">Optional inclusive upper bound (UTC).</param>
    /// <param name="category">Optional category (McpAuditCategory as short).</param>
    /// <param name="mcpAccessId">Optional access restriction.</param>
    /// <param name="correlationId">Optional correlation id.</param>
    /// <param name="toolName">Optional exact tool name.</param>
    /// <param name="result">Optional exact result code.</param>
    /// <param name="skip">Items to skip.</param>
    /// <param name="take">Items to take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The list of audit list items.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Mcp.McpAuditEntryListItemDto>> Mcp_ListAuditEntriesAsync(
        DateTime? from = null, DateTime? to = null, short? category = null,
        Guid? mcpAccessId = null, Guid? correlationId = null, string? toolName = null,
        string? result = null, int skip = 0, int take = 100, CancellationToken ct = default);

    /// <summary>Gets one audit entry detail incl. payload and field deltas, or null when not found.</summary>
    /// <param name="id">Entry id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The detail DTO or null.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAuditEntryDetailDto?> Mcp_GetAuditEntryAsync(Guid id, CancellationToken ct = default);

    /// <summary>Verifies the integrity of the own audit hash chain.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The verification result.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAuditVerifyResultDto> Mcp_VerifyAuditChainAsync(CancellationToken ct = default);

    /// <summary>Loads the usage overview of one own access (aggregated from the audit trail), or null when not found.</summary>
    /// <param name="accessId">Access id.</param>
    /// <param name="recent">Optional size of the recent-calls excerpt.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The usage DTO or null.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessUsageDto?> Mcp_GetAccessUsageAsync(Guid accessId, int recent = 10, CancellationToken ct = default);

    /// <summary>Builds the export download URL of the own audit protocol (browser download uses cookie auth).</summary>
    /// <param name="format"><c>csv</c> or <c>json</c>.</param>
    /// <param name="from">Optional inclusive lower bound (UTC).</param>
    /// <param name="to">Optional inclusive upper bound (UTC).</param>
    /// <param name="category">Optional category (McpAuditCategory as short).</param>
    /// <param name="mcpAccessId">Optional access restriction.</param>
    /// <param name="correlationId">Optional correlation id.</param>
    /// <param name="toolName">Optional exact tool name.</param>
    /// <param name="result">Optional exact result code.</param>
    /// <returns>The relative export URL.</returns>
    string Mcp_BuildAuditExportUrl(string format,
        DateTime? from = null, DateTime? to = null, short? category = null,
        Guid? mcpAccessId = null, Guid? correlationId = null, string? toolName = null,
        string? result = null);

    /// <summary>Lists the approval requests of the current user (inbox and history), newest first.</summary>
    /// <param name="status">Optional status filter (AiActionRequestStatus as short).</param>
    /// <param name="accessId">Optional requesting-access filter.</param>
    /// <param name="toolName">Optional exact <c>fm_*</c> tool name filter (server-side).</param>
    /// <param name="skip">Items to skip.</param>
    /// <param name="take">Items to take.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The matching request list items.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Mcp.AiActionRequestListItemDto>> Mcp_ListActionRequestsAsync(
        short? status = null, Guid? accessId = null, string? toolName = null, int skip = 0, int take = 100, CancellationToken ct = default);

    /// <summary>Gets one approval request detail or null when not found.</summary>
    /// <param name="id">Request id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The detail DTO or null.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.AiActionRequestDetailDto?> Mcp_GetActionRequestAsync(Guid id, CancellationToken ct = default);

    /// <summary>Approves a pending request. Returns false when not found/not owned.</summary>
    /// <param name="id">Request id.</param>
    /// <param name="decisionComment">Optional decision comment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when approved.</returns>
    Task<bool> Mcp_ApproveRequestAsync(Guid id, string? decisionComment = null, CancellationToken ct = default);

    /// <summary>Rejects a pending request. Returns false when not found/not owned.</summary>
    /// <param name="id">Request id.</param>
    /// <param name="decisionComment">Optional rejection reason (played back to the client).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when rejected.</returns>
    Task<bool> Mcp_RejectRequestAsync(Guid id, string? decisionComment = null, CancellationToken ct = default);

    /// <summary>Withdraws a still-pending request of the owner. Returns false when not found/not owned.</summary>
    /// <param name="id">Request id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>True when withdrawn.</returns>
    Task<bool> Mcp_CancelRequestAsync(Guid id, CancellationToken ct = default);

    /// <summary>Returns the number of currently pending approval requests of the current user (badge counter).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The pending request count.</returns>
    Task<int> Mcp_GetPendingApprovalCountAsync(CancellationToken ct = default);

    /// <summary>Applies one decision to a set of own pending requests; returns per-item outcomes.</summary>
    /// <param name="requestIds">Requests to decide.</param>
    /// <param name="approve">True approves, false rejects.</param>
    /// <param name="decisionComment">Optional decision comment.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Per-request outcome rows.</returns>
    Task<IReadOnlyList<FinanceManager.Shared.Dtos.Mcp.AiActionRequestBatchItemDto>> Mcp_DecideActionRequestsBatchAsync(
        IReadOnlyList<Guid> requestIds, bool approve, string? decisionComment = null, CancellationToken ct = default);

    /// <summary>Loads the instance-wide MCP security overview (Admin role only; metadata only).</summary>
    /// <param name="recent">Optional size of the security-events excerpt.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The security overview DTO or null when the caller is not an admin.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpSecurityOverviewDto?> Admin_McpSecurityOverviewAsync(int recent = 25, CancellationToken ct = default);

    /// <summary>Loads the database-stored, admin-editable MCP settings (Admin role only).</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The settings DTO or null when the caller is not an admin.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpSettingsDto?> Admin_McpGetSettingsAsync(CancellationToken ct = default);

    /// <summary>Persists the database-stored MCP settings (Admin role only).</summary>
    /// <param name="request">The update request.</param>
    /// <param name="ct">Cancellation token.</param>
    Task Admin_McpUpdateSettingsAsync(FinanceManager.Shared.Dtos.Mcp.McpSettingsUpdateRequest request, CancellationToken ct = default);

    /// <summary>Loads the agent-monitoring view of one own access (queue depth, pending age, 24h outcome counters).</summary>
    /// <param name="accessId">Access identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The monitoring DTO or null when not found.</returns>
    Task<FinanceManager.Shared.Dtos.Mcp.McpAccessMonitoringDto?> Mcp_GetAccessMonitoringAsync(Guid accessId, CancellationToken ct = default);
    /// <summary>Returns assignment candidates for an owned parent draft.</summary>
    /// <param name="draftId">Parent identifier.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Eligible candidates.</returns>
    Task<IReadOnlyList<StatementDraftAssignmentCandidateDto>> StatementDrafts_GetAssignmentCandidatesAsync(Guid draftId, CancellationToken ct = default);
}
