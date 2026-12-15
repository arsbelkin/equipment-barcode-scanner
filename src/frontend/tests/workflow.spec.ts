import { expect, Page, test } from '@playwright/test';
import type { Scan } from '../src/app/core/models';

const scanId = '40000000-0000-0000-0000-000000000001';
const equipmentId = '30000000-0000-0000-0000-000000000001';
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jA1sAAAAASUVORK5CYII=',
  'base64',
);
const auth = () => ({
  accessToken: 'test-token',
  tokenType: 'Bearer',
  expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
  user: {
    id: 'test-user',
    email: 'engineer@example.ru',
    isAdmin: false,
    createdTime: '2026-12-01T10:00:00Z',
  },
});
const scan = (): Scan => ({
  id: scanId,
  name: 'Насос КП-1',
  originalFileName: 'qr.png',
  contentType: 'image/png',
  size: png.length,
  createdTime: '2026-12-15T10:30:00Z',
  completedTime: '2026-12-15T10:30:02Z',
  status: 'Completed',
  error: null,
  codes: [{ text: 'EQ-0001', format: 'QRCode', equipmentId }],
});
const equipment = {
  id: equipmentId,
  code: 'EQ-0001',
  name: 'Насос скважины №101',
  equipmentType: { id: 'type1', code: 'Pump', name: 'Насос' },
  productionObject: {
    id: 'site1',
    code: 'OP-001',
    name: 'Кустовая площадка №1',
    type: 'WellPad',
    location: 'Северный участок',
    description: null,
  },
  manufacturer: 'Учебный завод',
  model: 'ЭЦН-50',
  serialNumber: 'DEMO-PUMP-001',
  location: 'Скважина №101',
  description: 'Учебное оборудование',
  parameters: { flowM3PerHour: 2.5, headMeters: 1200 },
};

async function mockApi(page: Page) {
  const state = {
    scan: scan() as ReturnType<typeof scan> | null,
    list: false,
    pending: 0,
    polls: 0,
    registrations: [] as Record<string, string>[],
    uploads: 0,
    authHeaders: [] as string[],
    failing: false,
  };
  await page.route('**/api/**', async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const method = request.method();
    const json = (body: unknown, status = 200) => route.fulfill({ json: body, status });
    if (path === '/api/auth/login') {
      if (request.postDataJSON().password === 'wrong')
        return json({ title: 'Неверная почта или пароль.' }, 401);
      return json(auth());
    }
    if (path === '/api/auth/register') {
      state.registrations.push(request.postDataJSON());
      return json(auth(), 201);
    }
    state.authHeaders.push(request.headers()['authorization'] ?? '');
    if (state.failing) return json({ title: 'Unauthorized' }, 401);
    if (path === '/api/scans' && method === 'POST') {
      expect(request.headers()['content-type']).toContain('multipart/form-data; boundary=');
      expect(request.postDataBuffer()?.includes(Buffer.from('name="file"'))).toBeTruthy();
      state.uploads++;
      state.list = true;
      return json(state.scan, 201);
    }
    if (path === '/api/scans') return json(state.list && state.scan ? [state.scan] : []);
    if (path.endsWith('/photo')) return route.fulfill({ body: png, contentType: 'image/png' });
    if (path === `/api/equipment/${equipmentId}`) return json(equipment);
    if (path === `/api/scans/${scanId}`) {
      if (!state.scan) return json({ title: 'Not found' }, 404);
      if (method === 'PATCH') {
        state.scan.name = request.postDataJSON().name;
        return json(state.scan);
      }
      if (method === 'DELETE') {
        state.scan = null;
        return route.fulfill({ status: 204 });
      }
      state.polls++;
      return json(
        state.pending > state.polls
          ? { ...state.scan, status: 'Queued', codes: [], completedTime: null }
          : state.scan,
      );
    }
    return json({ title: 'Not found' }, 404);
  });
  return state;
}
async function authenticate(page: Page) {
  await page.addInitScript(
    (session) => sessionStorage.setItem('equipment-scanner.session', JSON.stringify(session)),
    auth(),
  );
}
async function login(page: Page) {
  await page.getByLabel('Электронная почта').fill('engineer@example.ru');
  await page.getByLabel('Пароль', { exact: true }).fill('test-password-123');
  await page.getByRole('button', { name: 'Войти в аккаунт' }).click();
}

test('protected deep link redirects to login and restores it after sign in', async ({ page }) => {
  const state = await mockApi(page);
  await page.goto(`/equipment/${equipmentId}`);
  await expect(page.getByRole('heading', { name: 'С возвращением' })).toBeVisible();
  await login(page);
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  await expect(page.getByText('Насос скважины №101')).toBeVisible();
  expect(state.authHeaders.every((header) => header === 'Bearer test-token')).toBeTruthy();
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  await page.getByRole('button', { name: 'Выйти из аккаунта' }).click();
  await expect(page.getByRole('heading', { name: 'С возвращением' })).toBeVisible();
  expect(await page.evaluate(() => sessionStorage.getItem('equipment-scanner.session'))).toBeNull();
});

test('registration validates matching passwords and sends password2', async ({ page }) => {
  const state = await mockApi(page);
  await page.goto('/register');
  await page.getByLabel('Электронная почта').fill('engineer@example.ru');
  await page.getByLabel('Пароль', { exact: true }).fill('test-password-123');
  await page.getByLabel('Повторите пароль').fill('different');
  await page.getByRole('button', { name: 'Создать аккаунт' }).click();
  await expect(page.getByText('Пароли должны совпадать.')).toBeVisible();
  expect(state.registrations).toHaveLength(0);
  await page.getByLabel('Повторите пароль').fill('test-password-123');
  await page.getByRole('button', { name: 'Создать аккаунт' }).click();
  await expect(page.getByRole('heading', { name: 'Сканирование оборудования' })).toBeVisible();
  expect(state.registrations[0]['password2']).toBe('test-password-123');
});

