import { HttpErrorResponse } from '@angular/common/http';

export function apiError(
  error: unknown,
  fallback = 'Не удалось выполнить запрос. Попробуйте ещё раз.',
): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0 || error.status === 502 || error.status === 504)
    return 'Сервер недоступен. Проверьте соединение и попробуйте ещё раз.';
  if (error.status === 404) return 'Запись не найдена или больше недоступна.';
  if (error.status === 403) return 'Недостаточно прав для выполнения операции.';
  if (error.status === 401) return 'Не удалось войти. Проверьте почту и пароль.';
  if (error.status === 413) return 'Фотография слишком большая. Максимальный размер — 10 МБ.';
  if (error.status === 415) return 'Выберите фотографию в формате JPEG или PNG.';
  if (error.status >= 500) return 'На сервере произошла ошибка. Попробуйте ещё раз немного позже.';
  if (typeof error.error?.title === 'string' && !error.error?.errors) return error.error.title;
  return fallback;
}
