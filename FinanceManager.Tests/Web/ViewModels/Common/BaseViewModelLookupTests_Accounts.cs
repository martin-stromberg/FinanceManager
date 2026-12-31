using FinanceManager.Shared;
using FinanceManager.Shared.Dtos.Accounts;
using FinanceManager.Web.ViewModels.Common;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace FinanceManager.Tests.Web.ViewModels.Common;

/// <summary>
/// Covers the generic bank-account lookup behavior of <see cref="BaseViewModel"/>: search text,
/// paging and bank-contact filters must reach the server-side account query instead of narrowing an
/// already paged client-side result subset.
/// </summary>
public sealed class BaseViewModelLookupTests_Accounts
{
    private sealed class TestViewModel : BaseViewModel
    {
        public TestViewModel(IServiceProvider serviceProvider)
            : base(serviceProvider)
        {
        }
    }

    private static (TestViewModel Vm, Mock<IApiClient> ApiMock) CreateVm()
    {
        var services = new ServiceCollection();
        var apiMock = new Mock<IApiClient>();
        services.AddSingleton(apiMock.Object);
        return (new TestViewModel(services.BuildServiceProvider()), apiMock);
    }

    private static CardField AccountField(Guid? bankContactId = null)
        => new(
            "Card_Caption_StatementDrafts_AssignedAccount",
            CardFieldKind.Text,
            text: string.Empty,
            symbolId: null,
            amount: null,
            boolValue: null,
            editable: true,
            lookupType: "bankaccount",
            lookupField: "Name",
            valueId: null,
            lookupFilter: bankContactId.HasValue ? $"BankContactId={bankContactId.Value}" : null,
            hint: null,
            allowAdd: true);

    private static AccountDto Account(Guid id, string name, string? iban)
        => new(
            id,
            name,
            AccountType.Giro,
            iban,
            0m,
            Guid.NewGuid(),
            null,
            SavingsPlanExpectation.Optional,
            true);

    /// <summary>
    /// The account lookup forwards search text, paging and the bank-contact filter to the account API,
    /// so the server can filter before it applies the requested page window.
    /// </summary>
    [Fact]
    public async Task QueryLookupAsync_ShouldForwardSearchPagingAndContactFilter_WhenQueryingAccounts()
    {
        var (vm, apiMock) = CreateVm();
        var bankContactId = Guid.NewGuid();
        var account = Account(Guid.NewGuid(), "Zielkonto", "DE021234567890");
        apiMock
            .Setup(x => x.GetAccountsAsync(5, 10, bankContactId, "ziel", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { account });

        var items = await vm.QueryLookupAsync(AccountField(bankContactId), "ziel", 5, 10);

        var item = Assert.Single(items);
        Assert.Equal(account.Id, item.Key);
        Assert.Equal("Zielkonto (DE021234567890)", item.Name);
        apiMock.Verify(x => x.GetAccountsAsync(5, 10, bankContactId, "ziel", It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// A server-side IBAN match remains visible even when the typed IBAN uses spaces and hyphens;
    /// the lookup must not apply a second, weaker client-side contains filter to the server result.
    /// </summary>
    [Fact]
    public async Task QueryLookupAsync_ShouldKeepNormalizedIbanMatch_WhenServerAlreadyFiltered()
    {
        var (vm, apiMock) = CreateVm();
        const string typedIban = "de12 3456-7890";
        var account = Account(Guid.NewGuid(), "Rücklage", "DE1234567890");
        apiMock
            .Setup(x => x.GetAccountsAsync(0, 10, null, typedIban, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { account });

        var items = await vm.QueryLookupAsync(AccountField(), typedIban, 0, 10);

        var item = Assert.Single(items);
        Assert.Equal(account.Id, item.Key);
    }

    /// <summary>
    /// An account positioned after the first ten unfiltered accounts is still found because the
    /// server applies the search text before the requested ten-item page window.
    /// </summary>
    [Fact]
    public async Task QueryLookupAsync_ShouldFindAccountBeyondFirstServerPage_WhenSearchNarrowsBeforePaging()
    {
        var (vm, apiMock) = CreateVm();
        var firstPageAccounts = new[]
        {
            Account(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Konto 01", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000002"), "Konto 02", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000003"), "Konto 03", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000004"), "Konto 04", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000005"), "Konto 05", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000006"), "Konto 06", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000007"), "Konto 07", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000008"), "Konto 08", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000009"), "Konto 09", null),
            Account(Guid.Parse("10000000-0000-0000-0000-000000000010"), "Konto 10", null)
        };
        var target = Account(Guid.Parse("10000000-0000-0000-0000-000000000011"), "Zielkonto", "DE021234567890");
        var allAccounts = firstPageAccounts.Concat(new[] { target }).ToArray();
        apiMock
            .Setup(x => x.GetAccountsAsync(It.IsAny<int>(), It.IsAny<int>(), null, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int skip, int take, Guid? bankContactId, string? q, CancellationToken ct) => allAccounts
                .Where(a => string.IsNullOrWhiteSpace(q) || a.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
                .Skip(skip)
                .Take(take)
                .ToArray());

        var items = await vm.QueryLookupAsync(AccountField(), "ziel", 0, 10);

        var item = Assert.Single(items);
        Assert.Equal(target.Id, item.Key);
    }
}
