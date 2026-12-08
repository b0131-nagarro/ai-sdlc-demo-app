using InvoiceApp.Domain;
using Xunit;

namespace InvoiceApp.Tests;

public class ApprovalServiceTests
{
    private static Invoice InvoiceWith(string id, InvoiceStatus status) =>
        new() { Id = id, CustomerName = "Test School", Amount = 100m, Status = status };

    private static ApprovalService ServiceFor(params Invoice[] invoices) =>
        new(new FakeInvoiceRepository(invoices));

    private static Invoice InvoiceForApproval(string id, decimal amount, InvoiceStatus status = InvoiceStatus.PendingApproval) =>
        new()
        {
            Id = id,
            CustomerName = "Test School",
            Amount = amount,
            Status = status,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

    private static Invoice SnapshotOf(Invoice invoice) =>
        new()
        {
            Id = invoice.Id,
            CustomerName = invoice.CustomerName,
            Amount = invoice.Amount,
            Status = invoice.Status,
            CreatedAt = invoice.CreatedAt,
            DecidedBy = invoice.DecidedBy,
            DecidedAt = invoice.DecidedAt,
            DecisionNote = invoice.DecisionNote,
            Approvals = invoice.Approvals
                .Select(approval => new ApprovalEntry(approval.UserId, approval.Role, approval.Timestamp))
                .ToList()
        };

    private static void AssertInvoiceUnchanged(Invoice before, Invoice after)
    {
        Assert.Equal(before.Id, after.Id);
        Assert.Equal(before.CustomerName, after.CustomerName);
        Assert.Equal(before.Amount, after.Amount);
        Assert.Equal(before.Status, after.Status);
        Assert.Equal(before.CreatedAt, after.CreatedAt);
        Assert.Equal(before.DecidedBy, after.DecidedBy);
        Assert.Equal(before.DecidedAt, after.DecidedAt);
        Assert.Equal(before.DecisionNote, after.DecisionNote);
        Assert.Equal(before.Approvals.Count, after.Approvals.Count);

        for (var index = 0; index < before.Approvals.Count; index++)
        {
            Assert.Equal(before.Approvals[index].UserId, after.Approvals[index].UserId);
            Assert.Equal(before.Approvals[index].Role, after.Approvals[index].Role);
            Assert.Equal(before.Approvals[index].Timestamp, after.Approvals[index].Timestamp);
        }
    }

    [Fact]
    public void Submit_MovesDraftToPendingApproval()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.Draft);
        var repository = new FakeInvoiceRepository(invoice);

        var result = new ApprovalService(repository).Submit("INV-1");

