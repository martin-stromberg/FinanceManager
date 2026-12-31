using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Vml;
using FinanceManager.Domain.Accounts;
using FinanceManager.Domain.Attachments; // new
using FinanceManager.Domain.Budget;
using FinanceManager.Domain.Contacts;
using FinanceManager.Domain.Mcp;
using FinanceManager.Domain.Notifications; // new
using FinanceManager.Domain.Portfolio;
using FinanceManager.Domain.Postings;
using FinanceManager.Domain.Reports; // added
using FinanceManager.Domain.Savings;
using FinanceManager.Domain.Securities;
using FinanceManager.Domain.Security; // new
using FinanceManager.Domain.Statements;
using FinanceManager.Domain.Users;
using FinanceManager.Domain.WellKnown;
using FinanceManager.Infrastructure.Backups;
using FinanceManager.Infrastructure.Notifications; // new
using FinanceManager.Infrastructure.Statements;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using FinanceManager.Shared.Dtos.Budget;

namespace FinanceManager.Infrastructure;

/// <summary>
/// EF Core <see cref="DbContext"/> for the FinanceManager application.
/// Exposes DbSet properties for all domain aggregates and configures the model mappings.
/// Inherits from IdentityDbContext to include ASP.NET Identity user/role stores.
/// </summary>
public class AppDbContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
{
    /// <summary>
    /// Creates a new instance of <see cref="AppDbContext"/> using the provided options.
    /// </summary>
    /// <param name="options">The options to configure the context (provider, connection string, etc.).</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    /// <summary>Bank accounts.</summary>
    /// <returns>The result.</returns>
    public DbSet<Account> Accounts
    {
        get
        {
            return Set<Account>();
        }
    }
    /// <summary>Linked sub-IBANs for collection accounts.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountLinkedIban> AccountLinkedIbans
    {
        get
        {
            return Set<AccountLinkedIban>();
        }
    }
    /// <summary>Posting rules (Kontierungsregeln) of bank accounts.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountPostingRule> AccountPostingRules
    {
        get
        {
            return Set<AccountPostingRule>();
        }
    }
    /// <summary>Account sharing links.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountShare> AccountShares
    {
        get
        {
            return Set<AccountShare>();
        }
    }
    /// <summary>Contacts (counterparties, banks, self).</summary>
    /// <returns>The result.</returns>
    public DbSet<Contact> Contacts
    {
        get
        {
            return Set<Contact>();
        }
    }
    /// <summary>Contact categories.</summary>
    /// <returns>The result.</returns>
    public DbSet<ContactCategory> ContactCategories
    {
        get
        {
            return Set<ContactCategory>();
        }
    }
    /// <summary>Alias names for contact matching.</summary>
    /// <returns>The result.</returns>
    public DbSet<AliasName> AliasNames
    {
        get
        {
            return Set<AliasName>();
        }
    }
    /// <summary>Statement import batches metadata.</summary>
    /// <returns>The result.</returns>
    public DbSet<StatementImport> StatementImports
    {
        get
        {
            return Set<StatementImport>();
        }
    }
    /// <summary>Statement entry records created from imports.</summary>
    /// <returns>The result.</returns>
    public DbSet<StatementEntry> StatementEntries
    {
        get
        {
            return Set<StatementEntry>();
        }
    }
    /// <summary>Postings (ledger entries).</summary>
    /// <returns>The result.</returns>
    public DbSet<Posting> Postings
    {
        get
        {
            return Set<Posting>();
        }
    }
    /// <summary>Statement import drafts.</summary>
    /// <returns>The result.</returns>
    public DbSet<StatementDraft> StatementDrafts
    {
        get
        {
            return Set<StatementDraft>();
        }
    }
    /// <summary>Entries inside statement drafts.</summary>
    /// <returns>The result.</returns>
    public DbSet<StatementDraftEntry> StatementDraftEntries
    {
        get
        {
            return Set<StatementDraftEntry>();
        }
    }
    /// <summary>Durable booking guards preventing concurrent booking of one draft.</summary>
    /// <returns>The result.</returns>
    public DbSet<StatementDraftBookingGuard> StatementDraftBookingGuards
    {
        get
        {
            return Set<StatementDraftBookingGuard>();
        }
    }
    /// <summary>Savings plans.</summary>
    /// <returns>The result.</returns>
    public DbSet<SavingsPlan> SavingsPlans
    {
        get
        {
            return Set<SavingsPlan>();
        }
    }
    /// <summary>Savings plan categories.</summary>
    public DbSet<SavingsPlanCategory> SavingsPlanCategories { get; set; } = null!;
    /// <summary>Explicit many-to-many links between savings plans and accounts.</summary>
    /// <returns>The result.</returns>
    public DbSet<SavingsPlanAccountLink> SavingsPlanAccountLinks
    {
        get
        {
            return Set<SavingsPlanAccountLink>();
        }
    }
    /// <summary>Securities / stocks.</summary>
    /// <returns>The result.</returns>
    public DbSet<FinanceManager.Domain.Securities.Security> Securities => Set<FinanceManager.Domain.Securities.Security>();
    /// <summary>Security categories.</summary>
    /// <returns>The result.</returns>
    public DbSet<SecurityCategory> SecurityCategories
    {
        get
        {
            return Set<SecurityCategory>();
        }
    }
    /// <summary>Aggregated posting values (pre-computed).</summary>
    /// <returns>The result.</returns>
    public DbSet<PostingAggregate> PostingAggregates
    {
        get
        {
            return Set<PostingAggregate>();
        }
    }
    /// <summary>Security historical prices.</summary>
    /// <returns>The result.</returns>
    public DbSet<SecurityPrice> SecurityPrices
    {
        get
        {
            return Set<SecurityPrice>();
        }
    }
    /// <summary>Global currency exchange rates (cross-user reference data, no owner).</summary>
    /// <returns>The result.</returns>
    public DbSet<CurrencyExchangeRate> CurrencyExchangeRates
    {
        get
        {
            return Set<CurrencyExchangeRate>();
        }
    }
    /// <summary>User-owned manually entered currency exchange rates, separate from the global reference pool.</summary>
    /// <returns>The result.</returns>
    public DbSet<ManualCurrencyExchangeRate> ManualCurrencyExchangeRates
    {
        get
        {
            return Set<ManualCurrencyExchangeRate>();
        }
    }
    /// <summary>Backup records stored for the user.</summary>
    /// <returns>The result.</returns>
    public DbSet<BackupRecord> Backups
    {
        get
        {
            return Set<BackupRecord>();
        }
    }
    /// <summary>Saved report favorites.</summary>
    /// <returns>The result.</returns>
    public DbSet<ReportFavorite> ReportFavorites
    {
        get
        {
            return Set<ReportFavorite>();
        }
    } // new
    /// <summary>Home KPI configuration records.</summary>
    /// <returns>The result.</returns>
    public DbSet<HomeKpi> HomeKpis
    {
        get
        {
            return Set<HomeKpi>();
        }
    } // new
    /// <summary>Suppressed projection expectations scoped to report favorites.</summary>
    /// <returns>The result.</returns>
    public DbSet<ReportSuppressedExpectation> ReportSuppressedExpectations
    {
        get
        {
            return Set<ReportSuppressedExpectation>();
        }
    }
    /// <summary>Cached report data entries.</summary>
    /// <returns>The result.</returns>
    public DbSet<ReportCacheEntry> ReportCacheEntries
    {
        get
        {
            return Set<ReportCacheEntry>();
        }
    }
    /// <summary>Per-user portfolio analysis report KPI tile configuration.</summary>
    /// <returns>The result.</returns>
    public DbSet<PortfolioKpiConfiguration> PortfolioKpiConfigurations
    {
        get
        {
            return Set<PortfolioKpiConfiguration>();
        }
    }
    /// <summary>IP blocks for rate limiting / security.</summary>
    /// <returns>The result.</returns>
    public DbSet<IpBlock> IpBlocks
    {
        get
        {
            return Set<IpBlock>();
        }
    } // new
    /// <summary>Security.txt settings.</summary>
    /// <returns>The result.</returns>
    public DbSet<SecurityTxtSettings> SecurityTxtSettings
    {
        get
        {
            return Set<SecurityTxtSettings>();
        }
    }
    /// <summary>Well-known endpoint settings.</summary>
    /// <returns>The result.</returns>
    public DbSet<WellKnownSettings> WellKnownSettings
    {
        get
        {
            return Set<WellKnownSettings>();
        }
    }
    /// <summary>Notification entities for user notifications.</summary>
    /// <returns>The result.</returns>
    public DbSet<Notification> Notifications
    {
        get
        {
            return Set<Notification>();
        }
    } // new
    /// <summary>Attachments stored in the database (binary or URL references).</summary>
    /// <returns>The result.</returns>
    public DbSet<Attachment> Attachments
    {
        get
        {
            return Set<Attachment>();
        }
    } // new
    /// <summary>Attachment categories.</summary>
    /// <returns>The result.</returns>
    public DbSet<AttachmentCategory> AttachmentCategories
    {
        get
        {
            return Set<AttachmentCategory>();
        }
    } // new
    /// <summary>Budget categories.</summary>
    /// <returns>The result.</returns>
    public DbSet<BudgetCategory> BudgetCategories
    {
        get
        {
            return Set<BudgetCategory>();
        }
    }
    /// <summary>Budget purposes.</summary>
    /// <returns>The result.</returns>
    public DbSet<BudgetPurpose> BudgetPurposes
    {
        get
        {
            return Set<BudgetPurpose>();
        }
    }

