# Test Review

Mutation score at review: **71.01%** (49 killed, 17 survived).

| Test name | Scenario | Verdict (keep / modify / delete) | Reason |
|---|---|---|---|
| T1_Manager_Approves_At_50k | T1 | keep | Asserts acceptance and no reason at the inclusive 50,000 boundary; independent, one behavior. |
| T2_Manager_Above_50k_IsRejected | T2 | modify | Asserts the ExceedsApprovalLimit reason and boundary, but its policy snapshot helper does not include the Approvals collection, so invoice immutability is incomplete. |
| T3_Director_Approves_At_500k | T3 | keep | Asserts acceptance at the inclusive 500,000 boundary and has no shared state or tautology. |
| T4_Admin_Is_Not_An_Approver | T4 | modify | Asserts NotAnApprover and the rejection snapshot, but the policy snapshot helper omits Approvals; add whole-invoice snapshot coverage. |
| T5_Approval_Against_NonPending_Invoice_IsRejected | T5 | modify | Asserts InvalidState and unchanged core fields, but the snapshot omits Approvals; complete the invoice snapshot. |
| T6_Director_Above_500k_IsAccepted_As_First_Approver | T6 | keep | Uses 500,000.01 and asserts acceptance/no reason; the unchanged-state assertion is not required for a policy acceptance but does not weaken the test. |
| T7_Duplicate_Approvals_Are_Rejected_Case_Insensitive | T7 | modify | It only checks rejection and snapshot, with no SameApprover reason assertion; add the reason code and complete the snapshot's Approvals coverage. |
| T8_NonApprover_Role_IsRejected | T8 | modify | Asserts NotAnApprover, but the policy snapshot omits Approvals; complete whole-invoice immutability coverage. |
| T9_SameApprover_Takes_Precedence_Over_SecondApprover_Check | T9 | modify | It omits the SameApprover reason-code assertion and omits Approvals from the snapshot, so precedence and full immutability are not both proven. |
| Submit_MovesDraftToPendingApproval | Submit | keep | One behavior; asserts the pending status and is independent. |
| Submit_RejectsInvoiceThatIsNotADraft | Submit | modify | Verifies the exception type but not that the unchanged invoice is preserved; add a snapshot/immutability assertion. |
| Approve_SetsStatusApproverAndTimestamp | Approve | keep | Asserts status, approver, and timestamp for one approval behavior. |
| Approve_RejectsInvoiceThatIsStillADraft | Approve | modify | Verifies an exception but not its reason/status or unchanged-state snapshot; add reason and whole-invoice checks. |
| Approve_ThrowsWhenInvoiceDoesNotExist | Approve | keep | A missing-invoice exception test has no mutable invoice to snapshot and is independent. |
| Reject_RecordsReasonAndApprover | Reject | keep | Asserts the rejected status and decision note for one behavior. |
| Reject_RequiresAReason | Reject | keep | Asserts the required exception for a whitespace reason and does not mock the service. |
| U1_Manager_Approves_At_50k | U1 | keep | Uses 50,000 and asserts approved status and one Manager approval entry. |
| U2_Manager_Above_50k_IsRejected | U2 | keep | Uses 50,000.01, asserts ExceedsApprovalLimit, and compares the full invoice snapshot including approvals. |
| U3_Director_Approves_At_500k | U3 | keep | Uses 500,000 and asserts approved status and the Director approval entry. |
| U4_Admin_Is_Not_An_Approver | U4 | keep | Asserts NotAnApprover and full invoice immutability. |
| U5_Approval_Against_NonPending_Invoice_IsRejected | U5 | keep | Asserts InvalidState first in the precedence chain and full unchanged snapshot. |
| U6_Duplicate_Approvals_Are_Rejected_Case_Insensitively | U6 | keep | Uses a case-insensitive duplicate, asserts SameApprover, and verifies the full snapshot after rejection. |
| U7_NonApprover_Role_IsRejected | U7 | keep | Asserts NotAnApprover and full invoice immutability for an Auditor role. |
| U8_First_Approval_Above_500k_Stays_Pending | U8 | keep | Uses 600,000, asserts PendingApproval and the first approval entry, and is independent. |
| U9_Second_Director_Approval_Completes_Invoice | U9 | keep | Exercises the two-approver sequence and asserts Approved plus both users/ordering. |
| U10_Manager_Cannot_Be_Second_Approver_On_Large_Invoice | U10 | keep | Asserts SecondApproverMustBeDirector and full immutability after the rejected second approval. |
| U11_Manager_May_Be_First_Approver_On_Large_Invoice | U11 | keep | Uses 600,000 and proves a Manager may remain pending as the first approver. |
| U12_Rejection_Precedence_Is_Deterministic | U12 | modify | The theory currently combines InvalidState and SameApprover branches in one method; split it into separate scenario-ID tests with explicit snapshots and reason assertions. |
