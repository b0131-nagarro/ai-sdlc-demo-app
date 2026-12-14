import { test } from '@playwright/test';
import { InvoicePage } from '../pages/InvoicePage';

test('T_Manager_75000_IsRejectedAndRemainsPending', async ({ page }) => {
  const uniqueName = `Manager 75k ${Date.now()}-${Math.random().toString(36).slice(2)}`;
  const invoices = new InvoicePage(page);

  await invoices.signIn('demo.approver', 'ChangeMe123!');
  await invoices.createAndSubmit(uniqueName, 75_000);
  await invoices.approve(uniqueName);
  await invoices.expectRejectionMessage('Manager approval limit exceeded.');
  await invoices.expectPendingApproval(uniqueName);
});
