import { randomUUID } from 'node:crypto';
import { expect, Page, test } from '@playwright/test';
import type {
  Equipment,
  EquipmentSave,
  EquipmentType,
  ProductionObject,
} from '../src/app/core/models';

const pumpId = '10000000-0000-0000-0000-000000000001';
const motorId = '10000000-0000-0000-0000-000000000002';
const pressureId = '10000000-0000-0000-0000-000000000003';
const tankId = '10000000-0000-0000-0000-000000000004';
const siteId = '20000000-0000-0000-0000-000000000001';
const otherSiteId = '20000000-0000-0000-0000-000000000002';
const itemId = '30000000-0000-0000-0000-000000000001';
const scanId = '40000000-0000-0000-0000-000000000001';
const png = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jA1sAAAAASUVORK5CYII=',
  'base64',
);

async function setup(page: Page, admin = true) {
  const types: EquipmentType[] = [
    { id: pumpId, code: 'Pump', name: 'Насос' },
    { id: motorId, code: 'Motor', name: 'Двигатель' },
    { id: pressureId, code: 'PressureSensor', name: 'Датчик давления' },
    { id: tankId, code: 'Tank', name: 'Ёмкость' },
  ];
  const objects: ProductionObject[] = [
    {
      id: siteId,
      code: 'OP-001',
      name: 'Кустовая площадка №1',
      type: 'WellPad',
      location: 'Северный участок',
      description: null,
    },
    {
      id: otherSiteId,
      code: 'OP-002',
      name: 'Насосная станция',
      type: 'BoosterPumpStation',
      location: 'Южный участок',
      description: null,
    },
  ];
  const item: Equipment = {
    id: itemId,
    code: 'EQ-0001',
    name: 'Учебный насос',
    equipmentType: types[0],
    productionObject: objects[0],
    manufacturer: 'Учебный завод',
    model: 'Н-1',
    serialNumber: 'DEMO-1',
    location: 'Скважина 101',
    description: null,
    parameters: { flowM3PerHour: 2.5, headMeters: 1200 },
  };
  const state = {
    types,
    objects,
    items: [
      item,
      {
        ...item,
        id: randomUUID(),
        code: 'EQ-0002',
        name: 'Учебный двигатель',
        equipmentType: types[1],
        productionObject: objects[1],
        parameters: { powerKw: 45, rpm: 3000 },
      },
    ] as Equipment[],
    saves: [] as EquipmentSave[],
    writes: [] as string[],
    filters: [] as string[],
    forbidWrite: false,
  };
  await page.addInitScript(
    (session) => sessionStorage.setItem('equipment-scanner.session', JSON.stringify(session)),
    {
      accessToken: 'catalog-test-token',
      tokenType: 'Bearer',
      expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
      user: {
        id: randomUUID(),
        email: 'catalog@example.test',
        isAdmin: admin,
        createdTime: new Date().toISOString(),
      },
    },
  );
  await page.route('**/api/**', async (route) => {
    const request = route.request(),
      url = new URL(request.url()),
      method = request.method(),
      pathname = url.pathname;
    const json = (body: unknown, status = 200) => route.fulfill({ json: body, status });
    expect(request.headers()['authorization']).toBe('Bearer catalog-test-token');
    if (method !== 'GET') {
      state.writes.push(method + ' ' + pathname);
      if (!admin || state.forbidWrite) return json({}, 403);
    }
    if (pathname === `/api/scans/${scanId}/photo`)
      return route.fulfill({ body: png, contentType: 'image/png' });
    if (pathname === `/api/scans/${scanId}`)
      return json({
        id: scanId,
        name: 'Неизвестная маркировка',
        originalFileName: 'qr.png',
        contentType: 'image/png',
        size: png.length,
        createdTime: new Date().toISOString(),
        completedTime: new Date().toISOString(),
        status: 'Completed',
        error: null,
        codes: [{ text: 'MARK-009', format: 'QRCode', equipmentId: null }],
      });
    const match = pathname.match(
      /^\/api\/(equipment|equipment-types|production-objects)(?:\/([^/]+))?$/,
    );
    if (!match) return json([], 200);
    const [, resource, id] = match;
    if (resource === 'equipment') {
      if (method === 'GET') {
        if (id)
          return json(
            state.items.find((item) => item.id === id),
            state.items.some((item) => item.id === id) ? 200 : 404,
          );
        state.filters.push(url.search);
        return json(
          state.items.filter(
            (item) =>
              (!url.searchParams.get('equipmentTypeId') ||
                item.equipmentType.id === url.searchParams.get('equipmentTypeId')) &&
              (!url.searchParams.get('productionObjectId') ||
                item.productionObject.id === url.searchParams.get('productionObjectId')),
          ),
        );
      }
      if (method === 'DELETE') {
        state.items = state.items.filter((item) => item.id !== id);
        return route.fulfill({ status: 204 });
      }
      const body: EquipmentSave = request.postDataJSON();
      if (
        state.items.some(
          (item) => item.id !== id && item.code.toUpperCase() === body.code.toUpperCase(),
        )
      )
        return json({ title: 'Оборудование с таким кодом уже существует.', field: 'code' }, 409);
      state.saves.push(body);
      const saved: Equipment = {
        ...body,
        id: id ?? randomUUID(),
        equipmentType: state.types.find((type) => type.id === body.equipmentTypeId)!,
        productionObject: state.objects.find((object) => object.id === body.productionObjectId)!,
      };
      state.items = [...state.items.filter((item) => item.id !== saved.id), saved];
      return json(saved, id ? 200 : 201);
    }
    const entries = resource === 'equipment-types' ? state.types : state.objects;
    if (method === 'GET') return json(entries);
    if (method === 'DELETE') {
      if (
        state.items.some(
          (item) =>
            (resource === 'equipment-types' ? item.equipmentType.id : item.productionObject.id) ===
            id,
        )
      )
        return json({ title: 'Нельзя удалить запись, которая используется оборудованием.' }, 409);
      if (resource === 'equipment-types')
        state.types = state.types.filter((item) => item.id !== id);
      else state.objects = state.objects.filter((item) => item.id !== id);
      return route.fulfill({ status: 204 });
    }
    const body = request.postDataJSON();
    if (
      entries.some((item) => item.id !== id && item.code.toUpperCase() === body.code.toUpperCase())
    )
      return json({ title: 'Код уже используется.', field: 'code' }, 409);
    const saved = { ...body, id: id ?? randomUUID() };
    if (resource === 'equipment-types') {
      state.types = [...state.types.filter((item) => item.id !== saved.id), saved];
      state.items = state.items.map((item) =>
        item.equipmentType.id === saved.id ? { ...item, equipmentType: saved } : item,
      );
    } else {
      state.objects = [...state.objects.filter((item) => item.id !== saved.id), saved];
      state.items = state.items.map((item) =>
        item.productionObject.id === saved.id ? { ...item, productionObject: saved } : item,
      );
    }
    return json(saved, id ? 200 : 201);
  });
  return state;
}
async function basics(page: Page, type = pumpId, code = 'EQ-NEW') {
  await page.getByLabel('Код маркировки').fill(code);
  await page.getByLabel('Название', { exact: false }).fill('Новое учебное оборудование');
  await page.getByLabel('Тип оборудования', { exact: false }).selectOption(type);
  await page.getByLabel('Объект добычи', { exact: false }).selectOption(siteId);
}

