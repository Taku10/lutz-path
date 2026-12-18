import { test, expect } from '@playwright/test';

test('save once, mark applied on board, review history and schedule a follow-up', async ({page}) => {
  const response = await page.request.post('/api/users/account/register', {
    headers:{'X-LutzPath':'1'},
    data:{firstName:'Sam',lastName:'Lee',email:`tracker-${Date.now()}@example.com`,password:'local-testing-only'}
  });
  expect(response.status()).toBe(204);
  const job = { id:'42', boardToken:'example', company:'Studio', title:'Design intern',
    location:'Chicago', jobUrl:'https://example.org/careers/42' };
  await page.route('**/api/jobs/discover?*', route => route.fulfill({json:{items:[job],total:1}}));
  await page.route('**/api/jobs/discover/details?*', route => route.fulfill({json:{description:'Design tools.'}}));
  await page.goto('/#discover');
  await page.locator('.quick-save').click();
  await expect(page.getByRole('link',{name:'View in Tracker'})).toBeVisible();
  await page.locator('#navigation a[href="#jobs"]').click();
  await page.getByRole('button',{name:'Board',exact:true}).click();
  await expect(page.locator('.stage-board article')).toHaveCount(1);
  await page.getByRole('button',{name:'Mark applied'}).click();
  await expect(page.locator('.stage-board article .status-badge')).toHaveText('Applied');
  await page.locator('.stage-board .next-step').click();
  await expect(page.locator('#field-title')).toHaveValue('Follow up with Studio');
  await page.locator('#submit-editor').click();
  await expect(page.locator('#editor')).not.toBeVisible();
  await page.locator('#navigation a[href="#reminders"]').click();
  await page.locator('.linked-job').click();
  await expect(page.locator('[data-history] li')).toHaveCount(2);
  await expect(page.locator('[data-history] li').last()).toContainText('Applied');
  await page.locator('#navigation a[href="#jobs"]').click();
  await page.getByRole('button',{name:'Save a job'}).click();
  await page.locator('#field-jobUrl').fill('https://example.org/not-in-catalog');
  await page.getByRole('button',{name:'Import details'}).click();
  await expect(page.locator('[data-import-result]')).toContainText('No catalog match');
  await expect(page.locator('#field-jobUrl')).toHaveValue('https://example.org/not-in-catalog');
});
