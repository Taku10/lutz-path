import test from 'node:test';
import assert from 'node:assert/strict';
import { applicationStats } from '../public/dashboard.js';

test('counts only submitted applications for current shares', () => {
  const apps = ['Saved', 'NotApplied', 'Interview', 'Offer', 'Rejected', 'Applied'];
  assert.deepEqual(applicationStats(apps.map(status => ({ status }))), {
    total: 4, interviews: 1, offers: 1, interviewShare: '25%', offerShare: '25%'
  });
});

test('no submissions means no rate', () => {
  assert.equal(applicationStats([]).offerShare, '—');
});
