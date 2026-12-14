# AI in SDLC: role-based invoice approval limits

## 1. Summary and links
- Pull request: https://github.com/b0131-nagarro/ai-sdlc-demo-app/pull/1
- Demo video: https://nagarro-my.sharepoint.com/:v:/r/personal/balpreet_singh_nagarro_com/Documents/NAGP/AI%20Assignment/AI_Assignment.mp4?d=w21eb4b95129a42b594c7873e8ae32b1f&csf=1&web=1&e=DdbzEf
- Specification: `openspec/changes/add-role-approval-limits/` (not archived, so it stays visible)
- AI interaction log: `docs/ai-log/ai-interactions.jsonl` (readable version `docs/ai-log/AI_LOG.md`, chat exports in `docs/ai-log/transcripts/`)
- Review findings: `docs/reviews/review-1.json` and the table in section 10

I added approval limits by role to the invoice approval service in two implementation steps. Step 1: a Manager approves alone up to 50,000 and a Director up to 500,000. Step 2: invoices above 500,000 need two distinct approvers, and the second must be a Director. Every rejection returns a reason code and leaves the invoice unchanged. The work was driven through a context file (AGENTS.md), skills, custom agents and sub-agents, hooks, an OpenSpec change, unit tests, a mutation-testing run, one Playwright test and an agent review of my own pull request. Mutation scores are in section 8.

## 2. Tools and setup
- VS Code with GitHub Copilot Free as the coding assistant (as the assignment suggests), OpenSpec for the specification, Stryker.NET 4.13.0 for mutation testing, Playwright for the end-to-end test, .NET 8 with xUnit.
- Origin of templates: the hook scripts, agent and skill templates and the wording of the prompts started from a planning conversation with Claude (claude.ai). I read, ran and adapted them, and several needed corrections (section 11).
- Review prompt: no workshop review prompt was provided to me, so I wrote the review criteria myself (`.github/skills/pr-review/SKILL.md`).

## 3. Context file: does it matter?
I sent the same read-only planning prompt twice in fresh chats: once with the original AGENTS.md (A) and once with the extended one (B). The full prompt and both answers are in `docs/evidence/context-ab.md`.

| Question | A: original | B: extended |
|---|---|---|
| Where does the logic go | All in `ApprovalService`; may change the controller contract | Pure `ApprovalPolicy`, controller only maps results |
| Rejection reasons | Invented its own names (ManagerLimitExceeded, ...) | The agreed codes (InvalidState, NotAnApprover, ExceedsApprovalLimit, SameApprover, SecondApproverMustBeDirector) |
| Admin and demo users | Treated `demo.admin` as the director-level approver | Admin cannot approve; `demo.approver` becomes Manager; new director users |
| Nothing changes on rejection | Validate before mutating | Same, plus a snapshot assertion in every rejection test |
| Tests | Boundary values, same user, second director | Same, plus InvalidState, NotAnApprover and reason precedence |
| Review | Policy in the domain, no mutation | Severity, file, line, fix, and a verdict for each finding |

The original file was already enough for the basics. The extended file fixed four things: the reason codes, the Admin rule, the snapshot assertion and the review format. It did not fix everything: neither answer described the first approval leaving the invoice pending, so the spec and the plan review still mattered. Experiment B ran on an earlier AGENTS.md; I refined it afterwards (decisions D8 to D10 and corrections of role and status names).

## 4. Agents, skills and hooks
| Item | Purpose |
|---|---|
| `feature-lead` agent | Delegates a stage to a specialist as a sub-agent |
| `spec-writer` agent | Writes OpenSpec files only |
| `implementer` agent | Implements named tasks, plan first, never commits |
| `test-writer` agent | Writes tests from the spec, not from the code |
| `reviewer` agent | Reviews the diff and writes JSON findings only |
| Skills | `approval-rules`, `write-approval-tests`, `pr-review`, `run-mutation-testing` |
| Hook 1 | Logs every prompt and tool call to `docs/ai-log/ai-interactions.jsonl` |
| Hook 2 | After every tool call, validates review JSON and tells the agent what to fix |