test('login error is shown without a redirect loop', async ({ page }) => {
  await mockApi(page);
  await page.goto('/login');
  await expect(page.getByRole('heading', { name: 'С возвращением' })).toBeVisible();
  await page.screenshot({ path: 'test-results/screens/login.png', fullPage: true });
  await page.getByLabel('Электронная почта').fill('engineer@example.ru');
  await page.getByLabel('Пароль', { exact: true }).fill('wrong');
  await page.getByRole('button', { name: 'Войти в аккаунт' }).click();
  await expect(page.getByRole('alert')).toContainText('Проверьте почту и пароль');
  await expect(page.getByRole('button', { name: 'Войти в аккаунт' })).toBeEnabled();
});

test('upload polls until completed, opens equipment and shows translated parameters', async ({
  page,
}) => {
  const state = await mockApi(page);
  state.pending = 2;
  await authenticate(page);
  await page.goto('/scans');
  await expect(page.getByText('Здесь появятся ваши сканирования')).toBeVisible();
  await page
    .getByLabel('Фотография для сканирования')
    .setInputFiles({ name: 'qr.png', mimeType: 'image/png', buffer: png });
  await expect(page.getByAltText('Предварительный просмотр выбранной фотографии')).toBeVisible();
  await page.getByRole('button', { name: 'Начать сканирование' }).click();
  await expect(page.getByRole('heading', { name: 'Распознаём маркировку' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Маркировка распознана' })).toBeVisible();
  await page.getByRole('link', { name: 'Карточка оборудования' }).click();
  await expect(page.getByRole('heading', { name: 'Насос скважины №101' })).toBeVisible();
  await expect(page.getByText('Производительность', { exact: true })).toBeVisible();
  await expect(page.getByText('2,5', { exact: false })).toBeVisible();
  await expect(page.getByText('Кустовая площадка №1', { exact: true })).toBeVisible();
  expect(state.uploads).toBe(1);
  expect(state.authHeaders.every((header) => header === 'Bearer test-token')).toBeTruthy();
});

test('invalid file is rejected and no upload is sent', async ({ page }) => {
  const state = await mockApi(page);
  await authenticate(page);
  await page.goto('/scans');
  await page
    .getByLabel('Фотография для сканирования')
    .setInputFiles({ name: 'bad.svg', mimeType: 'image/svg+xml', buffer: Buffer.from('<svg/>') });
  await expect(page.getByRole('alert')).toContainText('JPEG и PNG');
  await expect(page.getByRole('button', { name: 'Начать сканирование' })).toBeDisabled();
  expect(state.uploads).toBe(0);
});

test('unreadable code and unknown equipment are different states', async ({ page }) => {
  const state = await mockApi(page);
  state.scan = { ...scan(), status: 'NotRecognized', codes: [] };
  await authenticate(page);
  await page.goto(`/scans/${scanId}`);
  await expect(page.getByRole('heading', { name: 'Код не распознан' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Карточка оборудования' })).toHaveCount(0);
  state.scan = { ...scan(), codes: [{ text: 'UNKNOWN', format: 'QRCode', equipmentId: null }] };
  await page.reload();
  await expect(page.getByRole('heading', { name: 'Маркировка распознана' })).toBeVisible();
  await expect(
    page.getByText(
      'Код распознан, но на момент сканирования оборудование с таким кодом не было найдено в каталоге.',
    ),
  ).toBeVisible();
});

test('rename and delete use API and update history', async ({ page }) => {
  const state = await mockApi(page);
  await authenticate(page);
  await page.goto(`/scans/${scanId}`);
  await page.getByRole('button', { name: 'Переименовать' }).click();
  await page.getByLabel('Название сканирования').fill('Новая проверка насоса');
  await page.getByRole('button', { name: 'Сохранить', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Новая проверка насоса' })).toBeVisible();
  expect(state.scan?.name).toBe('Новая проверка насоса');
  await page.getByRole('button', { name: 'Удалить сканирование' }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.getByRole('dialog').getByRole('button', { name: 'Отмена' }).click();
  expect(state.scan).not.toBeNull();
  await page.getByRole('button', { name: 'Удалить сканирование' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Сканирование оборудования' })).toBeVisible();
  expect(state.scan).toBeNull();
});

test('expired server session returns to login with a clear message', async ({ page }) => {
  const state = await mockApi(page);
  state.failing = true;
  await authenticate(page);
  await page.goto('/scans');
  await expect(
    page.getByText('Сессия завершилась. Войдите ещё раз, чтобы продолжить.'),
  ).toBeVisible();
});

test('mobile layout fits viewport and the main workflow is available', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  const state = await mockApi(page);
  state.list = true;
  await authenticate(page);
  await page.goto('/scans');
  await expect(page.getByRole('heading', { name: 'Сканирование оборудования' })).toBeVisible();
  await expect(page.getByRole('link', { name: /^Насос КП-1/ })).toBeVisible();
  await page.screenshot({ path: 'test-results/screens/mobile-scans.png', fullPage: true });
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
  ).toBeTruthy();
  await page.getByRole('link', { name: /^Насос КП-1/ }).click();
  await page.getByRole('link', { name: 'Карточка оборудования' }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth),
  ).toBeTruthy();
});
