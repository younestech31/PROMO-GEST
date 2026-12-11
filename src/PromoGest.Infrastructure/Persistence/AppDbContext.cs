using Microsoft.EntityFrameworkCore;
using PromoGest.Domain.Entities;
using PromoGest.Domain.Reference;

namespace PromoGest.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<OrganizationSettings> OrganizationSettings => Set<OrganizationSettings>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<BuildingFloor> BuildingFloors => Set<BuildingFloor>();
    public DbSet<PropertyUnit> PropertyUnits => Set<PropertyUnit>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<ProjectCustomer> ProjectCustomers => Set<ProjectCustomer>();
    public DbSet<CustomerInteraction> CustomerInteractions => Set<CustomerInteraction>();
    public DbSet<ProjectSalesReservation> ProjectSalesReservations => Set<ProjectSalesReservation>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<DocumentLink> DocumentLinks => Set<DocumentLink>();

    // Staged, server-owned reference storage. No active-version selection or legacy rewrite.
    public DbSet<AdministrativeReferenceVersion> AdministrativeReferenceVersions => Set<AdministrativeReferenceVersion>();
    public DbSet<AdministrativeWilayaIdentity> AdministrativeWilayaIdentities => Set<AdministrativeWilayaIdentity>();
    public DbSet<AdministrativeCommuneIdentity> AdministrativeCommuneIdentities => Set<AdministrativeCommuneIdentity>();
    public DbSet<AdministrativeWilayaVersion> AdministrativeWilayaVersions => Set<AdministrativeWilayaVersion>();
    public DbSet<AdministrativeCommuneVersion> AdministrativeCommuneVersions => Set<AdministrativeCommuneVersion>();
    public DbSet<AdministrativeCommuneAlias> AdministrativeCommuneAliases => Set<AdministrativeCommuneAlias>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        EnforceAuditLogImmutability();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EnforceAuditLogImmutability();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void EnforceAuditLogImmutability()
    {
        var mutatedAuditLogs = ChangeTracker.Entries<AuditLog>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);

        if (mutatedAuditLogs)
        {
            throw new InvalidOperationException("AuditLog entries are append-only and cannot be modified or deleted.");
        }
    }
}