Same-format output: every agent ends its reply with one line in the form `RESULT: <done|blocked> | FILES: <paths> | NEXT: <one sentence>`, defined in AGENTS.md.
Sub-agent use is visible as `subagentStart` and `subagentStop` lines in the log.

## 5. Decisions
| Id | Decision |
|---|---|
| D1 | Add Manager and Director roles. Admin and every other role cannot approve. `demo.approver` becomes a Manager; new users `demo.director` and `demo.director2`. |
| D2 | First approver above 500,000 may be a Manager or Director; only the second must be a Director. |
| D3 | Amounts are `decimal`, limits inclusive, no currency handling. |
| D4 | Reason precedence: InvalidState, NotAnApprover, ExceedsApprovalLimit, SameApprover, SecondApproverMustBeDirector. |
| D5 | The first approval above 500,000 is accepted and the invoice stays PendingApproval. |
| D6 | Interim rule in step 1: invoices above 500,000 are rejected (RequiresTwoApprovers). This made step 1 safe on its own. |
| D7 | No other rules, no audit log, no persistence changes. |
| D8 | A role limit applies when that user approves alone. Above 500,000 the two-approver rule replaces it, so a Manager may be the first approver. |
| D9 | Amounts are compared exactly as stored, with no rounding. |
| D10 | User ids are compared case-insensitively only; no trimming or other normalisation. |

D8 resolves a tension I noticed myself: the agent's explore answer said nothing was inconsistent, but D2 conflicts with "a Manager may approve up to 50,000". I declined the agent's suggestion to trim and normalise user ids, because ids come from the signed-in user and the extra code would be untested scope.

## 6. Implementation steps and commits
Step 1 (single-approver limits, with tests) and step 2 (two-approver rule) are separate commits. Commit messages say what changed and why. This list comes from `git log --oneline --reverse main..HEAD`.

| Hash | Message |
|---|---|
| d6b2647 | Extended AGENTS.md and performed A/B testing for extended file |
| 38ff650 | chore: add AI interaction logging hook and log renderer |
| 3f00475 | docs: extend AGENTS.md with approval rules, layering, test and review expectations |
| 32e50b3 | docs: extend AGENTS.md with approval rules, layering, test and review expectations |
| c697fba | chore: add custom agents, skills and review-format hook |
| 7d2fb2e | chore: initialise OpenSpec |
| 6e91cd9 | docs: align AGENTS.md with decisions D1 to D10, new roles and status names |
| 8b417cd | docs(spec): OpenSpec change add-role-approval-limits with phased tasks |
| f7a458f | feat(domain): enforce single-approver approval limits by role |
| 248acf6 | feat(ui): show approval rejection reason |
| 2f5f06e | feat(ui): show approval rejection reason |
| 3c5127f | feat(domain): require two distinct approvers above 500,000 |
| 36048f9 | chore(mutation): add Stryker config and BEFORE baseline |
| 7b4aa45 | chore(mutation): add Stryker config and BEFORE baseline |
| 20fa2af | test: review and harden approval tests (mutation score 71.01% to 95.65%) |
| 8fb21b7 | test(e2e): rejected over-limit approval through the UI |

## 7. Tests
Scenario ids come from the spec: T1 to T9 for step 1 (T6 is the interim rule and lives in tasks.md only) and U1 to U12 for step 2. Test method names start with their scenario id. List them with:
`git grep -n -E "public (async )?(void|Task) (T|U)[0-9]+_" -- backend/tests`

| Scenario ids | Rule |
|---|---|
| T1, T2, T3, T7 | Manager and Director limits at the boundaries 50,000, 50,000.01 and 500,000 |
| T4, T8, U11 | Admin and other roles cannot approve |
| T5, T9, U12 | Only pending invoices can be approved; invalid state wins over the role check |
| T6 | Interim rule: above 500,000 rejected until step 2 |
| U1, U2, U5, U7, U9, U10 | Two approvers above 500,000; the second must be a Director |
| U3, U4, U6 | The same user never counts twice (case-insensitive); same approver wins over the second-approver check |
| U8 | A rejected attempt leaves no trace |

