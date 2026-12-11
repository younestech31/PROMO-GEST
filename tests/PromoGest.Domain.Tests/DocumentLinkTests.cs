using PromoGest.Domain.Entities;
using PromoGest.Domain.Exceptions;
using Xunit;

namespace PromoGest.Domain.Tests;

public sealed class DocumentLinkTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid FileId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ProjectId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ActorId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    private static DocumentLink Create(
        string? role = DocumentLink.RoleHoldAttachment,
        Guid? reservationId = null,
        Guid? salesContractId = null,
        Guid? contractVersionId = null,
        Guid? milestoneEvidenceId = null,
        Guid? paymentReceiptId = null,
        Guid? partyId = null)
        => DocumentLink.Create(
            Guid.NewGuid(),
            FileId,
            ProjectId,
            role,
            reservationId ?? (role == DocumentLink.RoleHoldAttachment ? Guid.NewGuid() : null),
            salesContractId ?? (role == DocumentLink.RoleContractAttachment ? Guid.NewGuid() : null),
            contractVersionId ?? (role == DocumentLink.RoleContractVersionAttachment ? Guid.NewGuid() : null),
            milestoneEvidenceId ?? (role == DocumentLink.RoleMilestoneEvidence ? Guid.NewGuid() : null),
            paymentReceiptId ?? (role == DocumentLink.RoleReceiptAttachment ? Guid.NewGuid() : null),
            partyId ?? (role == DocumentLink.RolePartyKyc ? Guid.NewGuid() : null),
            ActorId,
            FixedNow);

    [Theory]
    [InlineData(DocumentLink.RoleHoldAttachment)]
    [InlineData(DocumentLink.RoleContractAttachment)]
    [InlineData(DocumentLink.RoleContractVersionAttachment)]
    [InlineData(DocumentLink.RoleMilestoneEvidence)]
    [InlineData(DocumentLink.RoleReceiptAttachment)]
    [InlineData(DocumentLink.RolePartyKyc)]
    public void Create_KnownRoles_PairWithExactlyOneTypedTarget(string role)
    {
        var link = Create(role);

        Assert.Equal(role, link.LinkRole);
        Assert.False(link.IsSuperseded);
        var targetCount = new[]
        {
            link.ReservationId, link.SalesContractId, link.ContractVersionId,
            link.MilestoneEvidenceId, link.PaymentReceiptId, link.PartyId
        }.Count(target => target is not null);
        Assert.Equal(1, targetCount);
    }

    [Fact]
    public void Create_RoleIsNormalizedToUppercase()
    {
        var link = DocumentLink.Create(
            Guid.NewGuid(), FileId, ProjectId, "hold_attachment",
            Guid.NewGuid(), null, null, null, null, null,
            ActorId, FixedNow);
        Assert.Equal(DocumentLink.RoleHoldAttachment, link.LinkRole);
    }

    [Theory]
    [InlineData("SOME_OTHER_ROLE")]
    [InlineData("")]
    [InlineData(null)]
    public void Create_UnknownRole_IsRejected(string? role)
    {
        var error = Assert.Throws<DomainException>(() => Create(role));
        Assert.Equal("DOCUMENT_LINK_ROLE_UNKNOWN", error.Code);
    }

    [Fact]
    public void Create_MultipleTargets_IsRejected()
    {
        var error = Assert.Throws<DomainException>(() => DocumentLink.Create(
            Guid.NewGuid(), FileId, ProjectId, DocumentLink.RoleHoldAttachment,
            Guid.NewGuid(), null, null, null, null, Guid.NewGuid(),
            ActorId, FixedNow));
        Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", error.Code);
    }

    [Fact]
    public void Create_NoTarget_IsRejected()
    {
        var error = Assert.Throws<DomainException>(() => DocumentLink.Create(
            Guid.NewGuid(), FileId, ProjectId, DocumentLink.RoleHoldAttachment,
            null, null, null, null, null, null,
            ActorId, FixedNow));
        Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", error.Code);
    }

    [Fact]
    public void Create_RoleTargetMismatch_IsRejected()
    {
        // HOLD_ATTACHMENT must target a reservation, never a party.
        var error = Assert.Throws<DomainException>(() => DocumentLink.Create(
            Guid.NewGuid(), FileId, ProjectId, DocumentLink.RoleHoldAttachment,
            null, null, null, null, null, Guid.NewGuid(),
            ActorId, FixedNow));
        Assert.Equal("DOCUMENT_LINK_TARGET_INVALID", error.Code);
    }

    [Fact]
    public void Supersede_SetsAuditedSupersedeFields()
    {
        var link = Create();
        link.Supersede(ActorId, "Target reorganized", FixedNow.AddMinutes(5));

        Assert.True(link.IsSuperseded);
        Assert.Equal(FixedNow.AddMinutes(5), link.SupersededAtUtc);
        Assert.Equal(ActorId, link.SupersededByUserId);
        Assert.Equal("Target reorganized", link.SupersedeReason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Supersede_MissingReason_IsRejected(string? reason)
    {
        var link = Create();
        var error = Assert.Throws<DomainException>(() => link.Supersede(ActorId, reason, FixedNow));
        Assert.Equal("DOCUMENT_LINK_SUPERSEDE_REASON_REQUIRED", error.Code);
        Assert.False(link.IsSuperseded);
    }

    [Fact]
    public void Supersede_OverlongReason_IsRejected()
    {
        var link = Create();
        var error = Assert.Throws<DomainException>(() =>
            link.Supersede(ActorId, new string('x', DocumentLink.MaxSupersedeReasonLength + 1), FixedNow));
        Assert.Equal("DOCUMENT_LINK_SUPERSEDE_REASON_REQUIRED", error.Code);
    }

    [Fact]
    public void Supersede_Twice_IsRejected()
    {
        var link = Create();
        link.Supersede(ActorId, "first", FixedNow);
        var error = Assert.Throws<ConflictDomainException>(() => link.Supersede(ActorId, "second", FixedNow.AddMinutes(1)));
        Assert.Equal("DOCUMENT_LINK_ALREADY_SUPERSEDED", error.Code);
        Assert.Equal("first", link.SupersedeReason);
    }
}
