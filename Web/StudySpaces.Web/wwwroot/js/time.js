// Datele circulă ca ISO 8601 cu fusul orar local (ex. 2026-12-10T10:00:00+02:00), ca în API.

const pad = (value) => String(value).padStart(2, '0');

export const addMinutes = (date, minutes) => new Date(new Date(date).getTime() + minutes * 60_000);

export const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/** Valoarea pentru un <input type="datetime-local">, în ora locală. */
export function toLocalInput(date) {
  const d = new Date(date);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** Citește un <input type="datetime-local"> (ora locală). */
export const fromLocalInput = (value) => (value ? new Date(value) : null);

export function toIsoWithOffset(date) {
  const d = new Date(date);
  const offset = -d.getTimezoneOffset();
  const sign = offset >= 0 ? '+' : '-';
  const abs = Math.abs(offset);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
    + `T${pad(d.getHours())}:${pad(d.getMinutes())}:${pad(d.getSeconds())}`
    + `${sign}${pad(Math.floor(abs / 60))}:${pad(abs % 60)}`;
}

const time = (d) => d.toLocaleTimeString('ro-RO', { hour: '2-digit', minute: '2-digit' });
const day = (d) => d.toLocaleDateString('ro-RO', { weekday: 'short', day: '2-digit', month: 'short' });

export function formatDateTime(value) {
  if (!value) return '—';
  const d = new Date(value);
  return `${day(d)}, ${time(d)}`;
}

export function formatInterval(start, end) {
  const s = new Date(start);
  return `${day(s)}, ${time(s)}–${time(new Date(end))}`;
}