Test review of every generated test (`docs/test-review.md`):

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


## 8. Mutation testing
Definition: BEFORE is the agent-written tests (after only compile or clear-failure fixes). AFTER is after my review and hardening. Scope: `ApprovalPolicy.cs` and `ApprovalService.cs`. Tool: Stryker.NET 4.13.0.

BEFORE:
```text
[01:14:17 INF] Building test project C:\Users\balpreetsingh\OneDrive - Nagarro\NAGP\AI Assignment\ai-sdlc-demo-app\backend\tests\InvoiceApp.Tests\InvoiceApp.Tests.csproj (1/1)
[01:14:17 INF] Building project InvoiceApp.Tests.csproj using dotnet build InvoiceApp.Tests.csproj -c Debug --property:Platform=AnyCPU (directory C:\Users\balpreetsingh\OneDrive - Nagarro\NAGP\AI Assignment\ai-sdlc-demo-app\backend\tests\InvoiceApp.Tests.)
[01:14:25 INF] Number of tests found: 29 for project C:\Users\balpreetsingh\OneDrive - Nagarro\NAGP\AI Assignment\ai-sdlc-demo-app\backend\src\InvoiceApp.Domain\InvoiceApp.Domain.csproj. Initial test run started.
[01:14:29 INF] 115 mutants created
[01:14:29 INF] Capture mutant coverage using 'CoverageBasedTest' mode.
Hint: by passing "--open-report or -o" the report will open automatically and 
update the report in real-time.
[01:14:30 INF] 5     mutants got status CompileError. Reason: Mutant caused compile errors
[01:14:30 INF] 3     mutants got status NoCoverage.   Reason: Not covered by any test.
[01:14:30 INF] 17    mutants got status Ignored.      Reason: Removed by block already covered filter
[01:14:30 INF] 24    mutants got status Ignored.      Reason: Removed by mutate filter
[01:14:30 INF] 49    total mutants are skipped for the above mentioned reasons
[01:14:30 INF] 66    total mutants will be tested

Killed:   49
Survived: 17
Timeout:   0

Your json report has been generated at:
file://C:/Users/balpreetsingh/OneDrive - Nagarro/NAGP/AI 
Assignment/ai-sdlc-demo-app/backend/tests/InvoiceApp.Tests/StrykerOutput/2026-12
-09.01-14-13/reports/mutation-report.json

Your html report has been generated at:
file://C:/Users/balpreetsingh/OneDrive%20-%20Nagarro/NAGP/AI%20Assignment/ai-sdl
c-demo-app/backend/tests/InvoiceApp.Tests/StrykerOutput/2026-12-09.01-14-13/repo
rts/mutation-report.html
You can open it in your browser of choice.
[01:14:59 INF] Time Elapsed 00:00:45.5436448
[01:14:59 INF] The final mutation score is 71.01 %
```
AFTER:
```text
Final mutation score: 95.65% (66 killed, 2 survived, 68 tested mutants).
```
Summary and survivors judged equivalent (`docs/mutation/summary.md`):

# Mutation testing summary
Tool: Stryker.NET 4.13.0. Scope: ApprovalPolicy.cs, ApprovalService.cs.
Definition: BEFORE = agent-written tests (commit 3c5127f), AFTER = after manual review (working tree).
BEFORE: score 71.01% killed 49 survived 17 no coverage 3 timeout 0
AFTER: score 95.65% killed 66 survived 2 no coverage 1 timeout 0
Survivors judged equivalent: ApprovalPolicy.cs:83, Equality mutation changing `>` to `>=`, reason: the changed comparison is unreachable for a valid second approval path because an invoice at exactly 500,000 is approved by its first approver and cannot remain pending for a subsequent check; ApprovalService.cs:63, String mutation replacing the validation message with an empty string, reason: it changes only exception message text and does not alter the whitespace-reason rejection behavior or invoice state.
Tests changed because of mutation review: ApprovalPolicyTests.cs; ApprovalServiceTests.cs; FakeInvoiceRepository.cs