test('catalog searches locally and combines server filters, including after reload', async ({
  page,
}) => {
  const state = await setup(page, false);
  await page.goto('/equipment');
  await expect(page.getByRole('link', { name: /^Учебный насос/ })).toBeVisible();
  await page.getByLabel('Название или код').fill('eq-0001');
  await expect(page.getByRole('link', { name: /^Учебный двигатель/ })).toHaveCount(0);
  await page.getByRole('button', { name: 'Сбросить фильтры', exact: true }).click();
  await page.getByLabel('Тип оборудования').selectOption(pumpId);
  await page.getByLabel('Объект добычи').selectOption(siteId);
  await expect(page).toHaveURL(new RegExp(`productionObjectId=${siteId}`));
  await expect
    .poll(() => state.filters.some((value) => value.includes(pumpId) && value.includes(siteId)))
    .toBeTruthy();
  await page.reload();
  await expect(page.getByLabel('Тип оборудования')).toHaveValue(pumpId);
  await expect(page.getByLabel('Объект добычи')).toHaveValue(siteId);
  await page.getByRole('link', { name: /^Учебный насос/ }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Редактировать', exact: true })).toHaveCount(0);
});

test('regular users cannot enter administration routes or see create controls', async ({
  page,
}) => {
  const state = await setup(page, false);
  await page.goto('/equipment');
  await expect(page.getByRole('link', { name: 'Добавить оборудование' })).toHaveCount(0);
  for (const path of [
    '/equipment/new',
    `/equipment/${itemId}/edit`,
    '/equipment-types',
    '/production-objects',
  ]) {
    await page.goto(path);
    await expect(page.getByRole('heading', { name: 'Нужны права администратора' })).toBeVisible();
  }
  await page.goto(`/scans/${scanId}`);
  await expect(page.getByRole('heading', { name: 'Маркировка распознана' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Создать карточку оборудования' })).toHaveCount(0);
  expect(state.writes).toEqual([]);
});

test('pump form validates required and positive values and creates a numeric payload', async ({
  page,
}) => {
  const state = await setup(page);
  await page.goto('/equipment/new');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByText('Заполните поле.', { exact: true }).first()).toBeVisible();
  expect(state.saves).toHaveLength(0);
  await basics(page);
  await page.getByLabel('Производительность').fill('0');
  await page.getByLabel('Напор').fill('1200');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByText('Введите число больше нуля.')).toBeVisible();
  await page.getByLabel('Производительность').fill('2.5');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].parameters).toEqual({ flowM3PerHour: 2.5, headMeters: 1200 });
  expect(state.saves[0].manufacturer).toBeNull();
});

