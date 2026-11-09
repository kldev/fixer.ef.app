// Accessibility check of the running app in a real browser (axe-core, WCAG 2.x A/AA, colour contrast included):
// signs in as each role with the demo buttons and checks that role's pages. Needs the app with DemoSignIn enabled
// (showcase/ or deploy/deploy.sh) and Google Chrome.
//
//   npm run a11y                              # http://localhost:25080 (showcase)
//   A11Y_URL=http://127.0.0.1:6400 npm run a11y
import AxeBuilder from '@axe-core/playwright';
import { chromium } from 'playwright';

const baseUrl = process.env.A11Y_URL ?? 'http://localhost:25080';
const tags = ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'];

/** Pages per demo button; a function picks a link on the list page (a detail page). */
const tour = {
  'Platform admin': ['/companies', (page) => page.locator('clr-dg-row a').first()],
  'Company admin': [
    '/company-requests',
    (page) => page.locator('clr-dg-row a').first(),
    '/buildings',
    '/technicians',
  ],
  Technician: ['/tasks'],
  Resident: ['/my-requests', (page) => page.locator('clr-dg-row a').first(), '/my-requests/new'],
};

const browser = await chromium.launch({ channel: 'chrome' });
const results = [];

async function check(page, name) {
  await page.waitForLoadState('networkidle');
  const { violations } = await new AxeBuilder({ page }).withTags(tags).analyze();
  results.push({ name, url: new URL(page.url()).pathname, violations });
}

try {
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();
  await page.goto(`${baseUrl}/login`);
  await check(page, 'Sign in');

  for (const [role, steps] of Object.entries(tour)) {
    await page.evaluate(() => sessionStorage.clear());
    await page.goto(`${baseUrl}/login`);
    await page.locator('.demo-sign-in button', { hasText: role }).click();
    await page.waitForURL((url) => !url.pathname.startsWith('/login'));

    for (const step of steps) {
      if (typeof step === 'string') {
        await page.goto(`${baseUrl}${step}`);
      } else {
        await page.waitForLoadState('networkidle');
        await step(page).click();
      }
      await check(page, role);
    }
  }
} finally {
  await browser.close();
}

let failed = 0;
for (const { name, url, violations } of results) {
  const label = `${name.padEnd(15)} ${url}`;
  if (violations.length === 0) {
    console.log(`ok    ${label}`);
    continue;
  }
  failed += violations.length;
  console.log(`FAIL  ${label}`);
  for (const v of violations) {
    console.log(`      ${v.id} (${v.impact}): ${v.help}`);
    for (const node of v.nodes.slice(0, 3)) {
      console.log(
        `        ${node.target.join(' ')}  ${node.failureSummary?.split('\n')[1]?.trim() ?? ''}`,
      );
    }
  }
}
console.log(
  failed === 0 ? `\nNo violations on ${results.length} pages.` : `\n${failed} violation(s).`,
);
process.exit(failed === 0 ? 0 : 1);
