import { test, expect } from '@playwright/test';

test('a pending Word upload survives draft progress updates', async ({page}) => {
  let ready = false;
  await page.route('**/api/**', route => {
    const url = new URL(route.request().url());
    let json = [];
    if (url.pathname === '/api/users/account/session') json = {id:21, admin:false};
    if (url.pathname === '/api/users') json = [{id:21, firstName:'Taylor', lastName:'Lee'}];
    if (url.pathname === '/api/resumes/settings') json = {configured:true, model:'test'};
    if (url.pathname === '/api/resumes') json = {
      masters:[], profiles:[], documents:[], drafts:[{
        id:5, jobTitle:'Developer', status: ready ? 'Ready' : 'Generating', createdAt:'2026-07-01T12:00:00Z'
      }]
    };
    return route.fulfill({json});
  });
  await page.goto('/#resumes');
  const upload = page.locator('#resume-upload');
  const transfer = await page.evaluateHandle(() => {
    const data = new DataTransfer();
    data.items.add(new File(['test'], 'draft.docx'));
    return data;
  });
  await upload.dispatchEvent('drop', {dataTransfer: transfer});
  await expect(upload.locator('input')).toHaveValue(/draft\.docx$/);
  ready = true;
  await expect(page.locator('#resume-workspace')).toContainText('Ready', {timeout:20000});
  await expect(upload.locator('input')).toHaveValue(/draft\.docx$/);
});