test('editing changes parameter fields with type and rejects fractional motor rpm', async ({
  page,
}) => {
  const state = await setup(page);
  await page.goto(`/equipment/${itemId}/edit`);
  await expect(page.getByLabel('Производительность')).toHaveValue('2.5');
  await page.getByLabel('Тип оборудования').selectOption(motorId);
  await expect(page.getByLabel('Производительность')).toHaveCount(0);
  await page.getByLabel('Мощность').fill('45');
  await page.getByLabel('Частота вращения').fill('2.5');
  await page.getByRole('button', { name: 'Сохранить изменения' }).click();
  await expect(page.getByText('Введите положительное целое число.')).toBeVisible();
  await page.getByLabel('Частота вращения').fill('3000');
  await page.getByRole('button', { name: 'Сохранить изменения' }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].parameters).toEqual({ powerKw: 45, rpm: 3000 });
});

test('pressure range is validated and tank fields replace it cleanly', async ({ page }) => {
  const state = await setup(page);
  await page.goto('/equipment/new');
  await basics(page, pressureId);
  await page.getByLabel('Минимальное давление').fill('10');
  await page.getByLabel('Максимальное давление').fill('5');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText(
    'Максимальное давление должно быть больше минимального',
  );
  await page.getByLabel('Тип оборудования').selectOption(tankId);
  await page.getByLabel('Объём').fill('50');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].parameters).toEqual({ volumeM3: 50 });
});

test('duplicate code error retains the form and can be corrected', async ({ page }) => {
  const state = await setup(page);
  await page.goto('/equipment/new');
  await basics(page, tankId, 'EQ-0001');
  await page.getByLabel('Объём').fill('50');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Оборудование с таким кодом уже существует.');
  await expect(page.getByLabel('Объём')).toHaveValue('50');
  await page.getByLabel('Код маркировки').fill('EQ-UNIQUE');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].code).toBe('EQ-UNIQUE');
});

