using InvoiceApp.Domain;
using Xunit;

namespace InvoiceApp.Tests;

public class ApprovalPolicyTests
{
    private static Invoice InvoiceWith(string id, InvoiceStatus status, decimal amount) =>
        new()
        {
            Id = id,
            CustomerName = "Test School",
            Amount = amount,
            Status = status,
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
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

    private static void AssertRejected(ApprovalDecision decision, ApprovalReason reason)
    {
        Assert.False(decision.IsAccepted);
        Assert.Equal(reason, decision.Reason);
        Assert.False(string.IsNullOrWhiteSpace(decision.Message));
    }

    [Fact]
    public void T1_Manager_Approves_At_50k()
    {
        var invoice = InvoiceWith("INV-1", InvoiceStatus.PendingApproval, 50_000m);
        var policy = new ApprovalPolicy();

        var decision = policy.Evaluate(invoice, "alice", "Manager");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
    }

    [Fact]
    public void T2_Manager_Above_50k_IsRejected()
    {
        var invoice = InvoiceWith("INV-2", InvoiceStatus.PendingApproval, 50_000.01m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "alice", "Manager");

        AssertRejected(decision, ApprovalReason.ExceedsApprovalLimit);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T3_Director_Approves_At_500k()
    {
        var invoice = InvoiceWith("INV-3", InvoiceStatus.PendingApproval, 500_000m);
        var policy = new ApprovalPolicy();

        var decision = policy.Evaluate(invoice, "director1", "Director");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
    }

    [Fact]
    public void T3_Manager_Is_Rejected_At_500k()
    {
        var invoice = InvoiceWith("INV-3-M", InvoiceStatus.PendingApproval, 500_000m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "manager1", "Manager");

        AssertRejected(decision, ApprovalReason.ExceedsApprovalLimit);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T4_Admin_Is_Not_An_Approver()
    {
        var invoice = InvoiceWith("INV-4", InvoiceStatus.PendingApproval, 600_000m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "admin", "Admin");

        AssertRejected(decision, ApprovalReason.NotAnApprover);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T5_Approval_Against_NonPending_Invoice_IsRejected()
    {
        var invoice = InvoiceWith("INV-5", InvoiceStatus.Draft, 600_000m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "alice", "Manager");

        AssertRejected(decision, ApprovalReason.InvalidState);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T6_Director_Above_500k_IsAccepted_As_First_Approver()
    {
        var invoice = InvoiceWith("INV-6", InvoiceStatus.PendingApproval, 500_000.01m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "director1", "Director");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T7_Duplicate_Approvals_Are_Rejected_Case_Insensitive()
    {
        var invoice = InvoiceWith("INV-7", InvoiceStatus.PendingApproval, 600_000m);
        invoice.DecidedBy = "alice";
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "ALICE", "Manager");

        AssertRejected(decision, ApprovalReason.SameApprover);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T9_SameApprover_Takes_Precedence_Over_SecondApprover_Check()
    {
        var invoice = InvoiceWith("INV-9", InvoiceStatus.PendingApproval, 600_000m);
        invoice.DecidedBy = "manager1";
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "MANAGER1", "Manager");

        AssertRejected(decision, ApprovalReason.SameApprover);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T7_DecidedBy_Does_Not_Duplicate_When_UserDiffers()
    {
        var invoice = InvoiceWith("INV-7-D", InvoiceStatus.PendingApproval, 50_000m);
        invoice.DecidedBy = "alice";
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "bob", "Manager");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T8_NonApproverRole_IsRejected()
    {
        var invoice = InvoiceWith("INV-8", InvoiceStatus.PendingApproval, 600_000m);
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "auditor1", "Auditor");

        AssertRejected(decision, ApprovalReason.NotAnApprover);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T10_ManagerCannotBeSecondApproverAbove500k()
    {
        var invoice = InvoiceWith("INV-10", InvoiceStatus.PendingApproval, 600_000m);
        invoice.Approvals.Add(new ApprovalEntry("director1", "Director", DateTime.UtcNow));
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "manager2", "Manager");

        AssertRejected(decision, ApprovalReason.SecondApproverMustBeDirector);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T10_DirectorCanBeSecondApproverAbove500k()
    {
        var invoice = InvoiceWith("INV-10-D", InvoiceStatus.PendingApproval, 600_000m);
        invoice.Approvals.Add(new ApprovalEntry("manager1", "Manager", DateTime.UtcNow));
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "director2", "Director");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T3_DirectorSecondApprovalAt500k_IsAccepted()
    {
        var invoice = InvoiceWith("INV-3-SECOND", InvoiceStatus.PendingApproval, 500_000m);
        invoice.Approvals.Add(new ApprovalEntry("director1", "Director", DateTime.UtcNow));
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "director2", "Director");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }

    [Fact]
    public void T7_DecidedByIsIgnoredAfterApprovalsListHasEntries()
    {
        var invoice = InvoiceWith("INV-7-LEGACY", InvoiceStatus.PendingApproval, 600_000m);
        invoice.Approvals.Add(new ApprovalEntry("manager1", "Manager", DateTime.UtcNow));
        invoice.DecidedBy = "alice";
        var snapshot = SnapshotOf(invoice);

        var decision = new ApprovalPolicy().Evaluate(invoice, "alice", "Director");

        Assert.True(decision.IsAccepted);
        Assert.Null(decision.Reason);
        AssertInvoiceUnchanged(snapshot, invoice);
    }
}
