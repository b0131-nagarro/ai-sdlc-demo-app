import { Page, expect } from '@playwright/test';

export class InvoicePage {
  constructor(private readonly page: Page) {}

  async signIn(username: string, password: string): Promise<void> {
    await this.page.goto('/');
    await this.page.getByLabel('Username').fill(username);
    await this.page.getByLabel('Password').fill(password);
    await this.page.getByRole('button', { name: 'Sign in' }).click();
    await expect(this.page.getByRole('tab', { name: 'Invoices' })).toBeVisible();
  }

  async createAndSubmit(customerName: string, amount: number): Promise<void> {
    await this.page.getByLabel('Customer name').fill(customerName);
    await this.page.getByLabel('Amount').fill(amount.toString());
    await this.page.getByRole('button', { name: 'Create invoice' }).click();

    const invoiceRow = this.page.getByRole('row').filter({ hasText: customerName });
    await invoiceRow.getByRole('button', { name: /Submit invoice .* for approval/ }).click();
  }

  async approve(customerName: string): Promise<void> {
    await this.page.getByRole('tab', { name: 'Approvals' }).click();
    const pendingInvoice = this.page.getByRole('listitem').filter({ hasText: customerName });
    await pendingInvoice.getByRole('button', { name: /Approve invoice/ }).click();
  }

  async expectRejectionMessage(message: string): Promise<void> {
    await expect(this.page.getByRole('alert')).toContainText(message);
  }

  async expectPendingApproval(customerName: string): Promise<void> {
    await this.page.getByRole('tab', { name: 'Invoices' }).click();
    const invoiceRow = this.page.getByRole('row').filter({ hasText: customerName });
    await expect(invoiceRow.getByRole('cell', { name: 'Pending Approval', exact: true })).toBeVisible();
  }
}