    /// <summary>Budget rules.</summary>
    /// <returns>The result.</returns>
    public DbSet<BudgetRule> BudgetRules
    {
        get
        {
            return Set<BudgetRule>();
        }
    }

    /// <summary>Budget overrides.</summary>
    /// <returns>The result.</returns>
    public DbSet<BudgetOverride> BudgetOverrides
    {
        get
        {
            return Set<BudgetOverride>();
        }
    }

    /// <summary>MCP accesses (token-authenticated channels for MCP clients).</summary>
    /// <returns>The result.</returns>
    public DbSet<McpAccess> McpAccesses
    {
        get
        {
            return Set<McpAccess>();
        }
    }

    /// <summary>Scope tuples of individually configured MCP accesses.</summary>
    /// <returns>The result.</returns>
    public DbSet<McpAccessScope> McpAccessScopes
    {
        get
        {
            return Set<McpAccessScope>();
        }
    }

    /// <summary>Approval grants of MCP accesses (granular approval mode).</summary>
    /// <returns>The result.</returns>
    public DbSet<McpAccessApprovalGrant> McpAccessApprovalGrants
    {
        get
        {
            return Set<McpAccessApprovalGrant>();
        }
    }

    /// <summary>Append-only MCP audit entries (hash-chained).</summary>
    /// <returns>The result.</returns>
    public DbSet<McpAuditEntry> McpAuditEntries
    {
        get
        {
            return Set<McpAuditEntry>();
        }
    }

    /// <summary>Field deltas of MCP audit entries.</summary>
    /// <returns>The result.</returns>
    public DbSet<McpAuditEntryChange> McpAuditEntryChanges
    {
        get
        {
            return Set<McpAuditEntryChange>();
        }
    }

    /// <summary>MCP approval requests — the persistent execution queue.</summary>
    /// <returns>The result.</returns>
    public DbSet<AiActionRequest> AiActionRequests
    {
        get
        {
            return Set<AiActionRequest>();
        }
    }

    /// <summary>Database-stored, admin-editable MCP switches (singleton row).</summary>
    /// <returns>The result.</returns>
    public DbSet<McpSettings> McpSettings
    {
        get
        {
            return Set<McpSettings>();
        }
    }