test('custom type editor preserves false, zero, null and text values', async ({ page }) => {
  const state = await setup(page);
  const valve = { id: randomUUID(), code: 'Valve', name: 'Задвижка' };
  state.types.push(valve);
  state.items[0] = {
    ...state.items[0],
    equipmentType: valve,
    parameters: { enabled: false, size: 0, note: null, material: 'Сталь' },
  };
  await page.goto(`/equipment/${itemId}/edit`);
  await expect(page.getByLabel('Характеристика', { exact: true })).toHaveCount(4);
  await page.getByRole('button', { name: 'Сохранить изменения' }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].parameters).toEqual({
    enabled: false,
    size: 0,
    note: null,
    material: 'Сталь',
  });
});

test('type directory creates, edits and deletes unused entries and locks used codes', async ({
  page,
}) => {
  const state = await setup(page);
  await page.goto('/equipment-types');
  await page.getByRole('button', { name: 'Редактировать Насос', exact: true }).click();
  await expect(page.getByLabel('Код типа')).toBeDisabled();
  await page.getByRole('dialog').getByRole('button', { name: 'Отмена' }).click();
  await page.getByRole('button', { name: 'Добавить тип' }).click();
  await page.getByLabel('Код типа').fill('Valve');
  await page.getByLabel('Название', { exact: false }).fill('Задвижка');
  await page.getByRole('dialog').getByRole('button', { name: 'Сохранить', exact: true }).click();
  await expect(page.getByText('Задвижка', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Редактировать Задвижка', exact: true }).click();
  await page.getByLabel('Название', { exact: false }).fill('Задвижка трубопровода');
  await page.getByRole('dialog').getByRole('button', { name: 'Сохранить', exact: true }).click();
  await page.getByRole('button', { name: 'Удалить Задвижка трубопровода', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByText('Задвижка трубопровода', { exact: true })).toHaveCount(0);
  expect(state.types).toHaveLength(4);
});

test('production objects use readable types and report reference deletion conflicts', async ({
  page,
}) => {
  const state = await setup(page);
  await page.goto('/production-objects');
  await page.getByRole('button', { name: 'Удалить Кустовая площадка №1', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByRole('dialog').getByRole('alert')).toContainText(
    'используется оборудованием',
  );
  await page.getByRole('dialog').getByRole('button', { name: 'Отмена' }).click();
  await page.getByRole('button', { name: 'Добавить объект' }).click();
  await page.getByLabel('Код объекта').fill('OP-NEW');
  await page.getByLabel('Название', { exact: false }).fill('Учебная площадка');
  await page.getByLabel('Вид объекта').fill('Кустовая площадка');
  await page.getByLabel('Расположение').fill('Учебный участок');
  await page.getByRole('dialog').getByRole('button', { name: 'Сохранить', exact: true }).click();
  await expect(page.getByText('Учебная площадка', { exact: true })).toBeVisible();
  expect(state.objects.find((item) => item.code === 'OP-NEW')?.type).toBe('WellPad');
  await page.getByRole('button', { name: 'Редактировать Учебная площадка', exact: true }).click();
  await expect(page.getByLabel('Вид объекта')).toHaveValue('Кустовая площадка');
  await page.getByLabel('Расположение').fill('Обновлённый участок');
  await page.getByRole('dialog').getByRole('button', { name: 'Сохранить', exact: true }).click();
  await expect(page.getByRole('dialog')).toHaveCount(0);
  expect(state.objects.find((item) => item.code === 'OP-NEW')?.location).toBe(
    'Обновлённый участок',
  );
  await page.getByRole('button', { name: 'Удалить Учебная площадка', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Удалить', exact: true }).click();
  await expect(page.getByText('Учебная площадка', { exact: true })).toHaveCount(0);
});

test('unknown scan code pre-fills new equipment for admin', async ({ page }) => {
  const state = await setup(page);
  await page.goto(`/scans/${scanId}`);
  await page.getByRole('link', { name: 'Создать карточку оборудования' }).click();
  await expect(page.getByLabel('Код маркировки')).toHaveValue('MARK-009');
  await page.getByLabel('Название', { exact: false }).fill('Оборудование из сканирования');
  await page.getByLabel('Тип оборудования').selectOption(tankId);
  await page.getByLabel('Объект добычи').selectOption(siteId);
  await page.getByLabel('Объём').fill('30');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'К результату сканирования' })).toHaveAttribute(
    'href',
    `/scans/${scanId}`,
  );
  expect(state.saves[0].code).toBe('MARK-009');
});

test('admin catalog and forms fit mobile viewport', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await setup(page);
  await page.goto('/equipment');
  await expect(page.getByRole('link', { name: /^Учебный насос/ })).toBeVisible();
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
  ).toBeTruthy();
  await page.screenshot({ path: 'test-results/screens/catalog-mobile.png', fullPage: true });
  await page.getByRole('link', { name: 'Добавить оборудование', exact: true }).click();
  await basics(page);
  await expect(page.getByLabel('Производительность')).toBeVisible();
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
  ).toBeTruthy();
});

