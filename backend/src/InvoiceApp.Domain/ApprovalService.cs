namespace InvoiceApp.Domain;

/// <summary>
/// Moves an invoice through its lifecycle: Draft -> PendingApproval -> Approved or Rejected.
/// High-value invoices require two distinct approvers.
/// </summary>
public class ApprovalService
{
    private readonly IInvoiceRepository _repository;
    private readonly ApprovalPolicy _policy;

    public ApprovalService(IInvoiceRepository repository)
    {
        _repository = repository;
        _policy = new ApprovalPolicy();
    }

    public Invoice Submit(string invoiceId)
    {
        var invoice = Find(invoiceId);

        if (invoice.Status != InvoiceStatus.Draft)
        {
            throw new InvalidOperationException(
                $"Invoice {invoiceId} is {invoice.Status}; only drafts can be submitted.");
        }

        invoice.Status = InvoiceStatus.PendingApproval;
        _repository.Update(invoice);
        return invoice;
    }

    public Invoice Approve(string invoiceId, string approverUserId, string approverRole)
    {
        var invoice = Find(invoiceId);
        var decision = _policy.Evaluate(invoice, approverUserId, approverRole);

        if (!decision.IsAccepted)
        {
            throw new ApprovalRejectedException(decision.Reason!.Value, decision.Message!);
        }

        var approvedAt = DateTime.UtcNow;
        invoice.Approvals.Add(new ApprovalEntry(approverUserId, approverRole, approvedAt));

        if (invoice.Amount > ApprovalPolicy.DirectorApprovalLimit && invoice.Approvals.Count == 1)
        {
            _repository.Update(invoice);
            return invoice;
        }

        invoice.Status = InvoiceStatus.Approved;
        invoice.DecidedBy = approverUserId;
        invoice.DecidedAt = approvedAt;
        _repository.Update(invoice);
        return invoice;
    }

    public Invoice Reject(string invoiceId, string approver, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("A reason is required to reject an invoice.", nameof(reason));
        }

        var invoice = Find(invoiceId);
        EnsurePending(invoice);

        invoice.Status = InvoiceStatus.Rejected;
        invoice.DecidedBy = approver;
        invoice.DecidedAt = DateTime.UtcNow;
        invoice.DecisionNote = reason;
        _repository.Update(invoice);
        return invoice;
    }

    private Invoice Find(string invoiceId) =>
        _repository.GetById(invoiceId)
        ?? throw new KeyNotFoundException($"Invoice {invoiceId} was not found.");

    private static void EnsurePending(Invoice invoice)
    {
        if (invoice.Status != InvoiceStatus.PendingApproval)
        {
            throw new InvalidOperationException(
                $"Invoice {invoice.Id} is {invoice.Status}; only pending invoices can be decided.");
        }
    }
}
