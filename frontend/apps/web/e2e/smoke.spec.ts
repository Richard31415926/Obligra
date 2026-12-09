// Exercise important role-based workflows through user-facing browser interactions.
import { expect, test, type Page } from "@playwright/test";

async function login(page: Page, email: string, password: string) {
  await page.goto("/login");
  await page.getByLabel("Work Email").fill(email);
  await page.getByLabel("Password").fill(password);
  await page.getByRole("button", { name: "Enter Workspace" }).click();
  await expect(page).not.toHaveURL(/\/login$/);
}

test.describe("Obligra smoke regression", () => {
  test("sign-in does not publish or prefill demo credentials", async ({ page }) => {
    await page.goto("/login");
    await expect(page.getByLabel("Work Email")).toHaveValue("");
    await expect(page.getByLabel("Password")).toHaveValue("");
    await expect(page.locator("body")).not.toContainText(/@obligra\.demo|Obligra!2026/i);
  });

  test("admin can access oversight surfaces", async ({ page }) => {
    await login(page, "admin@obligra.demo", "Obligra!2026");

    await expect(page.getByRole("heading", { name: "Portfolio Risk Dashboard" })).toBeVisible();

    await page.getByRole("link", { name: "Evidence Reviews" }).click();
    await expect(page.getByRole("heading", { name: "Evidence Review Workspace" })).toBeVisible();

    await page.getByRole("link", { name: "Exceptions" }).click();
    await expect(page.getByRole("heading", { name: "Exception Review Board" })).toBeVisible();

    await page.getByRole("link", { name: "Renewals" }).click();
    await expect(page.getByRole("heading", { name: "Renewal Governance" })).toBeVisible();

    await page.getByRole("link", { name: "Audit & History" }).click();
    await expect(page.getByRole("heading", { name: "Audit Trail" })).toBeVisible();
  });

  test("cross-role evidence and exception workflows complete", async ({ browser }) => {
    const suffix = Date.now().toString();
    const evidenceName = `e2e-obligation-proof-${suffix}.pdf`;
    const evidenceUri = `s3://obligra-e2e/${evidenceName}`;
    const evidenceNotes = `E2E evidence submission ${suffix}`;
    const exceptionReason = `E2E extension request ${suffix}`;
    const commentBody = `E2E working comment ${suffix}`;
    const reviewerNote = `E2E reviewer decision ${suffix}`;
    const decisionNote = `E2E exception approval ${suffix}`;
    const requestedDueDate = new Date(Date.now() + 14 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10);

    const ownerContext = await browser.newContext();
    const ownerPage = await ownerContext.newPage();

    await login(ownerPage, "obligation.owner@obligra.demo", "Obligra!2026");
    await expect(ownerPage.getByRole("heading", { name: "Execution Workboard" })).toBeVisible();

    await ownerPage.getByRole("link", { name: "Obligations" }).click();
    await ownerPage.getByPlaceholder("Search obligations, contracts").fill("Monthly uptime SLA report delivery");
    await ownerPage.locator("tr").filter({ hasText: "Monthly uptime SLA report delivery" }).first().click();
    await expect(ownerPage.getByRole("heading", { name: "Monthly uptime SLA report delivery" })).toBeVisible();

    await ownerPage.getByPlaceholder("Evidence URI").fill(evidenceUri);
    await ownerPage.getByPlaceholder("File name").fill(evidenceName);
    await ownerPage.getByPlaceholder("Submission notes").fill(evidenceNotes);
    await ownerPage.getByRole("button", { name: "Submit Evidence" }).click();
    await expect(ownerPage.getByText(evidenceName)).toBeVisible();

    await ownerPage.locator('input[type="date"]').fill(requestedDueDate);
    await ownerPage.getByPlaceholder("Business justification").fill(exceptionReason);
    await ownerPage.getByRole("button", { name: "Submit Exception Request" }).click();
    await expect(ownerPage.getByText(exceptionReason)).toBeVisible();

    await ownerPage.getByPlaceholder("Add a working comment").fill(commentBody);
    await ownerPage.getByRole("button", { name: "Add Comment" }).click();
    await expect(ownerPage.getByText(commentBody)).toBeVisible();

    await ownerContext.close();

    const reviewerContext = await browser.newContext();
    const reviewerPage = await reviewerContext.newPage();

    await login(reviewerPage, "reviewer@obligra.demo", "Obligra!2026");
    await expect(reviewerPage).toHaveURL(/\/oversight\/evidence-reviews$/);
    await reviewerPage.getByRole("button").filter({ hasText: evidenceName }).first().click();
    await expect(reviewerPage.getByText(`Evidence URI: ${evidenceUri}`)).toBeVisible();
    await reviewerPage.getByPlaceholder("Decision rationale").fill(reviewerNote);
    await reviewerPage.getByRole("button", { name: "Submit Review Decision" }).click();
    await expect(reviewerPage.getByRole("button").filter({ hasText: evidenceName })).toHaveCount(0);

    await reviewerContext.close();

    const legalContext = await browser.newContext();
    const legalPage = await legalContext.newPage();

    await login(legalPage, "legal.manager@obligra.demo", "Obligra!2026");
    await legalPage.goto("/oversight/exceptions");
    await legalPage.getByRole("button").filter({ hasText: exceptionReason }).first().click();
    await expect(legalPage.getByText(exceptionReason).last()).toBeVisible();
    await legalPage.locator('input[type="date"]').fill(requestedDueDate);
    await legalPage.getByPlaceholder("Capture rationale, conditions, and follow-up expectations.").fill(decisionNote);
    await legalPage.getByRole("button", { name: "Record Decision" }).click();
    await expect(legalPage.getByText("This request has already been decided.")).toBeVisible();

    await legalContext.close();
  });

  test("contract detail and renewal governance surfaces are operational", async ({ page }) => {
    const suffix = Date.now().toString();
    const renewalRiskNote = `E2E renewal note ${suffix}`;
    const renewalAction = `E2E next action ${suffix}`;
    const renewalReview = `E2E renewal review ${suffix}`;

    await login(page, "admin@obligra.demo", "Obligra!2026");
    await expect(page.getByRole("heading", { name: "Portfolio Risk Dashboard" })).toBeVisible();
    await page.goto("/operations/contracts");
    await page.locator("tr").filter({ hasText: "Global Cloud Hosting and Support Agreement" }).first().click();

    await expect(page.getByRole("heading", { name: "Global Cloud Hosting and Support Agreement" })).toBeVisible();
    await expect(page.getByText("Contract Summary")).toBeVisible();
    await expect(page.getByText("Document Register")).toBeVisible();
    await expect(page.getByText("Version History")).toBeVisible();
    await expect(page.getByText("Breach / Service Credit Exposure")).toBeVisible();

    await page.goto("/oversight/renewals");
    await page.getByRole("button").filter({ hasText: "Global Cloud Hosting and Support Agreement" }).first().click();
    await page.getByPlaceholder("Document renewal risk exposure").fill(renewalRiskNote);
    await page.getByPlaceholder("e.g. Escalate pricing to finance committee").fill(renewalAction);
    await page.getByRole("button", { name: "Save Renewal Update" }).click();
    await expect(page.getByPlaceholder("Document renewal risk exposure")).toHaveValue(renewalRiskNote);

    await page.getByPlaceholder("Review note").fill(renewalReview);
    await page.getByRole("button", { name: "Add Review Note" }).click();
    await expect(page.getByText(renewalReview)).toBeVisible();
  });
});
