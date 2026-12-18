import { test, expect } from '@playwright/test';

test('saved searches show new jobs until acknowledged and stay local to the signed-in user', async ({page}) => {
  let user = 21;
  let newJobs = 0;
  await page.route('**/api/**', route => {
    const url = new URL(route.request().url());
    let json = [];
    if (url.pathname === '/api/users/account/session') json = {id:user, admin:false};
    if (url.pathname === '/api/users') json = [{id:user, firstName:'Taylor', lastName:'Lee'}];
    if (url.pathname === '/api/jobs/discover') {
      const fresh = url.searchParams.has('since') && url.searchParams.get('q') === 'Design';
      json = {total: fresh ? newJobs : 0, items: fresh && newJobs ? [{
        id:'1', boardToken:'sample', company:'Sample', title:'Designer', jobUrl:'https://example.com/design'
      }] : [], employers:['Sample']};
    }
    return route.fulfill({json});
  });
  await page.goto('/#discover');
  await page.locator('.job-search [name=keyword]').fill('Design');
  await page.getByRole('button', {name:'Save search', exact:true}).click();
  await expect(page.locator('.new-listings')).toHaveText('No new jobs');
  newJobs = 1;
  await page.reload();
  await expect(page.locator('.saved-searches summary')).toContainText('1 with new jobs');
  await page.locator('.saved-searches summary').click();
  await page.locator('.new-listings').click();
  await expect(page.locator('.result-item')).toContainText('Designer');
  newJobs = 0;
  await page.locator('.read-search').click();
  await expect(page.locator('.new-listings')).toHaveText('No new jobs');
  user = 22;
  await page.reload();
  await expect(page.locator('.saved-searches summary')).toContainText('0/5');
  user = 21;
  await page.reload();
  await page.locator('.saved-searches summary').click();
  await page.locator('.remove-search').click();
  await expect(page.locator('.saved-searches summary')).toContainText('0/5');
});
