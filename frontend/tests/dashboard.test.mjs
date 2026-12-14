import test from 'node:test';
import assert from 'node:assert/strict';
import { applicationStats, weeklyActivity } from '../public/dashboard.js';

test('weekly activity uses Monday boundaries and ignores undated or saved jobs', () => {
  const now = new Date(2026, 11, 14, 15);
  const monday = new Date(2026, 11, 14, 0);
  const sunday = new Date(2026, 11, 13, 23);
  const result = weeklyActivity([{status:'Applied',dateApplied:monday}, {status:'Offer',dateApplied:sunday},
    {status:'Saved',dateApplied:monday}, {status:'Applied'}], now);
  assert.deepEqual(result.map(w => w.count), [0,0,0,0,0,0,1,1]);
});

test('counts only submitted applications for current shares', () => {
  const apps = ['Saved', 'NotApplied', 'Interview', 'Offer', 'Rejected', 'Applied'];
  assert.deepEqual(applicationStats(apps.map(status => ({ status }))), {
    total: 4, interviews: 1, offers: 1, interviewShare: '25%', offerShare: '25%'
  });
});

test('no submissions means no rate', () => {
  assert.equal(applicationStats([]).offerShare, '—');
});