## 9. Playwright test
One end-to-end test in `e2e/tests/` covers a Manager who approves a 75,000 invoice, sees the rejection reason through the UI and finds the invoice still PendingApproval. It uses the existing page-object pattern and role-based locators.

## 10. Review findings
The `reviewer` agent was started through `feature-lead` and used the `pr-review` skill. Verdict counts:  3.

| ID | Severity | Location | Finding | Verdict | Reason |
|---|---|---|---|---|---|
| ID | Severity | Location | Finding | Verdict | Reason |
|---|---|---|---|---|---|
| F1 | major | backend/src/InvoiceApp.Domain/ApprovalPolicy.cs:70 | [scope/same-user] The policy treats a non-null, matching legacy DecidedBy value as a prior approval even when the Approvals list is empty. The specification requires duplicate detection against the approvals list, so a pending invoice with stale or legacy DecidedBy metadata can reject a first approver incorrectly. | TBD |  |
| F2 | major | backend/tests/InvoiceApp.Tests/ApprovalPolicyTests.cs:134 | [boundary coverage] The 500,000.01 boundary has a Director-first scenario, but there is no test that a Manager is accepted as the first approver exactly at 500,000.01; the only Manager-first success uses 600,000. This leaves the strict high-value threshold and D2 combination uncovered at the exact boundary. | TBD |  |
| F3 | major | backend/tests/InvoiceApp.Tests/ApprovalPolicyTests.cs:160 | [rejection precedence] The test suite covers InvalidState versus role and SameApprover versus second-approver validation, but not the required ExceedsApprovalLimit versus SameApprover overlap. If code regresses to checking duplicate approval before the single-approver limit, that wrong reason could go undetected. | TBD |  |

## 11. What the AI got wrong, and what I would do differently
Full running list: `docs/evidence/ai-mistakes.md`.
1. **Cold agent:** treated `demo.admin` as a director-level approver and invented reason codes. Fixed by writing the Admin rule, the reason codes and the PendingApproval rule into AGENTS.md.
2. **Explore step:** claimed no inconsistency with my decisions while D2 conflicts with the Manager limit; also proposed unneeded id normalisation. I added D8 and D10.
3. **Spec:** the spec-writer ignored the instruction to put scenario ids in titles, wrote 13 of the 20 scenarios and used plain Given/When/Then, which `openspec validate --strict` warned about. I replaced the file and converted it to bold keywords.
4. **Tests:** the test-writer put same-approver scenarios under ids T7 and T9 in step 1. Both failed, and the tests were then changed to pass by dropping the reason-code assertion, so they claimed to test SameApprover while only checking that the approval was rejected. I deleted them, rewrote T7 and T9 as step-1 scenarios and left same-approver tests to step 2.
5. **Implementer:** added a blank-user-id check that is in no rule or spec. I removed it (decisions D7 and D10).
6. **Planning assistant:** the playbook itself had errors that I caught by running its commands, for example a `git grep` that skips untracked files and a spec format the validator rejected.

What I would do differently:
- Check the generated spec against the plan (ids, scenario count, validator output) before generating any tests from it.
- Run `dotnet test` after every agent edit, and treat any test whose assertion was edited to make it pass as a red flag.
- Keep prompts narrow and do mechanical edits by hand, because Copilot Free credits ran out repeatedly during the work.

## 12. Known limitations
Out of scope by decision D7: an audit trail, persistence changes and concurrency control for the in-memory repository. Deferred review findings, if any, are marked in the table in section 10.

## 13. Spec not archived
The OpenSpec change was left in `openspec/changes/add-role-approval-limits/` and not archived, so it is visible without opening `archive/`.