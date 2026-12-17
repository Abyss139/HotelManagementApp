import { expect, test } from '@playwright/test';

test('tra cứu phòng theo số, loại và tình trạng', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Sơ đồ phòng' })).toBeVisible();
  const cards = page.getByRole('article');
  await expect(cards).toHaveCount(24);

  await page.getByLabel('Số phòng').fill('101');
  await page.getByLabel('Loại phòng').selectOption('A');
  await expect(cards).toHaveCount(1);
  await expect(cards).toContainText('Trống');

  await page.getByRole('button', { name: /Đang thuê/ }).click();
  await expect(page.getByRole('status')).toContainText('Không tìm thấy phòng');
  await page.getByRole('button', { name: 'Đặt lại' }).click();
  await expect(cards).toHaveCount(24);
});
