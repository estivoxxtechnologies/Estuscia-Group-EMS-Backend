using Estuscia.Application.Common.Interfaces;
using Estuscia.Domain.Common;
using Estuscia.Domain.Entities;
using Estuscia.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;


namespace Estuscia.Infrastructure.Persistence;

public class AppDbContext : DbContext, IAppDbContext
{
    private readonly ICurrentTenantService _tenantService;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        ICurrentTenantService tenantService)
        : base(options)
    {
        _tenantService = tenantService;
    }

    // ============================================================
    // TENANT / USER
    // ============================================================

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantBranch> TenantBranches => Set<TenantBranch>();
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<EmployeeSalaryHistory> EmployeeSalaryHistories =>
    Set<EmployeeSalaryHistory>();
    public DbSet<PayrollCycle> PayrollCycles =>
    Set<PayrollCycle>();

    public DbSet<PayrollRecord> PayrollRecords =>
        Set<PayrollRecord>();

    public DbSet<PayrollAdjustment> PayrollAdjustments =>
        Set<PayrollAdjustment>();

    public DbSet<TenantCompanyProfile> TenantCompanyProfiles => 
        Set<TenantCompanyProfile>();

    public DbSet<DatabaseBackupHistory> DatabaseBackupHistories =>
    Set<DatabaseBackupHistory>();

    // ============================================================
    // PERMISSIONS
    // ============================================================

    public DbSet<Module> Modules => Set<Module>();
    public DbSet<RoleModulePermission> RoleModulePermissions =>
        Set<RoleModulePermission>();
    public DbSet<UserModulePermission> UserModulePermissions =>
        Set<UserModulePermission>();

    // ============================================================
    // EMS MODULES
    // ============================================================

    public DbSet<DailyWorkLog> DailyWorkLogs => Set<DailyWorkLog>();
    public DbSet<CustomerReceipt> CustomerReceipts =>
        Set<CustomerReceipt>();
    public DbSet<AttendanceRecord> AttendanceRecords =>
        Set<AttendanceRecord>();
    public DbSet<MonthlyAttendanceReport> MonthlyAttendanceReports =>
    Set<MonthlyAttendanceReport>();
    public DbSet<MonthlyAttendanceSummary> MonthlyAttendanceSummaries =>
        Set<MonthlyAttendanceSummary>();
    public DbSet<CompanyHoliday> CompanyHolidays =>
    Set<CompanyHoliday>();
    public DbSet<BranchWorkingDay> BranchWorkingDays =>
    Set<BranchWorkingDay>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<InvestmentSlab> InvestmentSlabs =>
        Set<InvestmentSlab>();
    public DbSet<KnowledgeVideo> KnowledgeVideos =>
        Set<KnowledgeVideo>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<TenantPayment> TenantPayments { get; set; }
    public DbSet<SalesLead> SalesLeads => Set<SalesLead>();
    public DbSet<SalesLeadAssignment> SalesLeadAssignments =>
        Set<SalesLeadAssignment>();
    public DbSet<DeveloperWork> DeveloperWorks =>
    Set<DeveloperWork>();
    public DbSet<UserDetails> UserDetails => Set<UserDetails>();
    public DbSet<UserDocument> UserDocuments => Set<UserDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ========================================================
        // TENANT
        // ========================================================

        modelBuilder.Entity<Tenant>()
            .HasIndex(e => e.Code)
            .IsUnique();

        // ========================================================
        // TENANT BRANCH
        // ========================================================

        modelBuilder.Entity<TenantBranch>()
            .HasKey(e => e.Id);

        modelBuilder.Entity<TenantBranch>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.BranchName
            })
            .IsUnique();

        modelBuilder.Entity<TenantBranch>()
            .HasAlternateKey(e => new
            {
                e.TenantId,
                e.Id
            });

        modelBuilder.Entity<TenantBranch>()
            .HasOne(e => e.Tenant)
            .WithMany(e => e.Branches)
            .HasForeignKey(e => e.TenantId)
            .OnDelete(DeleteBehavior.Cascade);

        // Customer Receipt -> Currency
        modelBuilder.Entity<CustomerReceipt>()
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Investment Slab -> Currency
        modelBuilder.Entity<InvestmentSlab>()
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Tenant Payment -> Currency
        modelBuilder.Entity<TenantPayment>()
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Tenant>()
            .Property(e => e.StandardWorkingHours)
            .HasPrecision(5, 2);

        modelBuilder.Entity<TenantBranch>()
            .Property(e => e.StandardWorkingHours)
            .HasPrecision(5, 2);

        // ========================================================
        // APPLICATION USER
        // ========================================================

        modelBuilder.Entity<ApplicationUser>()
    .HasIndex(e => new
    {
        e.TenantId,
        e.Email
    })
    .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
    .HasIndex(e => new
    {
        e.TenantId,
        e.EmployeeCode
    })
    .IsUnique();

        modelBuilder.Entity<ApplicationUser>()
    .HasOne(e => e.Tenant)
    .WithMany(e => e.Users)
    .HasForeignKey(e => e.TenantId)
    .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(e => e.Branch)
            .WithMany()
            .HasForeignKey(e => new
            {
                e.TenantId,
                e.BranchId
            })
            .HasPrincipalKey(e => new
            {
                e.TenantId,
                e.Id
            })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(e => e.Role)
            .WithMany(e => e.Users)
            .HasForeignKey(e => e.RoleNumber)
            .HasPrincipalKey(e => e.RoleNumber)
            .OnDelete(DeleteBehavior.Restrict);

        // ========================================================
        // USER DETAILS
        // ========================================================

        modelBuilder.Entity<UserDetails>(entity =>
        {
            entity.ToTable("UserDetails");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.UserId)
                .IsUnique();

            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(20);

            entity.Property(e => e.OfficialNumber)
                .HasMaxLength(20);

            entity.Property(e => e.AddressLine1)
                .HasMaxLength(250);

            entity.Property(e => e.AddressLine2)
                .HasMaxLength(250);

            entity.Property(e => e.City)
                .HasMaxLength(100);

            entity.Property(e => e.State)
                .HasMaxLength(100);

            entity.Property(e => e.PostalCode)
                .HasMaxLength(20);

            entity.Property(e => e.Country)
                .HasMaxLength(100);

            entity.Property(e => e.EmergencyContactName)
                .HasMaxLength(150);

            entity.Property(e => e.EmergencyContactNumber)
                .HasMaxLength(20);

            entity.Property(e => e.BankName)
                .HasMaxLength(150);

            entity.Property(e => e.AccountHolderName)
                .HasMaxLength(150);

            entity.Property(e => e.AccountNumber)
                .HasMaxLength(1000);

            entity.Property(e => e.IFSCCode)
                .HasMaxLength(20);

            entity.Property(e => e.BankBranchName)
                .HasMaxLength(150);

            entity.Property(e => e.Notes)
                .HasMaxLength(1000);

            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<UserDetails>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId
            });
        });

        modelBuilder.Entity<UserDetails>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);


        // ========================================================
        // USER DOCUMENTS
        // ========================================================

        modelBuilder.Entity<UserDocument>(entity =>
        {
            entity.ToTable("UserDocuments", table =>
            {
                table.HasCheckConstraint(
                    "CK_UserDocuments_FileSize",
                    "[FileSizeBytes] > 0");

                table.HasCheckConstraint(
                    "CK_UserDocuments_VerificationStatus",
                    "[VerificationStatus] IN ('Pending', 'Verified', 'Rejected')");
            });

            entity.HasKey(e => e.Id);

            entity.Property(e => e.DocumentType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.OriginalFileName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(e => e.ContentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.StorageProvider)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(e => e.StorageKey)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(e => e.VerificationStatus)
                .HasMaxLength(30)
                .IsRequired()
                .HasDefaultValue("Pending");

            entity.Property(e => e.RejectionReason)
                .HasMaxLength(500);

            entity.Property(e => e.FileSizeBytes)
                .IsRequired();

            entity.Property(e => e.UploadedAtUtc)
                .IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.VerifiedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.UserId);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.UserId,
                e.DocumentType
            });
        });

        modelBuilder.Entity<UserDocument>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);



        // ========================================================
        // EMPLOYEE SALARY HISTORY
        // ========================================================

        modelBuilder.Entity<EmployeeSalaryHistory>(entity =>
        {
            entity.ToTable("EmployeeSalaryHistories");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.PreviousSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.NewSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.Reason)
                .HasMaxLength(1000);

            entity.Property(e => e.RejectionReason)
                .HasMaxLength(1000);

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.RejectedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TenantBranch>()
                .WithMany()
                .HasForeignKey(e => new
                {
                    e.TenantId,
                    e.BranchId
                })
                .HasPrincipalKey(e => new
                {
                    e.TenantId,
                    e.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.UserId,
                e.CreatedAtUtc
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Status
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.Status
            });
        });

        //==================================================
        //PAYROLL

        modelBuilder.Entity<PayrollCycle>(entity =>
        {
            entity.ToTable("PayrollCycles");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.MonthYear)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.TotalBasicSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.TotalBonus)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.TotalDeduction)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.TotalNetSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.RejectionReason)
                .HasMaxLength(1000);

            // Tenant
            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // HR submitter
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Company Admin approver
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Rejector
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.RejectedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment user
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.PaidByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Year,
                e.Month
            })
            .IsUnique();

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Status
            });
        });

        //PAYROLL RECORD

        modelBuilder.Entity<PayrollRecord>(entity =>
        {
            entity.ToTable("PayrollRecords");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.BasicSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.TotalBonus)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.TotalDeduction)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.NetSalary)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            // Tenant
            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Employee
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payroll cycle
            entity.HasOne(e => e.PayrollCycle)
                .WithMany(e => e.PayrollRecords)
                .HasForeignKey(e => e.PayrollCycleId)
                .OnDelete(DeleteBehavior.Cascade);

            // HR submitter
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Company Admin approver
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payment user
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.PaidByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.PayrollCycleId,
                e.UserId
            })
            .IsUnique();

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.UserId
            });
        });

        // PAYROLL ADJUSTMENT

        modelBuilder.Entity<PayrollAdjustment>(entity =>
        {
            entity.ToTable("PayrollAdjustments");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Type)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(e => e.Reason)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(e => e.RejectionReason)
                .HasMaxLength(1000);

            // Tenant
            entity.HasOne<Tenant>()
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Employee
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Payroll cycle
            entity.HasOne(e => e.PayrollCycle)
                .WithMany()
                .HasForeignKey(e => e.PayrollCycleId)
                .OnDelete(DeleteBehavior.Cascade);

            // Approver
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Rejector
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.RejectedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.PayrollCycleId,
                e.UserId
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Status
            });
        });

        // ========================================================
        // ROLE
        //
        // GLOBAL STATIC MASTER DATA
        //
        // Roles are NOT tenant-specific.
        // They are seeded through EF Core migrations.
        //
        // ========================================================

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.RoleNumber)
                .IsRequired();

            entity.Property(e => e.RoleName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(e => e.DisplayName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(e => e.IsActive)
                .IsRequired();

            entity.HasIndex(e => e.RoleNumber)
                .IsUnique();

            entity.HasIndex(e => e.RoleName)
                .IsUnique();
        });

        //TENANT PAYMENT
        modelBuilder.Entity<TenantPayment>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Amount)
                .HasPrecision(18, 2);

            entity.Property(x => x.PaymentMode)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(x => x.PaymentStatus)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(x => x.RegistrationStatus)
                .IsRequired();

            entity.Property(x => x.TotalBranches)
                .IsRequired();

            entity.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            /*
             * Used when finding payment history/current coverage.
             */
            entity.HasIndex(x => x.TenantId);

            entity.HasIndex(x => new
            {
                x.TenantId,
                x.ValidFromUtc,
                x.ValidUntilUtc
            })
            .IsUnique();

            entity.HasIndex(x => new
            {
                x.TenantId,
                x.PaymentStatus
            });

            entity.HasIndex(x => new
            {
                x.TenantId,
                x.ValidUntilUtc
            });
        });

        //====================
        //Currency
        //====================

        modelBuilder.Entity<Currency>(entity =>
        {
            entity.ToTable("Currencies");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Code)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Symbol)
                .HasMaxLength(10)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.HasIndex(x => x.Code)
                .IsUnique();
        });

        // ========================================================
        // CURRENCY RELATIONSHIPS
        // ========================================================

        // Tenant -> Default Currency
        modelBuilder.Entity<Tenant>()
            .HasOne(x => x.DefaultCurrency)
            .WithMany(x => x.Tenants)
            .HasForeignKey(x => x.DefaultCurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Branch -> Currency
        modelBuilder.Entity<TenantBranch>()
            .HasOne(x => x.Currency)
            .WithMany(x => x.Branches)
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict);

        // ========================================================
        // STATIC CURRENCY DATA
        // ========================================================

        var currencyCreatedAt = new DateTime(
            2026,
            1,
            1,
            0,
            0,
            0,
            DateTimeKind.Utc);

        modelBuilder.Entity<Currency>().HasData(
            new Currency
            {
                Id = 1,
                Code = "USD",
                Name = "US Dollar",
                Symbol = "$",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            },
            new Currency
            {
                Id = 2,
                Code = "INR",
                Name = "Indian Rupee",
                Symbol = "₹",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            },
            new Currency
            {
                Id = 3,
                Code = "AED",
                Name = "United Arab Emirates Dirham",
                Symbol = "د.إ",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            },
            new Currency
            {
                Id = 4,
                Code = "EUR",
                Name = "Euro",
                Symbol = "€",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            },
            new Currency
            {
                Id = 5,
                Code = "GBP",
                Name = "British Pound",
                Symbol = "£",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            },
            new Currency
            {
                Id = 6,
                Code = "SAR",
                Name = "Saudi Riyal",
                Symbol = "﷼",
                IsActive = true,
                CreatedAtUtc = currencyCreatedAt
            }
        );

        // ========================================================
        // STATIC ROLE DATA
        //
        // These records are managed by EF Core migrations.
        // Role IDs are fixed integer values and must not change.
        //
        // RoleNumber is the stable business role identifier.
        // Id is the database primary key.
        //
        // ========================================================

        var roleCreatedAt = new DateTime(
            2026,
            1,
            1,
            0,
            0,
            0,
            DateTimeKind.Utc);

        modelBuilder.Entity<Role>().HasData(
            new Role
            {
                Id = 1,
                RoleNumber = 1,
                RoleName = "super_admin",
                DisplayName = "Super Admin",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 2,
                RoleNumber = 2,
                RoleName = "company_admin",
                DisplayName = "Company Admin",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 3,
                RoleNumber = 3,
                RoleName = "hr_ops",
                DisplayName = "HR Operations",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 4,
                RoleNumber = 4,
                RoleName = "branch_manager",
                DisplayName = "Branch Manager",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 5,
                RoleNumber = 5,
                RoleName = "sales_staff",
                DisplayName = "Sales Staff",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 6,
                RoleNumber = 6,
                RoleName = "developer",
                DisplayName = "Developer",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 7,
                RoleNumber = 7,
                RoleName = "support_staff",
                DisplayName = "Support Staff",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            },

            new Role
            {
                Id = 8,
                RoleNumber = 8,
                RoleName = "knowledge_trainer",
                DisplayName = "Knowledge Trainer",
                IsActive = true,
                CreatedAtUtc = roleCreatedAt
            }
        );

        // ========================================================
        // MODULE
        // ========================================================

        modelBuilder.Entity<Module>()
            .HasIndex(e => e.Code)
            .IsUnique();


        // ========================================================
        // ROLE MODULE PERMISSION
        //
        // Defines DEFAULT permissions for a role.
        //
        // Example:
        //
        // RoleNumber 5 = sales_staff
        //
        // Sales       -> View/Create/Edit
        // Attendance  -> View/Create
        // Investment  -> No Access
        //
        // ========================================================

        modelBuilder.Entity<RoleModulePermission>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.RoleNumber,
                e.ModuleId
            })
            .IsUnique();

        modelBuilder.Entity<RoleModulePermission>()
            .HasOne(e => e.Role)
            .WithMany()
            .HasForeignKey(e => e.RoleNumber)
            .HasPrincipalKey(e => e.RoleNumber)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RoleModulePermission>()
            .HasOne(e => e.Module)
            .WithMany()
            .HasForeignKey(e => e.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);


        // ========================================================
        // USER MODULE PERMISSION
        //
        // Defines USER-SPECIFIC OVERRIDES.
        //
        // null  = use role default
        // true  = explicitly allow
        // false = explicitly deny
        //
        // ========================================================

        modelBuilder.Entity<UserModulePermission>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.UserId,
                e.ModuleId
            })
            .IsUnique();

        modelBuilder.Entity<UserModulePermission>()
            .HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserModulePermission>()
            .HasOne(e => e.Module)
            .WithMany()
            .HasForeignKey(e => e.ModuleId)
            .OnDelete(DeleteBehavior.Cascade);


        // ========================================================
        // DAILY WORK LOG
        // ========================================================

        // General query/index support
        modelBuilder.Entity<DailyWorkLog>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.WorkDate
            });

        // One daily report per user + work type + date
        modelBuilder.Entity<DailyWorkLog>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.UserId,
                e.WorkDate,
                e.WorkType
            })
            .IsUnique();

        modelBuilder.Entity<DailyWorkLog>()
            .HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DailyWorkLog>()
            .HasOne(e => e.Branch)
            .WithMany()
            .HasForeignKey(e => new
            {
                e.TenantId,
                e.BranchId
            })
            .HasPrincipalKey(e => new
            {
                e.TenantId,
                e.Id
            })
            .OnDelete(DeleteBehavior.Restrict);


        // ========================================================
        // SALES LEADS
        // ========================================================

        modelBuilder.Entity<SalesLead>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.CustomerName)
                .HasMaxLength(200);

            entity.Property(x => x.IsActive)
                .IsRequired();

            // Tenant + phone number lookup
            entity.HasIndex(x => new
            {
                x.TenantId,
                x.PhoneNumber
            });

            entity.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        // ========================================================
        // SALES LEAD ASSIGNMENTS
        // ========================================================

        modelBuilder.Entity<SalesLeadAssignment>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Outcome)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(x => x.Notes)
                .HasMaxLength(1000);

            entity.Property(x => x.AssignedAtUtc)
                .IsRequired();

            // Fast lookup for employee's leads/outcomes
            entity.HasIndex(x => new
            {
                x.TenantId,
                x.AssignedToUserId,
                x.Outcome
            });

            // Fast branch/team/date lookup
            entity.HasIndex(x => new
            {
                x.TenantId,
                x.BranchId,
                x.AssignedToUserId,
                x.AssignedAtUtc
            });

            entity.HasOne(x => x.SalesLead)
                .WithMany(x => x.Assignments)
                .HasForeignKey(x => x.SalesLeadId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.AssignedToUser)
                .WithMany()
                .HasForeignKey(x => x.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.AssignedByUser)
                .WithMany()
                .HasForeignKey(x => x.AssignedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Tenant)
                .WithMany()
                .HasForeignKey(x => x.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ============================================================
        // DEVELOPER WORK
        // ============================================================

        modelBuilder.Entity<DeveloperWork>()
     .HasQueryFilter(e =>
         _tenantService.IsSuperAdmin ||
         e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<DeveloperWork>()
            .Property(x => x.Status)
            .HasConversion<int>();

        modelBuilder.Entity<DeveloperWork>()
            .Property(x => x.Priority)
            .HasConversion<int>();

        modelBuilder.Entity<DeveloperWork>()
            .Property(x => x.WorkType)
            .HasConversion<int>();


        // ------------------------------------------------------------
        // Tenant relationship
        // ------------------------------------------------------------

        modelBuilder.Entity<DeveloperWork>()
            .HasOne(x => x.Tenant)
            .WithMany()
            .HasForeignKey(x => x.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // ------------------------------------------------------------
        // Branch relationship
        // ------------------------------------------------------------

        modelBuilder.Entity<DeveloperWork>()
            .HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        // ------------------------------------------------------------
        // Assigned To
        // ------------------------------------------------------------

        modelBuilder.Entity<DeveloperWork>()
            .HasOne(x => x.AssignedToUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ------------------------------------------------------------
        // Assigned By
        // ------------------------------------------------------------

        modelBuilder.Entity<DeveloperWork>()
            .HasOne(x => x.AssignedByUser)
            .WithMany()
            .HasForeignKey(x => x.AssignedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // ------------------------------------------------------------
        // Indexes
        // ------------------------------------------------------------

        modelBuilder.Entity<DeveloperWork>()
            .HasIndex(x => new
            {
                x.TenantId,
                x.AssignedToUserId,
                x.Status
            });

        modelBuilder.Entity<DeveloperWork>()
            .HasIndex(x => new
            {
                x.TenantId,
                x.BranchId,
                x.Status
            });

        modelBuilder.Entity<DeveloperWork>()
            .HasIndex(x => new
            {
                x.TenantId,
                x.AssignedToUserId,
                x.DueDateUtc
            });


        // ========================================================
        // CUSTOMER RECEIPT
        // ========================================================

        modelBuilder.Entity<CustomerReceipt>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.ReceiptNumber
            })
            .IsUnique();

        modelBuilder.Entity<CustomerReceipt>()
            .HasOne(e => e.IssuedByStaff)
            .WithMany()
            .HasForeignKey(e => e.IssuedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomerReceipt>()
            .HasOne(e => e.Branch)
            .WithMany()
            .HasForeignKey(e => new
            {
                e.TenantId,
                e.BranchId
            })
            .HasPrincipalKey(e => new
            {
                e.TenantId,
                e.Id
            })
            .OnDelete(DeleteBehavior.Restrict);


        // ========================================================
        // ATTENDANCE
        // ========================================================

        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(e => e.Branch)
            .WithMany()
            .HasForeignKey(e => new
            {
                e.TenantId,
                e.BranchId
            })
            .HasPrincipalKey(e => new
            {
                e.TenantId,
                e.Id
            })
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AttendanceRecord>()
            .HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.UserId,
                e.Date
            });


        // ========================================================
        // DATABASE BACKUP HISTORY
        // GLOBAL SYSTEM-LEVEL DATA
        // NOT TENANT-SCOPED
        // ========================================================

        modelBuilder.Entity<DatabaseBackupHistory>(entity =>
        {
            entity.ToTable("DatabaseBackupHistories");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.DatabaseName)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(x => x.FileName)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.S3ObjectKey)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.ProgressPercent)
                .IsRequired();

            entity.Property(x => x.StartedAtUtc)
                .IsRequired();

            entity.Property(x => x.IsFileAvailable)
                .HasDefaultValue(false);

            entity.HasIndex(x => x.StartedAtUtc);

            entity.HasIndex(x => x.Status);

            entity.HasIndex(x => x.RdsTaskId);
        });


        // ========================================================
        // MONTHLY ATTENDANCE REPORT
        // ========================================================

        modelBuilder.Entity<MonthlyAttendanceReport>(entity =>
        {
            entity.ToTable("MonthlyAttendanceReports");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.ReturnReason)
                .HasMaxLength(2000);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.Year,
                e.Month
            })
            .IsUnique();

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Status,
                e.Year,
                e.Month
            });

            entity.HasOne(e => e.Branch)
                .WithMany()
                .HasForeignKey(e => new
                {
                    e.TenantId,
                    e.BranchId
                })
                .HasPrincipalKey(e => new
                {
                    e.TenantId,
                    e.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ApprovedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(e => e.ReturnedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(e => e.Employees)
                .WithOne(e => e.Report)
                .HasForeignKey(e => e.ReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<CompanyHoliday>(entity =>
        {
            entity.ToTable("CompanyHolidays");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(1000);

            entity.Property(x => x.BranchId)
                .IsRequired(false);

            // Keep the existing index.
            entity.HasIndex(x => new
            {
                x.TenantId,
                x.BranchId,
                x.Date
            }).IsUnique();

            // BranchId = null means the holiday applies to all branches.
            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.TenantId,
                    x.BranchId
                })
                .HasPrincipalKey(x => new
                {
                    x.TenantId,
                    x.Id
                })
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanyHoliday>()
            .HasQueryFilter(x =>
                _tenantService.IsSuperAdmin ||
                x.TenantId == _tenantService.TenantId);


        // ========================================================
        // MONTHLY ATTENDANCE EMPLOYEE SNAPSHOTS
        // ========================================================

        modelBuilder.Entity<MonthlyAttendanceSummary>(entity =>
        {
            entity.ToTable("MonthlyAttendanceSummaries");

            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.ReportId,
                e.UserId
            })
            .IsUnique();

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.UserId
            });

            entity.Property(e => e.PresentDays)
                .HasPrecision(10, 2);

            entity.Property(e => e.ApprovedLeaveDays)
                .HasPrecision(10, 2);

            entity.Property(e => e.HalfDays)
                .HasPrecision(10, 2);

            entity.Property(e => e.AbsentDays)
                .HasPrecision(10, 2);

            entity.Property(e => e.TotalWorkedHours)
                .HasPrecision(10, 2);

            entity.Property(e => e.RequiredWorkingHours)
                .HasPrecision(10, 2);

            entity.Property(e => e.TotalShortageHours)
                .HasPrecision(10, 2);
            entity.Property(x => x.HrReviewNotes)
                .HasMaxLength(2000);


            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Branch)
                .WithMany()
                .HasForeignKey(e => new
                {
                    e.TenantId,
                    e.BranchId
                })
                .HasPrincipalKey(e => new
                {
                    e.TenantId,
                    e.Id
                })
                .OnDelete(DeleteBehavior.Restrict);
        });


        modelBuilder.Entity<BranchWorkingDay>(entity =>
        {
            entity.ToTable("BranchWorkingDays");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => new
            {
                x.TenantId,
                x.BranchId,
                x.DayOfWeek
            }).IsUnique();

            entity.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.TenantId,
                    x.BranchId
                })
                .HasPrincipalKey(x => new
                {
                    x.TenantId,
                    x.Id
                })
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BranchWorkingDay>()
            .HasQueryFilter(x =>
                _tenantService.IsSuperAdmin ||
                x.TenantId == _tenantService.TenantId);


        // ========================================================
        // LEAVE REQUEST
        // ========================================================

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequests");

            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                .ValueGeneratedOnAdd();

            // ----------------------------------------------------
            // ENUMS
            // ----------------------------------------------------

            entity.Property(e => e.LeaveType)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            // ----------------------------------------------------
            // DATES
            // ----------------------------------------------------

            entity.Property(e => e.StartDate)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(e => e.EndDate)
                .HasColumnType("date")
                .IsRequired();

            // ----------------------------------------------------
            // REQUESTED DAYS
            // ----------------------------------------------------

            entity.Property(e => e.RequestedDays)
                .HasPrecision(10, 2)
                .IsRequired();

            // ----------------------------------------------------
            // REASON
            // ----------------------------------------------------

            entity.Property(e => e.Reason)
                .HasMaxLength(2000)
                .IsRequired();

            // ----------------------------------------------------
            // MEDICAL CERTIFICATE
            // ----------------------------------------------------

            entity.Property(e => e.MedicalCertificateFileUrl)
                .HasMaxLength(1000);

            entity.Property(e => e.MedicalCertificateFileName)
                .HasMaxLength(255);

            // ----------------------------------------------------
            // HR REVIEW
            // ----------------------------------------------------

            entity.Property(e => e.ReviewReason)
                .HasMaxLength(2000);

            // ----------------------------------------------------
            // AUDIT
            // ----------------------------------------------------

            entity.Property(e => e.CreatedAtUtc)
                .IsRequired();

            // ----------------------------------------------------
            // TENANT
            // ----------------------------------------------------

            entity.HasOne(e => e.Tenant)
                .WithMany()
                .HasForeignKey(e => e.TenantId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----------------------------------------------------
            // BRANCH
            //
            // TenantId + BranchId
            // -> TenantBranches(TenantId + Id)
            // ----------------------------------------------------

            entity.HasOne(e => e.Branch)
                .WithMany()
                .HasForeignKey(e => new
                {
                    e.TenantId,
                    e.BranchId
                })
                .HasPrincipalKey(e => new
                {
                    e.TenantId,
                    e.Id
                })
                .OnDelete(DeleteBehavior.Restrict);

            // ----------------------------------------------------
            // EMPLOYEE
            // ----------------------------------------------------

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----------------------------------------------------
            // HR REVIEWED BY
            // ----------------------------------------------------

            entity.HasOne(e => e.ReviewedByUser)
                .WithMany()
                .HasForeignKey(e => e.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----------------------------------------------------
            // CREATED BY
            // ----------------------------------------------------

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ----------------------------------------------------
            // INDEXES
            // ----------------------------------------------------

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.UserId,
                e.StartDate,
                e.EndDate
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.Status
            });

            entity.HasIndex(e => new
            {
                e.TenantId,
                e.BranchId,
                e.Status
            });
        });


        modelBuilder.Entity<TenantCompanyProfile>(entity =>
        {
            entity.ToTable("TenantCompanyProfiles");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.TenantId)
                .IsUnique();

            entity.Property(x => x.LegalName)
                .HasMaxLength(250);

            entity.Property(x => x.DisplayName)
                .HasMaxLength(250);

            entity.Property(x => x.LogoUrl)
                .HasMaxLength(1000);

            entity.Property(x => x.LogoFileName)
                .HasMaxLength(250);

            entity.Property(x => x.LogoContentType)
                .HasMaxLength(100);

            entity.Property(x => x.AddressLine1)
                .HasMaxLength(300);

            entity.Property(x => x.AddressLine2)
                .HasMaxLength(300);

            entity.Property(x => x.City)
                .HasMaxLength(150);

            entity.Property(x => x.State)
                .HasMaxLength(150);

            entity.Property(x => x.PostalCode)
                .HasMaxLength(50);

            entity.Property(x => x.Country)
                .HasMaxLength(150);

            entity.Property(x => x.Phone)
                .HasMaxLength(100);

            entity.Property(x => x.Email)
                .HasMaxLength(250);

            entity.Property(x => x.Website)
                .HasMaxLength(500);

            entity.Property(x => x.TaxRegistrationNumber)
                .HasMaxLength(150);

            entity.Property(x => x.CompanyRegistrationNumber)
                .HasMaxLength(150);

            entity.Property(x => x.PayslipFooterText)
                .HasMaxLength(1000);

            entity.HasOne(x => x.Tenant)
                .WithOne()
                .HasForeignKey<TenantCompanyProfile>(x => x.TenantId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        // ========================================================
        // MULTI-TENANT QUERY FILTERS
        // ========================================================

        modelBuilder.Entity<TenantBranch>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<ApplicationUser>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<RoleModulePermission>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);


        modelBuilder.Entity<UserModulePermission>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<DailyWorkLog>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<CustomerReceipt>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<AttendanceRecord>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<LeaveRequest>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<InvestmentSlab>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<KnowledgeVideo>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<AuditLog>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        // NEW
        modelBuilder.Entity<SalesLead>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<SalesLeadAssignment>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        // ========================================================
        // DECIMAL PRECISION
        // ========================================================

        modelBuilder.Entity<ApplicationUser>()
            .Property(e => e.SalaryBase)
            .HasPrecision(18, 2);

        modelBuilder.Entity<DailyWorkLog>()
            .Property(e => e.HoursSpent)
            .HasPrecision(10, 2);

        modelBuilder.Entity<CustomerReceipt>()
            .Property(e => e.DepositAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<CustomerReceipt>()
            .Property(e => e.AnnualYieldPercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<AttendanceRecord>()
            .Property(e => e.WorkedHours)
            .HasPrecision(10, 2);

        modelBuilder.Entity<AttendanceRecord>()
            .Property(e => e.WorkingHoursBalance)
            .HasPrecision(10, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MinAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MaxAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MonthlyRoiPercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.AnnualYieldPercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.StaffIncentivePercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<MonthlyAttendanceReport>()
        .HasQueryFilter(e =>
        _tenantService.IsSuperAdmin ||
        e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<MonthlyAttendanceSummary>()
            .HasQueryFilter(e =>
            _tenantService.IsSuperAdmin ||
            e.TenantId == _tenantService.TenantId);

        // ========================================================
        // WORKING SCHEDULE
        // ========================================================

        modelBuilder.Entity<Tenant>()
            .Property(e => e.StandardWorkingHours)
            .HasPrecision(5, 2)
            .HasDefaultValue(8.00m);

        modelBuilder.Entity<Tenant>()
            .Property(e => e.WorkStartTime)
            .HasColumnType("time");

        modelBuilder.Entity<Tenant>()
            .Property(e => e.WorkEndTime)
            .HasColumnType("time");

        modelBuilder.Entity<TenantBranch>()
            .Property(e => e.StandardWorkingHours)
            .HasPrecision(5, 2);

        modelBuilder.Entity<TenantBranch>()
            .Property(e => e.WorkStartTime)
            .HasColumnType("time");

        modelBuilder.Entity<TenantBranch>()
            .Property(e => e.WorkEndTime)
            .HasColumnType("time");

        modelBuilder.Entity<AttendanceRecord>()
            .Property(e => e.WorkedHours)
            .HasPrecision(10, 2);

        modelBuilder.Entity<AttendanceRecord>()
            .Property(e => e.WorkingHoursBalance)
            .HasPrecision(10, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MinAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MaxAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.MonthlyRoiPercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.AnnualYieldPercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<InvestmentSlab>()
            .Property(e => e.StaffIncentivePercent)
            .HasPrecision(8, 4);

        modelBuilder.Entity<EmployeeSalaryHistory>()
    .HasQueryFilter(e =>
        _tenantService.IsSuperAdmin ||
        e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<PayrollCycle>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<PayrollRecord>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        modelBuilder.Entity<PayrollAdjustment>()
            .HasQueryFilter(e =>
                _tenantService.IsSuperAdmin ||
                e.TenantId == _tenantService.TenantId);

        // ========================================================
        // KNOWLEDGE VIDEO
        // ========================================================

        modelBuilder.Entity<KnowledgeVideo>()
    .Property(e => e.KeyTakeaways)
    .HasConversion(
        v => string.Join("|||", v),
        v => v.Split("|||", StringSplitOptions.None))
    .Metadata.SetValueComparer(
        new ValueComparer<string[]>(
            (a, b) =>
                a != null &&
                b != null &&
                a.SequenceEqual(b),

            v =>
                v == null
                    ? 0
                    : v.Aggregate(
                        0,
                        (hash, item) =>
                            HashCode.Combine(hash, item.GetHashCode())),

            v =>
                v == null
                    ? Array.Empty<string>()
                    : v.ToArray()
        ));


        // ========================================================
        // ENUM STORAGE
        //
        // Keep enums as integers in SQL Server.
        // ========================================================

        modelBuilder.Entity<DailyWorkLog>()
            .Property(e => e.WorkType)
            .HasConversion<int>();

        modelBuilder.Entity<AttendanceRecord>()
            .Property(e => e.Status)
            .HasConversion<int>();
    }


    // ============================================================
    // SAVE CHANGES
    // ============================================================

    public override Task<int> SaveChangesAsync(
    CancellationToken cancellationToken = default)
    {
        // ========================================================
        // TENANT SECURITY
        // ========================================================

        foreach (var entry in ChangeTracker.Entries<IMultiTenantEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                // ------------------------------------------------
                // SUPER ADMIN
                // ------------------------------------------------

                if (_tenantService.IsSuperAdmin)
                {
                    // If a server-side operation has explicitly
                    // selected a tenant, keep that TenantId.
                    //
                    // Otherwise use the current tenant context.
                    if (entry.Entity.TenantId == 0 &&
                        _tenantService.TenantId.HasValue)
                    {
                        entry.Entity.TenantId =
                            _tenantService.TenantId.Value;
                    }

                    continue;
                }

                // ------------------------------------------------
                // NORMAL USER
                // ------------------------------------------------

                if (!_tenantService.TenantId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Authenticated user does not have a tenant.");
                }

                // NEVER trust TenantId from the client.
                entry.Entity.TenantId =
                    _tenantService.TenantId.Value;
            }

            // ====================================================
            // PREVENT CROSS-TENANT UPDATE / DELETE
            // ====================================================

            if (entry.State is EntityState.Modified or EntityState.Deleted)
            {
                if (_tenantService.IsSuperAdmin)
                    continue;

                if (!_tenantService.TenantId.HasValue)
                {
                    throw new InvalidOperationException(
                        "Authenticated user does not have a tenant.");
                }

                if (entry.Entity.TenantId !=
                    _tenantService.TenantId.Value)
                {
                    throw new UnauthorizedAccessException(
                        "Cross-tenant data modification is not allowed.");
                }
            }
        }

        // ========================================================
        // AUDIT FIELDS
        // ========================================================

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = DateTime.UtcNow;

                if (_tenantService.UserId.HasValue)
                {
                    entry.Entity.CreatedByUserId =
                        _tenantService.UserId.Value;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = DateTime.UtcNow;

                if (_tenantService.UserId.HasValue)
                {
                    entry.Entity.UpdatedByUserId =
                        _tenantService.UserId.Value;
                }
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