test('new custom parameters reject duplicate names and preserve typed values', async ({ page }) => {
  const state = await setup(page);
  const valve = { id: randomUUID(), code: 'VALVE', name: 'Задвижка' };
  state.types.push(valve);
  await page.goto('/equipment/new');
  await basics(page, valve.id);
  for (let index = 0; index < 2; index++) {
    await page.getByRole('button', { name: 'Добавить характеристику' }).click();
    await expect(page.getByLabel('Характеристика', { exact: true })).toHaveCount(index + 1);
    await page.getByLabel('Характеристика', { exact: true }).nth(index).fill('Диаметр');
    await page
      .getByLabel('Тип значения', { exact: true })
      .nth(index)
      .selectOption(index ? 'boolean' : 'number');
  }
  await page.getByLabel('Значение', { exact: true }).nth(0).fill('0');
  await page.getByLabel('Значение', { exact: true }).nth(1).selectOption('false');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText(
    'Названия характеристик не должны повторяться',
  );
  expect(state.saves).toHaveLength(0);
  await page.getByLabel('Характеристика', { exact: true }).nth(1).fill('Автоматическая');
  await page.getByRole('button', { name: 'Добавить характеристику' }).click();
  await expect(page.getByLabel('Характеристика', { exact: true })).toHaveCount(3);
  await page.getByLabel('Характеристика', { exact: true }).nth(2).fill('Примечание');
  await page.getByLabel('Тип значения', { exact: true }).nth(2).selectOption('null');
  await page.getByRole('button', { name: 'Добавить характеристику' }).click();
  await expect(page.getByLabel('Характеристика', { exact: true })).toHaveCount(4);
  await page.getByLabel('Характеристика', { exact: true }).nth(3).fill('Материал');
  await page.getByLabel('Значение', { exact: true }).nth(3).fill('Сталь\nИсполнение А');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Карточка оборудования' })).toBeVisible();
  expect(state.saves[0].parameters).toEqual({
    Диаметр: 0,
    Автоматическая: false,
    Примечание: null,
    Материал: 'Сталь\nИсполнение А',
  });
});

test('a server-side permission denial keeps the filled form', async ({ page }) => {
  const state = await setup(page);
  state.forbidWrite = true;
  await page.goto('/equipment/new');
  await basics(page, tankId);
  await page.getByLabel('Объём').fill('50');
  await page.getByRole('button', { name: 'Создать оборудование', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Недостаточно прав');
  await expect(page.getByLabel('Объём')).toHaveValue('50');
  await expect(
    page.getByRole('button', { name: 'Создать оборудование', exact: true }),
  ).toBeEnabled();
});