    /// <summary>Installation-wide marker controlling the one-time creation of account reconciliation runs.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountReconciliationBootstrap> AccountReconciliationBootstraps
    {
        get
        {
            return Set<AccountReconciliationBootstrap>();
        }
    }

    /// <summary>One-time reconciliation runs per user.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountReconciliationRun> AccountReconciliationRuns
    {
        get
        {
            return Set<AccountReconciliationRun>();
        }
    }

    /// <summary>Protocol entries of captured accounts inside reconciliation runs.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountReconciliationEntry> AccountReconciliationEntries
    {
        get
        {
            return Set<AccountReconciliationEntry>();
        }
    }

    /// <summary>Protocol details of diverging aggregate period values inside reconciliation entries.</summary>
    /// <returns>The result.</returns>
    public DbSet<AccountReconciliationAggregateEntry> AccountReconciliationAggregateEntries
    {
        get
        {
            return Set<AccountReconciliationAggregateEntry>();
        }
    }

    /// <summary>
    /// Configure the EF Core model: indexes, constraints and relationships.
    /// </summary>
    /// <param name="modelBuilder">The model builder to configure entities on. Must not be <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="modelBuilder"/> is <c>null</c>.</exception>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(b =>
        {
            b.HasIndex(x => x.UserName).IsUnique();
            b.Property(x => x.UserName).HasMaxLength(100).IsRequired();
            b.Property(x => x.PasswordHash).IsRequired();
            // Import split settings columns
            b.Property(x => x.ImportSplitMode).HasConversion<short>().IsRequired();
            b.Property(x => x.ImportMaxEntriesPerDraft).IsRequired();
            b.Property(x => x.ImportMonthlySplitThreshold);
            b.Property(x => x.MassImportDialogPolicy)
                .HasConversion<short>()
                .HasDefaultValue(FinanceManager.Shared.Dtos.Statements.MassImportDialogPolicy.OnMissingInformation)
                .HasSentinel(FinanceManager.Shared.Dtos.Statements.MassImportDialogPolicy.OnMissingInformation)
                .IsRequired();
            b.Property(x => x.KnownContactAutoCreateEnabled).HasDefaultValue(true).IsRequired();
            b.Property(x => x.AlphaVantageApiKey).HasMaxLength(2048);
            b.Property(x => x.ShareAlphaVantageApiKey).HasDefaultValue(false);
            b.Property(x => x.CacheKpisInLocalStorage).HasDefaultValue(false).IsRequired();
            b.Property(x => x.ShowConfirmations).HasDefaultValue(true).IsRequired();
            b.Property(x => x.GoldenCrossNotificationsEnabled).HasDefaultValue(true).IsRequired();
            b.Property(x => x.TrendReversalNotificationsEnabled).HasDefaultValue(true).IsRequired();
            // Return analysis settings
            b.Property(x => x.BenchmarkSecurityId);
            b.Property(x => x.ShowSharpeRatio).HasDefaultValue(false).IsRequired();
            b.Property(x => x.RiskFreeRate).HasPrecision(18, 6).HasDefaultValue(0m).IsRequired();
            b.HasOne<FinanceManager.Domain.Securities.Security>()
                .WithMany()
                .HasForeignKey(x => x.BenchmarkSecurityId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Account>(b =>
        {
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Iban).HasMaxLength(34);
            // ✅ FIXED: Add unique index for IBAN (per user, only when IBAN is provided)
            b.HasIndex(x => new { x.OwnerUserId, x.Iban })
                .IsUnique()
                .HasFilter("[Iban] IS NOT NULL");
            // Symbol: optional attachment reference
            b.Property(x => x.SymbolAttachmentId);
            b.HasIndex(x => x.SymbolAttachmentId);

            // SavingsPlanExpectation mapping
            b.Property(x => x.SavingsPlanExpectation).HasConversion<short>().IsRequired();
            b.Property(x => x.SecurityProcessingEnabled).HasDefaultValue(true).IsRequired();
            b.Property(x => x.IsCollectionAccount).HasDefaultValue(false).IsRequired();
        });

        modelBuilder.Entity<AccountLinkedIban>(b =>
        {
            b.ToTable("AccountLinkedIbans");
            b.HasKey(x => x.Id);
            b.Property(x => x.Iban).HasMaxLength(34).IsRequired();
            b.HasIndex(x => new { x.AccountId, x.Iban }).IsUnique();
            b.HasOne(x => x.Account)
             .WithMany()
             .HasForeignKey(x => x.AccountId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AccountPostingRule>(b =>
        {
            b.ToTable("AccountPostingRules");
            b.HasKey(x => x.Id);
            b.Property(x => x.Pattern).HasMaxLength(200).IsRequired();
            b.Property(x => x.Field).HasConversion<int>().IsRequired();
            b.Property(x => x.PostingType).HasConversion<int>().IsRequired();
            b.Property(x => x.OrderIndex).IsRequired();
            b.HasIndex(x => x.AccountId);
            b.HasOne(x => x.Account)
             .WithMany()
             .HasForeignKey(x => x.AccountId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Contact>(b =>
        {
            b.HasIndex(x => new { x.OwnerUserId, x.Name });
            // Ensure only a single Self contact per owner
            b.HasIndex(x => new { x.OwnerUserId, x.Type })
             .IsUnique()
             .HasFilter("[Type] = 0");
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.HasOne<ContactCategory>()
             .WithMany()
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ContactCategory>(b =>
        {
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<AliasName>(b =>
        {
            b.HasIndex(x => new { x.ContactId, x.Pattern }).IsUnique();
            b.Property(x => x.Pattern).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<StatementImport>(b =>
        {
            b.HasIndex(x => new { x.AccountId, x.ImportedAtUtc });
            b.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        });

        modelBuilder.Entity<StatementEntry>(b =>
        {
            b.HasIndex(x => x.RawHash).IsUnique();
            b.Property(x => x.Subject).HasMaxLength(500).IsRequired();
            b.Property(x => x.RawHash).HasMaxLength(128).IsRequired();
            b.Property(x => x.SavingsPlanId);
            b.HasOne<SavingsPlan>()
             .WithMany()
             .HasForeignKey(x => x.SavingsPlanId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Posting>(b =>
        {
            b.HasIndex(x => new { x.AccountId, x.BookingDate });
            b.HasIndex(x => new { x.SecurityId, x.BookingDate });
            b.Property(p => p.ParentId);
            b.Property(p => p.OriginalAmount).HasPrecision(18, 2);
            b.Property(p => p.PostingType).HasConversion<int>().HasDefaultValue(FinanceManager.Shared.Dtos.Postings.BankPostingType.Unspecified).IsRequired();
            b.ToTable(t => t.HasCheckConstraint("CK_Postings_HasReference", "[AccountId] IS NOT NULL OR [ContactId] IS NOT NULL OR [SavingsPlanId] IS NOT NULL OR [SecurityId] IS NOT NULL"));
        });

        modelBuilder.Entity<StatementDraft>(b =>
        {
            b.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            b.HasMany<StatementDraftEntry>("Entries")
              .WithOne()
              .HasForeignKey(e => e.DraftId)
              .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.OwnerUserId, x.CreatedUtc });
            // NEW: index for upload group
            b.HasIndex(x => x.UploadGroupId);
        });

        modelBuilder.Entity<StatementDraftEntry>(b =>
        {
            b.Property(x => x.Subject).HasMaxLength(500).IsRequired();
            b.Property(x => x.PostingType).HasConversion<int>().HasDefaultValue(FinanceManager.Shared.Dtos.Postings.BankPostingType.Unspecified).IsRequired();
            b.Property(x => x.IsPostingTypeManual).HasDefaultValue(false).IsRequired();
            b.HasIndex(x => new { x.DraftId, x.BookingDate });
        });

        // SavingsPlanCategory
        modelBuilder.Entity<SavingsPlanCategory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.OwnerUserId).IsRequired();
        });

        // SavingsPlan
        modelBuilder.Entity<SavingsPlan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(x => x.TargetAmount).HasPrecision(18, 2);
            entity.Property(x => x.CreatedUtc).IsRequired();
            entity.Property(x => x.IsActive).IsRequired();
            entity.Property(e => e.OwnerUserId).IsRequired();
            entity.Property(e => e.ContractNumber).HasMaxLength(100);
            entity.HasOne<SavingsPlanCategory>()
                  .WithMany()
                  .HasForeignKey(e => e.CategoryId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // SavingsPlanAccountLink (explicit n:m join between SavingsPlan and Account)
        modelBuilder.Entity<SavingsPlanAccountLink>(entity =>
        {
            entity.ToTable("SavingsPlanAccountLinks");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OwnerUserId).IsRequired();
            entity.HasIndex(e => new { e.SavingsPlanId, e.AccountId }).IsUnique();
            entity.HasIndex(e => e.AccountId);
            entity.HasIndex(e => e.OwnerUserId);
            entity.HasOne(e => e.SavingsPlan)
                  .WithMany()
                  .HasForeignKey(e => e.SavingsPlanId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Account)
                  .WithMany()
                  .HasForeignKey(e => e.AccountId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<StatementDraftEntry>(b =>
        {
            b.Property<Guid?>("SplitDraftId")
                .HasColumnType("uniqueidentifier");

            b.HasIndex("SplitDraftId")
                .IsUnique()
                .HasFilter("[SplitDraftId] IS NOT NULL");

            b.HasOne<StatementDraft>()
                .WithMany()
                .HasForeignKey("SplitDraftId")
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FinanceManager.Domain.Securities.Security>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.OwnerUserId, x.Identifier });
            b.Property(x => x.Name).HasMaxLength(200).IsRequired();
            b.Property(x => x.Identifier).HasMaxLength(50).IsRequired();
            b.Property(x => x.CurrencyCode).HasMaxLength(10).IsRequired();
            b.Property(x => x.AlphaVantageCode).HasMaxLength(50);
            b.Property(x => x.Region).HasMaxLength(255);
            b.Property(x => x.Sector).HasMaxLength(255);
            b.Property(x => x.GoldenCrossNotifiedPhase)
                .HasConversion<short>()
                .HasDefaultValue(FinanceManager.Domain.Securities.GoldenCrossPhase.Far)
                .HasSentinel(FinanceManager.Domain.Securities.GoldenCrossPhase.Far)
                .IsRequired();
            b.Property(x => x.TrendReversalNotifiedStatus)
                .HasConversion<short>()
                .HasDefaultValue(FinanceManager.Domain.Securities.TrendStatus.Intact)
                .HasSentinel(FinanceManager.Domain.Securities.TrendStatus.Intact)
                .IsRequired();
            b.HasOne<SecurityCategory>()
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SecurityCategory>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.OwnerUserId).IsRequired();
        });

        modelBuilder.Entity<PostingAggregate>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.SecuritySubType);
            b.Property(x => x.DateKind);
            // broad unique index including subtype and date kind (only matters for security)
            b.HasIndex(x => new { x.Kind, x.AccountId, x.ContactId, x.SavingsPlanId, x.SecurityId, x.SecuritySubType, x.Period, x.PeriodStart, x.DateKind }).IsUnique();
            b.HasIndex(x => new { x.Kind, x.AccountId, x.Period, x.PeriodStart, x.DateKind })
                .IsUnique()
                .HasFilter("[AccountId] IS NOT NULL AND [ContactId] IS NULL AND [SavingsPlanId] IS NULL AND [SecurityId] IS NULL");
            b.HasIndex(x => new { x.Kind, x.ContactId, x.Period, x.PeriodStart, x.DateKind })
                .IsUnique()
                .HasFilter("[ContactId] IS NOT NULL AND [AccountId] IS NULL AND [SavingsPlanId] IS NULL AND [SecurityId] IS NULL");
            b.HasIndex(x => new { x.Kind, x.SavingsPlanId, x.Period, x.PeriodStart, x.DateKind })
                .IsUnique()
                .HasFilter("[SavingsPlanId] IS NOT NULL AND [AccountId] IS NULL AND [ContactId] IS NULL AND [SecurityId] IS NULL");
            b.HasIndex(x => new { x.Kind, x.SecurityId, x.SecuritySubType, x.Period, x.PeriodStart, x.DateKind })
                .IsUnique()
                .HasFilter("[SecurityId] IS NOT NULL AND [AccountId] IS NULL AND [ContactId] IS NULL AND [SavingsPlanId] IS NULL");
        });

        modelBuilder.Entity<StatementDraftEntry>(b =>
        {
            b.Property<Guid?>("SecurityId");
            b.Property<SecurityTransactionType?>("SecurityTransactionType");
            b.Property<decimal?>("SecurityQuantity").HasPrecision(18, 6);
            b.Property<decimal?>("SecurityFeeAmount").HasPrecision(18, 2);
            b.Property<decimal?>("SecurityTaxAmount").HasPrecision(18, 2);
            b.HasIndex("SecurityId");
        });

        modelBuilder.Entity<StatementDraftBookingGuard>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.DraftId }).IsUnique();
            b.HasIndex(x => x.ExpiresUtc);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.DraftId).IsRequired();
            b.Property(x => x.LockToken).IsRequired();
            b.Property(x => x.AcquiredUtc).IsRequired();
            b.Property(x => x.ExpiresUtc).IsRequired();
            b.HasOne<StatementDraft>()
                .WithMany()
                .HasForeignKey(x => x.DraftId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SecurityPrice>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.SecurityId, x.Date }).IsUnique();
            b.Property(x => x.Date).IsRequired();
            b.Property(x => x.Close).HasPrecision(18, 4).IsRequired();
        });

        modelBuilder.Entity<CurrencyExchangeRate>(b =>
        {
            b.HasKey(x => x.Id);
            // Global reference pool (no OwnerUserId): one row per currency/date/source.
            b.HasIndex(x => new { x.CurrencyCode, x.Date, x.Source }).IsUnique();
            b.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
            b.Property(x => x.Date).IsRequired();
            b.Property(x => x.RatePerEur).HasPrecision(18, 6).IsRequired();
            b.Property(x => x.Source).HasMaxLength(40).IsRequired();
        });

        modelBuilder.Entity<ManualCurrencyExchangeRate>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.CurrencyCode, x.Date }).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.CurrencyCode).HasMaxLength(8).IsRequired();
            b.Property(x => x.Date).IsRequired();
            b.Property(x => x.RatePerEur).HasPrecision(18, 6).IsRequired();
        });

        modelBuilder.Entity<BackupRecord>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.CreatedUtc });
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.Source).HasMaxLength(40).IsRequired();
            b.Property(x => x.StoragePath).HasMaxLength(400).IsRequired();
        });

        // ReportFavorite configuration
        modelBuilder.Entity<ReportFavorite>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.Property(x => x.PostingKind).IsRequired();
            b.Property(x => x.Interval).HasConversion<int>().IsRequired();
            b.Property(x => x.Take).IsRequired();
        });

        // ReportSuppressedExpectation configuration
        modelBuilder.Entity<ReportSuppressedExpectation>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.ReportFavoriteId).IsRequired();
            b.Property(x => x.Kind).HasConversion<int>().IsRequired();
            b.Property(x => x.EntityId).IsRequired();
            b.Property(x => x.PriorYearDate).IsRequired();
            b.Property(x => x.SuppressedAtUtc).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.ReportFavoriteId, x.Kind, x.EntityId, x.PriorYearDate })
                .IsUnique()
                .HasFilter("[PostingId] IS NULL");
            b.HasIndex(x => new { x.OwnerUserId, x.ReportFavoriteId, x.Kind, x.EntityId, x.PriorYearDate, x.PostingId }).IsUnique();
            // Suppressions are meaningless without the favorite; remove them when it is deleted.
            b.HasOne(x => x.ReportFavorite)
                .WithMany()
                .HasForeignKey(x => x.ReportFavoriteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReportCacheEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.CacheKey }).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.CacheKey).HasMaxLength(120).IsRequired();
            b.Property(x => x.CacheValue).IsRequired();
            b.Property(x => x.NeedsRefresh).IsRequired();
            b.Property(x => x.Parameter).HasMaxLength(200).IsRequired();
            b.Property(x => x.CacheValidUntilUtc);
        });

        // PortfolioKpiConfiguration
        modelBuilder.Entity<PortfolioKpiConfiguration>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.OwnerUserId).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.ActiveTileIds).IsRequired();
            b.Property(x => x.TileOrder).IsRequired();
            b.Property(x => x.UpdatedUtc).IsRequired();
        });

        // HomeKpi configuration
        modelBuilder.Entity<HomeKpi>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.SortOrder });
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.DisplayMode).HasConversion<int>().IsRequired();
            b.Property(x => x.Kind).HasConversion<int>().IsRequired();
            b.Property(x => x.SortOrder).IsRequired();
            b.Property(x => x.Title).HasMaxLength(120);
            b.Property(x => x.PredefinedType).HasConversion<int?>();
            // Optional FK to ReportFavorite; on delete favorite -> cascade remove dependent KPIs
            b.HasOne<ReportFavorite>()
                .WithMany()
                .HasForeignKey(x => x.ReportFavoriteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // IpBlock configuration
        modelBuilder.Entity<IpBlock>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.IpAddress).IsUnique();
            b.Property(x => x.IpAddress).HasMaxLength(64).IsRequired();
        });

        // Notifications
        NotificationModelConfig.Configure(modelBuilder);

        // Attachments
        modelBuilder.Entity<Attachment>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            b.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            b.Property(x => x.Sha256).HasMaxLength(64);
            b.Property(x => x.Url).HasMaxLength(1000);
            b.Property(x => x.Note).HasMaxLength(500);
            b.Property(x => x.EntityKind).HasConversion<short>().IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.EntityKind, x.EntityId });
            b.HasIndex(x => new { x.Sha256, x.OwnerUserId });
            b.HasOne<AttachmentCategory>()
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // NEW: reference to a master attachment (for dedup on postings)
            b.HasIndex(x => x.ReferenceAttachmentId);
            b.HasOne<Attachment>()
                .WithMany()
                .HasForeignKey(x => x.ReferenceAttachmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AttachmentCategory>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.IsSystem).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<BudgetCategory>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<BudgetPurpose>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.SourceType).HasConversion<short>().IsRequired();
            b.Property(x => x.SourceId).IsRequired();
            b.Property(x => x.BudgetCategoryId);
            b.Property(x => x.ValuationType).HasConversion<short>().HasDefaultValue(BudgetValuationType.ExactPostings).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.Name });
            b.HasIndex(x => new { x.OwnerUserId, x.SourceType, x.SourceId });

            b.HasOne<BudgetCategory>()
                .WithMany()
                .HasForeignKey(x => x.BudgetCategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<BudgetRule>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.Interval).HasConversion<short>().IsRequired();
            b.Property(x => x.StartDate).IsRequired();
            b.Property(x => x.EndDate);
            b.Property(x => x.BudgetPurposeId);
            b.Property(x => x.BudgetCategoryId);
            b.Property(x => x.PurposePattern).HasMaxLength(500);
            b.Property(x => x.PurposePatternIsRegex).HasDefaultValue(false).IsRequired();

            b.HasIndex(x => new { x.OwnerUserId, x.BudgetPurposeId });
            b.HasIndex(x => new { x.OwnerUserId, x.BudgetCategoryId });
            b.HasIndex(x => new { x.BudgetPurposeId, x.StartDate });
            b.HasIndex(x => new { x.BudgetCategoryId, x.StartDate });
        });

        modelBuilder.Entity<BudgetOverride>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.PeriodYear).IsRequired();
            b.Property(x => x.PeriodMonth).IsRequired();
            b.HasIndex(x => new { x.OwnerUserId, x.BudgetPurposeId, x.PeriodYear, x.PeriodMonth }).IsUnique();
        });

        // MCP access (datenmodell-erweiterungen.md §3)
        modelBuilder.Entity<McpAccess>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.AccessKeyHint).IsUnique();
            b.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
            b.HasIndex(x => new { x.OwnerUserId, x.Status });
            b.HasIndex(x => x.ExpiresUtc);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.Name).HasMaxLength(100).IsRequired();
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.AccessKeyHint).HasMaxLength(12).IsRequired();
            b.Property(x => x.TokenHash).HasMaxLength(256).IsRequired();
            b.Property(x => x.Level).HasConversion<short>().IsRequired();
            b.Property(x => x.ApprovalMode).HasConversion<short>().IsRequired();
            b.Property(x => x.Status).HasConversion<short>().HasDefaultValue(McpAccessStatus.Active).IsRequired();
            b.Property(x => x.AllowedIpRanges).HasMaxLength(500);
            b.Property(x => x.RevocationReason).HasMaxLength(500);
            b.HasMany(x => x.Scopes)
                .WithOne(x => x.Access)
                .HasForeignKey(x => x.McpAccessId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.ApprovalGrants)
                .WithOne(x => x.Access)
                .HasForeignKey(x => x.McpAccessId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MCP access scopes (datenmodell-erweiterungen.md §4)
        modelBuilder.Entity<McpAccessScope>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.McpAccessId, x.DataType, x.Right });
            b.HasIndex(x => x.OwnerUserId);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.DataType).HasConversion<short>().IsRequired();
            b.Property(x => x.Right).HasConversion<short>().IsRequired();
        });

        // MCP access approval grants (granular mode, approval-konzept.md §3.4):
        // one row per (access, data type, right) pre-approval tuple.
        modelBuilder.Entity<McpAccessApprovalGrant>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.McpAccessId, x.DataType, x.Right }).IsUnique();
            b.HasIndex(x => x.OwnerUserId);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.DataType).HasConversion<short>().IsRequired();
            b.Property(x => x.Right).HasConversion<short>().IsRequired();
        });

        // MCP audit entries (datenmodell-erweiterungen.md §6.1)
        modelBuilder.Entity<McpAuditEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.Utc });
            b.HasIndex(x => x.CorrelationId);
            b.HasIndex(x => x.McpAccessId);
            b.HasIndex(x => new { x.Category, x.EventType });
            b.HasIndex(x => new { x.OwnerUserId, x.SequenceNo }).IsUnique();
            // Global chain (OwnerUserId IS NULL): composite unique indexes do not enforce
            // sequence uniqueness for NULL owners under SQLite — a filtered index closes
            // the gap (F-0302, datenmodell-erweiterungen.md §6.1).
            b.HasIndex(x => x.SequenceNo).IsUnique().HasFilter("[OwnerUserId] IS NULL");
            b.Property(x => x.Utc).IsRequired();
            b.Property(x => x.SequenceNo).IsRequired();
            b.Property(x => x.Category).HasConversion<short>().IsRequired();
            b.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            b.Property(x => x.McpAccessName).HasMaxLength(100);
            b.Property(x => x.ToolName).HasMaxLength(100);
            b.Property(x => x.CatalogVersion).HasMaxLength(40);
            b.Property(x => x.Context).HasMaxLength(40);
            b.Property(x => x.ResultStatus).HasMaxLength(50).IsRequired();
            b.Property(x => x.SourceIp).HasMaxLength(64);
            b.Property(x => x.PrevHash).HasMaxLength(128);
            b.Property(x => x.EntryHash).HasMaxLength(128).IsRequired();
            b.HasMany(x => x.Changes)
                .WithOne(x => x.Entry)
                .HasForeignKey(x => x.EntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MCP audit entry changes (datenmodell-erweiterungen.md §6.2)
        modelBuilder.Entity<McpAuditEntryChange>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.EntryId);
            b.HasIndex(x => new { x.EntityType, x.EntityId });
            b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.Field).HasMaxLength(100).IsRequired();
        });

        // MCP approval requests = persistent execution queue (datenmodell-erweiterungen.md §5).
        // McpAccessId is deliberately a soft reference (no FK constraint): requests stay
        // readable as audit substrate after the access is deleted (approval-konzept.md §6.3).
        modelBuilder.Entity<AiActionRequest>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerUserId, x.IdempotencyKey }).IsUnique();
            b.HasIndex(x => new { x.OwnerUserId, x.Status, x.RequestedUtc });
            b.HasIndex(x => new { x.Status, x.ExpiresUtc });
            b.HasIndex(x => x.CorrelationId);
            b.HasIndex(x => x.McpAccessId);
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.McpAccessId).IsRequired();
            b.Property(x => x.McpAccessName).HasMaxLength(100).IsRequired();
            b.Property(x => x.ToolName).HasMaxLength(100).IsRequired();
            b.Property(x => x.ActionKey).HasMaxLength(60).IsRequired();
            b.Property(x => x.CatalogVersion).HasMaxLength(40).IsRequired();
            b.Property(x => x.ParameterSnapshot).IsRequired();
            b.Property(x => x.ReasonText).HasMaxLength(1000);
            b.Property(x => x.Status).HasConversion<short>().IsRequired();
            // Existing rows predate the field — default keeps them reading as None.
            b.Property(x => x.PreApprovalKind).HasConversion<short>()
                .HasDefaultValue(PreApprovalKind.None).IsRequired();
            b.Property(x => x.RequestedUtc).IsRequired();
            b.Property(x => x.ExpiresUtc).IsRequired();
            b.Property(x => x.DecisionNote).HasMaxLength(500);
            b.Property(x => x.FailureReason).HasMaxLength(100);
            b.Property(x => x.CorrelationId).IsRequired();
            b.Property(x => x.IdempotencyKey).HasMaxLength(200).IsRequired();
            b.Property(x => x.AttemptCount).HasDefaultValue(0).IsRequired();
        });

        // Account reconciliation: installation-wide bootstrap marker.
        // The seeded open marker must never be changed afterwards: EF would emit an UpdateData
        // operation and reset the marker of existing installations, triggering a second run.
        modelBuilder.Entity<AccountReconciliationBootstrap>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasData(new { Id = AccountReconciliationBootstrap.SingletonId, CompletedUtc = (DateTime?)null, RunCount = 0 });
        });

        // Account reconciliation run: exactly one per user, cascade user -> run.
        modelBuilder.Entity<AccountReconciliationRun>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.OwnerUserId).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.Status).HasConversion<short>().IsRequired();
            b.Property(x => x.LastErrorCode).HasMaxLength(100);
            b.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Reconciliation protocol entry: unique per run and account, cascade run -> entry.
        // No foreign key to Accounts: the entry must survive the deletion of the account.
        modelBuilder.Entity<AccountReconciliationEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.RunId, x.AccountId }).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.AccountName).HasMaxLength(150).IsRequired();
            b.Property(x => x.PreviousBalance).HasPrecision(18, 2);
            b.Property(x => x.PreviousBalanceRaw).HasMaxLength(100);
            b.Property(x => x.NewBalance).HasPrecision(18, 2);
            b.Property(x => x.Difference).HasPrecision(18, 2);
            b.Property(x => x.LargestAggregateDifference).HasPrecision(18, 2);
            b.Property(x => x.AppliedBalanceDelta).HasPrecision(18, 2);
            b.Property(x => x.BaselineSource).HasConversion<short>().IsRequired();
            b.Property(x => x.Status).HasConversion<short>().IsRequired();
            b.HasOne<AccountReconciliationRun>()
                .WithMany()
                .HasForeignKey(x => x.RunId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Reconciliation aggregate detail: cascade entry -> detail. The dimension columns are
        // nullable because unreadable values can leave them empty; the unique index therefore
        // cannot deduplicate unreadable rows in SQLite, which is accepted (writes are atomic per account).
        modelBuilder.Entity<AccountReconciliationAggregateEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.EntryId, x.DateKind, x.Period, x.PeriodStart }).IsUnique();
            b.Property(x => x.OwnerUserId).IsRequired();
            b.Property(x => x.Kind).HasConversion<short>().IsRequired();
            b.Property(x => x.RawValue).HasMaxLength(100);
            b.Property(x => x.PreviousAmount).HasPrecision(18, 2);
            b.Property(x => x.NewAmount).HasPrecision(18, 2);
            b.Property(x => x.Difference).HasPrecision(18, 2);
            b.HasOne<AccountReconciliationEntry>()
                .WithMany()
                .HasForeignKey(x => x.EntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
    /// <summary>
    /// Configure warnings and other runtime options for the DbContext.
    /// </summary>
    /// <param name="optionsBuilder">The options builder to configure. Must not be <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="optionsBuilder"/> is <c>null</c>.</exception>
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.ConfigureWarnings(w => w.Ignore(RelationalEventId.NonTransactionalMigrationOperationWarning));
    }

    /// <summary>
    /// Clears all user-specific data from the database. This operation is destructive and should be used with care.
    /// The method reports progress via the provided callback.
    /// </summary>
    /// <param name="userId">The user identifier whose data should be removed.</param>
    /// <param name="progressCallback">Callback invoked after each sub-step with (step, total).</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the clear operation has finished.</returns>
    internal async Task ClearUserDataAsync(Guid userId, Action<int, int> progressCallback, CancellationToken ct)
    {
        var total = 29;
        var count = 0;

        // Notifications
        await Notifications
            .Where(n => n.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // MCP state (accesses, scopes, audit entries/changes, ai action requests) is
        // intentionally NOT cleared: it is operational/installation state — credentials,
        // the approval queue and the revision-safe audit chain — not user finance data.
        // Deleting it during a restore would invalidate live PATs and the very request
        // executing the restore.

        // The account reconciliation protocol (runs, entries, aggregate details) is
        // intentionally NOT cleared either: it is the tamper-proof evidence of the one-time
        // correction of balances and aggregates. A restore must neither destroy this evidence
        // nor trigger a second reconciliation run (precedent: PortfolioKpiConfigurations).
        // The import replaces or keeps the protocol as a dedicated late step instead.

        // AliasNames (vor Contacts zur Sicherheit – alternativ würde FK-Cascade greifen)
        await AliasNames
            .Where(a => Contacts.Any(c => c.OwnerUserId == userId && c.Id == a.ContactId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // AccountShares (User direkt oder Accounts des Users)
        await AccountShares
            .Where(s => s.UserId == userId || Accounts.Any(a => a.OwnerUserId == userId && a.Id == s.AccountId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Suppressed report expectations (before favorites; FK cascade would also catch them)
        await ReportSuppressedExpectations
            .Where(r => r.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Report favorites
        await ReportFavorites
            .Where(r => r.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Home Kpi
        await HomeKpis
            .Where(h => h.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Posting aggregates (per dimension)
        await PostingAggregates
            .Where(p => p.AccountId != null && Accounts.Any(a => a.OwnerUserId == userId && a.Id == p.AccountId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await PostingAggregates
            .Where(p => p.ContactId != null && Contacts.Any(c => c.OwnerUserId == userId && c.Id == p.ContactId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await PostingAggregates
            .Where(p => p.SecurityId != null && Securities.Any(s => s.OwnerUserId == userId && s.Id == p.SecurityId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await PostingAggregates
            .Where(p => p.SavingsPlanId != null && SavingsPlans.Any(s => s.OwnerUserId == userId && s.Id == p.SavingsPlanId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Postings (per dimension)
        await Postings
            .Where(p => p.AccountId != null && Accounts.Any(a => a.OwnerUserId == userId && a.Id == p.AccountId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await Postings
            .Where(p => p.ContactId != null && Contacts.Any(c => c.OwnerUserId == userId && c.Id == p.ContactId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await Postings
            .Where(p => p.SavingsPlanId != null && SavingsPlans.Any(s => s.OwnerUserId == userId && s.Id == p.SavingsPlanId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
        await Postings
            .Where(p => p.SecurityId != null && Securities.Any(s => s.OwnerUserId == userId && s.Id == p.SecurityId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Security prices
        await SecurityPrices
            .Where(p => Securities.Any(s => s.OwnerUserId == userId && s.Id == p.SecurityId))
            .ExecuteDeleteAsync(ct);

        // User-owned manual FX rates (independent of securities and separate from the global reference pool)
        await ManualCurrencyExchangeRates
            .Where(r => r.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Statement drafts
        await StatementDraftEntries
            .Where(e => StatementDrafts.Any(d => d.Id == e.DraftId && d.OwnerUserId == userId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        await StatementDrafts
            .Where(d => d.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        await StatementEntries
            .Where(e => StatementImports
                .Any(i => Accounts.Any(a => a.OwnerUserId == userId && a.Id == i.AccountId) && e.StatementImportId == i.Id))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        await StatementImports
            .Where(i => Accounts.Any(a => a.OwnerUserId == userId && a.Id == i.AccountId))
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Accounts
        await Accounts
            .Where(a => a.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Contacts (ohne Self)
        await Contacts
            .Where(c => c.OwnerUserId == userId && c.Type != ContactType.Self)
            .ExecuteDeleteAsync(ct);
        Contacts.RemoveRange(Contacts.Where(c => c.OwnerUserId == userId && c.Type == ContactType.Self).Skip(1));
        await SaveChangesAsync(ct);
        progressCallback(++count, total);

        // Savings plans
        await SavingsPlans
            .Where(s => s.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Securities (SecurityPrices werden per FK-Cascade entfernt)
        await Securities
            .Where(s => s.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Attachments
        await Attachments
            .Where(a => a.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // ContactCategories
        await ContactCategories
            .Where(c => c.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // AttachmentCategories
        await AttachmentCategories
            .Where(a => a.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Savings plans categories
        await SavingsPlanCategories
            .Where(c => c.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // SecurityCategories
        await SecurityCategories
            .Where(c => c.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);

        // Budgets
        var budgetPurposes = await BudgetPurposes.Where(x => x.OwnerUserId == userId).ToListAsync(ct);
        var budgetPurposeIds = budgetPurposes.Select(x => x.Id).ToList();

        var budgetRules = await BudgetRules
            .Where(x => x.OwnerUserId == userId)
            .ToListAsync(ct);
        var budgetOverrides = await BudgetOverrides.Where(x => x.OwnerUserId == userId && budgetPurposeIds.Contains(x.BudgetPurposeId)).ToListAsync(ct);

        BudgetOverrides.RemoveRange(budgetOverrides);
        await SaveChangesAsync(ct);

        BudgetRules.RemoveRange(budgetRules);
        await SaveChangesAsync(ct);

        BudgetPurposes.RemoveRange(budgetPurposes);
        await SaveChangesAsync(ct);

        // Budget categories (delete last because purposes reference them)
        await BudgetCategories
            .Where(c => c.OwnerUserId == userId)
            .ExecuteDeleteAsync(ct);
        progressCallback(++count, total);
    }

}