        Assert.Equal(InvoiceStatus.PendingApproval, result.Status);
        Assert.Equal(1, repository.UpdateCount);
    }

    [Fact]
    public void Submit_RejectsInvoiceThatIsNotADraft()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.Approved);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            ServiceFor(invoice).Submit("INV-1"));

        Assert.Contains("INV-1", exception.Message);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void Approve_SetsStatusApproverAndTimestamp()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.PendingApproval);
        var repository = new FakeInvoiceRepository(invoice);
        var service = new ApprovalService(repository);

        var result = service.Approve("INV-1", "demo.approver", "Manager");

        Assert.Equal(InvoiceStatus.Approved, result.Status);
        Assert.Equal("demo.approver", result.DecidedBy);
        Assert.NotNull(result.DecidedAt);
        Assert.Equal(1, repository.UpdateCount);
    }

    [Fact]
    public void Approve_RejectsInvoiceThatIsStillADraft()
    {
        var invoice = InvoiceForApproval("INV-1", 600_000m, InvoiceStatus.Draft);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve("INV-1", "demo.approver", "Manager"));

        Assert.Equal(ApprovalReason.InvalidState, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void Approve_ThrowsWhenInvoiceDoesNotExist()
    {
        var service = ServiceFor();

        var exception = Assert.Throws<KeyNotFoundException>(() =>
            service.Approve("INV-404", "demo.approver", "Manager"));

        Assert.Contains("INV-404", exception.Message);
    }

    [Fact]
    public void Reject_RecordsReasonAndApprover()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.PendingApproval);
        var repository = new FakeInvoiceRepository(invoice);
        var service = new ApprovalService(repository);

        var result = service.Reject("INV-1", "demo.approver", "Duplicate invoice");

        Assert.Equal(InvoiceStatus.Rejected, result.Status);
        Assert.Equal("demo.approver", result.DecidedBy);
        Assert.Equal("Duplicate invoice", result.DecisionNote);
        Assert.NotNull(result.DecidedAt);
        Assert.Equal(1, repository.UpdateCount);
    }

    [Fact]
    public void Reject_RequiresAReason()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.PendingApproval);
        var repository = new FakeInvoiceRepository(invoice);
        var service = new ApprovalService(repository);

        var exception = Assert.Throws<ArgumentException>(() =>
            service.Reject("INV-1", "demo.approver", "  "));

        Assert.Contains("reason", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, repository.UpdateCount);
    }

    [Fact]
    public void U1_Manager_Approves_At_50k()
    {
        var invoice = InvoiceForApproval("INV-U1", 50_000m);
        var result = ServiceFor(invoice).Approve(invoice.Id, "manager1", "Manager");

        Assert.Equal(InvoiceStatus.Approved, result.Status);
        Assert.Single(result.Approvals);
        Assert.Equal("manager1", result.Approvals[0].UserId);
    }

    [Fact]
    public void U2_Manager_Above_50k_IsRejected()
    {
        var invoice = InvoiceForApproval("INV-U2", 50_000.01m);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve(invoice.Id, "manager1", "Manager"));

        Assert.Equal(ApprovalReason.ExceedsApprovalLimit, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U3_Director_Approves_At_500k()
    {
        var invoice = InvoiceForApproval("INV-U3", 500_000m);
        var result = ServiceFor(invoice).Approve(invoice.Id, "director1", "Director");

        Assert.Equal(InvoiceStatus.Approved, result.Status);
        Assert.Single(result.Approvals);
        Assert.Equal("director1", result.Approvals[0].UserId);
    }

    [Fact]
    public void U4_Admin_Is_Not_An_Approver()
    {
        var invoice = InvoiceForApproval("INV-U4", 600_000m);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve(invoice.Id, "admin", "Admin"));

        Assert.Equal(ApprovalReason.NotAnApprover, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U5_Approval_Against_NonPending_Invoice_IsRejected()
    {
        var invoice = InvoiceForApproval("INV-U5", 600_000m, InvoiceStatus.Draft);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve(invoice.Id, "admin", "Admin"));

        Assert.Equal(ApprovalReason.InvalidState, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U6_Duplicate_Approvals_Are_Rejected_Case_Insensitively()
    {
        var invoice = InvoiceForApproval("INV-U6", 600_000m);
        var service = ServiceFor(invoice);

        service.Approve(invoice.Id, "alice", "Manager");
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            service.Approve(invoice.Id, "ALICE", "Manager"));

        Assert.Equal(ApprovalReason.SameApprover, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U7_NonApprover_Role_IsRejected()
    {
        var invoice = InvoiceForApproval("INV-U7", 600_000m);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve(invoice.Id, "auditor1", "Auditor"));

        Assert.Equal(ApprovalReason.NotAnApprover, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U8_First_Approval_Above_500k_Stays_Pending()
    {
        var invoice = InvoiceForApproval("INV-U8", 600_000m);
        var repository = new FakeInvoiceRepository(invoice);

        var result = new ApprovalService(repository).Approve(invoice.Id, "director1", "Director");

        Assert.Equal(InvoiceStatus.PendingApproval, result.Status);
        var approval = Assert.Single(result.Approvals);
        Assert.Equal("director1", approval.UserId);
        Assert.Equal("Director", approval.Role);
        Assert.Equal(1, repository.UpdateCount);
    }

    [Fact]
    public void U9_Second_Director_Approval_Completes_Invoice()
    {
        var invoice = InvoiceForApproval("INV-U9", 600_000m);
        var service = ServiceFor(invoice);

        service.Approve(invoice.Id, "manager1", "Manager");
        var result = service.Approve(invoice.Id, "director2", "Director");

        Assert.Equal(InvoiceStatus.Approved, result.Status);
        Assert.Equal(2, result.Approvals.Count);
        Assert.Equal("manager1", result.Approvals[0].UserId);
        Assert.Equal("director2", result.Approvals[1].UserId);
    }

    [Fact]
    public void U10_Manager_Cannot_Be_Second_Approver_On_Large_Invoice()
    {
        var invoice = InvoiceForApproval("INV-U10", 600_000m);
        var service = ServiceFor(invoice);

        service.Approve(invoice.Id, "director1", "Director");
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            service.Approve(invoice.Id, "manager2", "Manager"));

        Assert.Equal(ApprovalReason.SecondApproverMustBeDirector, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U11_Manager_May_Be_First_Approver_On_Large_Invoice()
    {
        var invoice = InvoiceForApproval("INV-U11", 600_000m);

        var result = ServiceFor(invoice).Approve(invoice.Id, "manager1", "Manager");

        Assert.Equal(InvoiceStatus.PendingApproval, result.Status);
        var approval = Assert.Single(result.Approvals);
        Assert.Equal("manager1", approval.UserId);
        Assert.Equal("Manager", approval.Role);
    }

    [Fact]
    public void U12_InvalidState_Takes_Precedence_Over_Role_Check()
    {
        var invoice = InvoiceForApproval("INV-U12-A", 600_000m, InvoiceStatus.Draft);
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            ServiceFor(invoice).Approve(invoice.Id, "admin", "Admin"));

        Assert.Equal(ApprovalReason.InvalidState, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void U12_SameApprover_Takes_Precedence_Over_SecondApprover_Check()
    {
        var invoice = InvoiceForApproval("INV-U12-B", 600_000m);
        var service = ServiceFor(invoice);
        service.Approve(invoice.Id, "alice", "Manager");
        var snapshot = SnapshotOf(invoice);

        var exception = Assert.Throws<ApprovalRejectedException>(() =>
            service.Approve(invoice.Id, "ALICE", "Manager"));

        Assert.Equal(ApprovalReason.SameApprover, exception.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void Reject_OnNonPendingInvoiceIsUnchanged()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.Approved);
        var snapshot = SnapshotOf(invoice);
        var repository = new FakeInvoiceRepository(invoice);
        var service = new ApprovalService(repository);

        var exception = Assert.Throws<InvalidOperationException>(() =>
            service.Reject("INV-1", "demo.approver", "Duplicate invoice"));

        Assert.Contains("INV-1", exception.Message);
        Assert.Contains("Approved", exception.Message);
        AssertInvoiceUnchanged(snapshot, invoice);
        Assert.Equal(0, repository.UpdateCount);
    }
}
