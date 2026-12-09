// Run only against an isolated Development stack. This script creates synthetic records.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

const base = new URL(process.env.OBLIGRA_SMOKE_BASE ?? 'http://127.0.0.1:14200');
assert.equal(base.hostname, '127.0.0.1', 'Write smoke tests must target a local disposable instance');
const password = process.env.OBLIGRA_LOCAL_FIXTURE_PASSWORD;
assert.ok(password, 'Set OBLIGRA_LOCAL_FIXTURE_PASSWORD to the development fixture password');

async function request(path, { method = 'GET', token, body, expected = 200 } = {}) {
  for (let attempt = 0; attempt < 3; attempt++) {
    const response = await fetch(new URL('/api/' + path, base), {
      method, headers: {
        ...(token ? { Authorization: 'Bearer ' + token } : {}),
        ...(body ? { 'Content-Type': 'application/json' } : {}),
      },
      ...(body ? { body: JSON.stringify(body) } : {}),
    });
    if (response.status === 429 && expected !== 429 && attempt < 2) {
      await new Promise(resolve => setTimeout(resolve, 5100));
      continue;
    }
    const text = await response.text();
    assert.equal(response.status, expected, method + ' ' + path + ': ' +
      (response.status < 300 ? 'unexpected success status' : text.slice(0, 200)));
    return text && expected < 300 ? JSON.parse(text) : null;
  }
}

async function login(name, secret = password) {
  const email = name.includes('@') ? name : name + '@obligra.demo';
  return request('auth/login', { method: 'POST', body: { email, password: secret } });
}

const admin = (await login('admin')).accessToken;
const owner = await login('obligation.owner');
const reviewer = (await login('reviewer')).accessToken;
const auditor = (await login('auditor')).accessToken;
const { counterparties } = await request('workflow-catalog', { token: admin });
assert.ok(counterparties.length);
const label = randomUUID().slice(0, 8);
const date = plus => new Date(Date.now() + 86400000 * plus).toISOString().slice(0, 10);
const newContract = await request('contracts', { method: 'POST', token: admin, expected: 201, body: {
  title: 'Smoke test ' + label, contractNumber: 'TEST-' + label, contractType: 'StatementOfWork',
  counterpartyId: counterparties[0].id, effectiveDate: date(-1), expirationDate: date(365),
  renewalTerms: 'Annual review', governingRegion: 'AU-NSW', ownerUserId: owner.user.id, noticePeriodDays: 60,
} });
const obligation = await request('workflow-catalog/contracts/' + newContract.id + '/obligations', {
  method: 'POST', expected: 201, token: admin, body: { title: 'Monthly proof', description: 'Attach a report for review',
    category: 'Reporting', ownerUserId: owner.user.id, dueDate: date(5), requiresEvidence: true, frequency: 'Monthly' },
});
await request('contracts/' + newContract.id + '/activate', {
  method: 'POST', token: admin, body: { approvalNotes: 'Smoke approval' }, expected: 204,
});
const detail = await request('obligations/' + obligation.id, { token: owner.accessToken });
const cycle = detail.cycles[0];
assert.ok(cycle?.id);
const approvedDate = date(45);
const exception = await request('exceptions', { method: 'POST', token: owner.accessToken, expected: 201,
  body: { obligationId: obligation.id, obligationCycleId: cycle.id, type: 'Extension',
    requestedDueDate: approvedDate, justification: 'Isolated test of cycle-specific extensions' } });
await request('exceptions/' + exception.id + '/review', { method: 'POST', token: reviewer, expected: 204,
  body: { decision: 'Approved', approvedDueDate: approvedDate, decisionNotes: 'Isolated review' } });
const extended = await request('obligations/' + obligation.id, { token: owner.accessToken });
assert.equal(extended.cycles.find(item => item.id === cycle.id).dueDate, approvedDate);
assert.equal(extended.dueDate, detail.dueDate);
console.log('PASS: approved extension updates only the requested cycle');
const evidence = { obligationId: obligation.id, obligationCycleId: cycle.id, evidenceUri: 'https://example.test/report.pdf',
  fileName: 'report.pdf', mimeType: 'application/pdf', notes: 'Isolated test' };
await request('evidence/submissions', { method: 'POST', body: evidence, expected: 401 });
await request('evidence/submissions', { method: 'POST', body: evidence, token: auditor, expected: 403 });
await request('evidence/submissions', { method: 'POST', body: { ...evidence, obligationCycleId: randomUUID() }, token: owner.accessToken, expected: 422 });
const submission = await request('evidence/submissions', { method: 'POST', body: evidence, token: owner.accessToken, expected: 201 });
await request('evidence/submissions/' + submission.id + '/review', { method: 'POST', token: reviewer, expected: 204,
  body: { decision: 'Approved', notes: 'Verified reporting period' } });
const closed = await request('obligations/' + obligation.id, { token: owner.accessToken });
assert.equal(closed.cycles.find(item => item.id === cycle.id).status, 'Satisfied');
console.log('PASS: draft → recurring obligation → activation → evidence approval; anonymous and auditor writes denied');

const email = 'invite-' + label + '@example.test';
await request('invitations', { method: 'POST', body: { email, role: 'READ_ONLY_AUDITOR' }, expected: 401 });
await request('invitations', { method: 'POST', token: auditor, body: { email, role: 'READ_ONLY_AUDITOR' }, expected: 403 });
await request('invitations', { method: 'POST', token: admin, body: { email, role: 'PLATFORM_ADMIN' }, expected: 400 });
const invitation = await request('invitations', { method: 'POST', token: admin, body: { email, role: 'READ_ONLY_AUDITOR' } });
const userPassword = randomUUID() + randomUUID();
const claim = { token: invitation.token, fullName: 'Isolated invite test', password: userPassword };
await request('invitations/accept', { method: 'POST', body: { ...claim, token: 'x'.repeat(40) }, expected: 400 });
await request('invitations/accept', { method: 'POST', body: claim, expected: 201 });
await request('invitations/accept', { method: 'POST', body: claim, expected: 409 });
assert.deepEqual((await login(email, userPassword)).user.roles, ['READ_ONLY_AUDITOR']);
console.log('PASS: admin-only invitations; invalid and reused invites rejected; role bound to token');
