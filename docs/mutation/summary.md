# Mutation testing summary
Tool: Stryker.NET 4.13.0. Scope: ApprovalPolicy.cs, ApprovalService.cs.
Definition: BEFORE = agent-written tests (commit 3c5127f), AFTER = after manual review (working tree).
BEFORE: score 71.01% killed 49 survived 17 no coverage 3 timeout 0
AFTER: score 95.65% killed 66 survived 2 no coverage 1 timeout 0
Survivors judged equivalent: ApprovalPolicy.cs:83, Equality mutation changing `>` to `>=`, reason: the changed comparison is unreachable for a valid second approval path because an invoice at exactly 500,000 is approved by its first approver and cannot remain pending for a subsequent check; ApprovalService.cs:63, String mutation replacing the validation message with an empty string, reason: it changes only exception message text and does not alter the whitespace-reason rejection behavior or invoice state.
Tests changed because of mutation review: ApprovalPolicyTests.cs; ApprovalServiceTests.cs; FakeInvoiceRepository.cs
