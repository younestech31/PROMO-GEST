using PromoGest.Domain.Entities;
using PromoGest.Domain.Enums;
using PromoGest.Domain.Exceptions;
using Xunit;

namespace PromoGest.Domain.Tests;

public sealed class StoredFileLifecycleTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid ActorId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid UploaderId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static StoredFile NewFile()
        => StoredFile.Create(
            "plans.pdf",
            "storage/plans.pdf",
            "application/pdf",
            128,
            new string('a', 64),
            "Plans",
            "Floor plan",
            StoredFileScope.Project,
            Guid.NewGuid(),
            UploaderId,
            FixedNow);

    [Fact]
    public void NewFiles_StartActive_WithNoArchiveOrRestoreData()
    {
        var file = NewFile();

        Assert.Equal(StoredFileLifecycleState.Active, file.LifecycleState);
        Assert.Null(file.RetentionClass);
        Assert.Null(file.ArchivedAtUtc);
        Assert.Null(file.ArchivedByUserId);
        Assert.Null(file.ArchiveReason);
        Assert.Null(file.RestoredAtUtc);
        Assert.Null(file.RestoredByUserId);
        Assert.Null(file.RestoreReason);
    }

    [Fact]
    public void UpdateMetadata_ChangesDescriptionAndRetentionClass_AndTouchesStamp()
    {
        var file = NewFile();
        var stamp = file.ConcurrencyStamp;

        file.UpdateMetadata("  Updated description  ", "  statutory-7y  ", FixedNow.AddMinutes(5));

        Assert.Equal("Updated description", file.Description);
        Assert.Equal("statutory-7y", file.RetentionClass);
        Assert.NotEqual(stamp, file.ConcurrencyStamp);
    }

    [Fact]
    public void UpdateMetadata_ValidatesDescriptionAndRetentionClassLengths()
    {
        var file = NewFile();

        var longDescription = Assert.Throws<DomainException>(
            () => file.UpdateMetadata(new string('x', 501), null, FixedNow));
        Assert.Equal("FILE_DESCRIPTION_TOO_LONG", longDescription.Code);

        var longRetention = Assert.Throws<DomainException>(
            () => file.UpdateMetadata(null, new string('y', 65), FixedNow));
        Assert.Equal("FILE_RETENTION_CLASS_INVALID", longRetention.Code);
    }

    [Fact]
    public void Reclassify_ChangesCategory_WhenActive()
    {
        var file = NewFile();

        file.Reclassify("Legal", FixedNow);

        Assert.Equal("Legal", file.Category);
    }

    [Fact]
    public void Reclassify_IsFrozenWhileArchived()
    {
        var file = NewFile();
        file.Archive(ActorId, "Superseded revision", FixedNow);

        var ex = Assert.Throws<ConflictDomainException>(
            () => file.Reclassify("Legal", FixedNow.AddMinutes(1)));
        Assert.Equal("FILE_ARCHIVED_METADATA_FROZEN", ex.Code);
        Assert.Equal("Plans", file.Category);
    }

    [Fact]
    public void ReviewLegacySensitivity_IsFrozenWhileArchived()
    {
        var file = NewFile();
        file.Archive(ActorId, "Superseded revision", FixedNow);

        var ex = Assert.Throws<ConflictDomainException>(
            () => file.ReviewLegacySensitivity(false, FixedNow.AddMinutes(1)));
        Assert.Equal("FILE_ARCHIVED_METADATA_FROZEN", ex.Code);
    }

    [Fact]
    public void Archive_RequiresReason_AndRecordsEpisode()
    {
        var file = NewFile();
        var stamp = file.ConcurrencyStamp;

        var missing = Assert.Throws<DomainException>(
            () => file.Archive(ActorId, "  ", FixedNow));
        Assert.Equal("FILE_ARCHIVE_REASON_REQUIRED", missing.Code);

        file.Archive(ActorId, "  Superseded revision  ", FixedNow);

        Assert.Equal(StoredFileLifecycleState.Archived, file.LifecycleState);
        Assert.Equal(FixedNow, file.ArchivedAtUtc);
        Assert.Equal(ActorId, file.ArchivedByUserId);
        Assert.Equal("Superseded revision", file.ArchiveReason);
        Assert.NotEqual(stamp, file.ConcurrencyStamp);
    }

    [Fact]
    public void Archive_Twice_FailsWithFileAlreadyArchived()
    {
        var file = NewFile();
        file.Archive(ActorId, "First", FixedNow);

        var ex = Assert.Throws<ConflictDomainException>(
            () => file.Archive(ActorId, "Second", FixedNow.AddMinutes(1)));
        Assert.Equal("FILE_ALREADY_ARCHIVED", ex.Code);
    }

    [Fact]
    public void Restore_RequiresArchivedState_AndReason()
    {
        var file = NewFile();

        var notArchived = Assert.Throws<ConflictDomainException>(
            () => file.Restore(ActorId, "needed again", FixedNow));
        Assert.Equal("FILE_NOT_ARCHIVED", notArchived.Code);

        file.Archive(ActorId, "Superseded revision", FixedNow);

        var missingReason = Assert.Throws<DomainException>(
            () => file.Restore(ActorId, null, FixedNow.AddMinutes(1)));
        Assert.Equal("FILE_RESTORE_REASON_REQUIRED", missingReason.Code);
    }

    [Fact]
    public void Restore_RecordsEpisode_AllowsReArchive_AndRejectsDoubleRestore()
    {
        var file = NewFile();
        file.Archive(ActorId, "Superseded revision", FixedNow);

        file.Restore(ActorId, "  Needed for litigation  ", FixedNow.AddMinutes(10));

        Assert.Equal(StoredFileLifecycleState.Active, file.LifecycleState);
        Assert.Equal(FixedNow.AddMinutes(10), file.RestoredAtUtc);
        Assert.Equal(ActorId, file.RestoredByUserId);
        Assert.Equal("Needed for litigation", file.RestoreReason);
        // The columns keep only the current episode; audit_logs keeps the full history.
        Assert.Equal("Superseded revision", file.ArchiveReason);

        // A second restore without a new archive episode must fail.
        var doubleRestore = Assert.Throws<ConflictDomainException>(
            () => file.Restore(ActorId, "again", FixedNow.AddMinutes(15)));
        Assert.Equal("FILE_NOT_ARCHIVED", doubleRestore.Code);

        file.Archive(ActorId, "Second archive episode", FixedNow.AddMinutes(20));
        Assert.Equal("Second archive episode", file.ArchiveReason);
    }

    [Fact]
    public void Archive_AndRestore_DoNotTouchBytesMetadata()
    {
        var file = NewFile();
        file.Archive(ActorId, "Superseded revision", FixedNow);
        file.Restore(ActorId, "Needed again", FixedNow.AddMinutes(10));

        Assert.Equal("plans.pdf", file.OriginalFileName);
        Assert.Equal("storage/plans.pdf", file.StoredRelativePath);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal(128, file.SizeBytes);
        Assert.Equal(new string('a', 64), file.Sha256Checksum);
    }
}
