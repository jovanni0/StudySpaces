// Apelurile către cele trei API-uri. Nu aruncă excepții la erori HTTP: întoarce mereu o "intrare"
// cu statusul, datele și durata, pe care o primesc și ascultătorii (jurnalul de cereri).

export const SERVICES = { reservations: 'Rezervări', approvals: 'Aprobări', usage: 'Utilizare' };

const DEFAULTS = {
  reservations: 'http://localhost:5101',
  approvals: 'http://localhost:5102',
  usage: 'http://localhost:5103',
};
const STORAGE_KEY = 'studyspaces.config';

export const config = { ...DEFAULTS, ...readStoredConfig() };

function readStoredConfig() {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}');
  } catch {
    return {};
  }
}

export function saveConfig(values) {
  Object.assign(config, values);
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(config));
  } catch {
    // stocarea locală poate lipsi; configurația rămâne doar pentru sesiunea curentă
  }
}

export function resetConfig() {
  Object.assign(config, DEFAULTS);
  try {
    localStorage.removeItem(STORAGE_KEY);
  } catch {
    // vezi saveConfig
  }
}

const listeners = new Set();

export function onRequest(listener) {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

/** Face cererea; `silent` = nu apare în jurnal (folosit la reîmprospătările automate). */
export async function call(service, method, path, body, { silent = false } = {}) {
  const entry = {
    service, method, path,
    url: config[service].replace(/\/+$/, '') + path,
    requestBody: body ?? null,
    status: 0, ok: false, data: null, error: null, ms: 0,
    at: new Date(),
  };
  const started = performance.now();

  try {
    const response = await fetch(entry.url, {
      method,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    entry.status = response.status;
    entry.ok = response.ok;
    const text = await response.text();
    if (text) {
      try {
        entry.data = JSON.parse(text);
      } catch {
        entry.data = text;
      }
    }
  } catch (error) {
    entry.error = `Fără răspuns de la ${SERVICES[service]} (${entry.url}). Rulează API-ul? (${error.message})`;
  }

  entry.ms = Math.round(performance.now() - started);
  if (!silent) {
    for (const listener of listeners) listener(entry);
  }
  return entry;
}

/** Un rezumat de un rând al răspunsului, cu mesajele de eroare din ProblemDetails. */
export function describe(entry) {
  if (entry.error) return entry.error;
  const data = entry.data;
  if (data && typeof data === 'object' && (data.title || data.errors)) {
    const parts = [data.title, data.detail, ...(data.errors ? Object.values(data.errors).flat() : [])];
    return `${entry.status}: ${parts.filter(Boolean).join(' · ')}`;
  }
  return String(entry.status);
}

const each = (action) => Promise.all(Object.keys(SERVICES).map(action));

export const api = {
  reservations: {
    create: (body) => call('reservations', 'POST', '/reservations', body),
    get: (id, options) => call('reservations', 'GET', `/reservations/${id}`, undefined, options),
    byStudent: (studentId, options) =>
      call('reservations', 'GET', `/reservations?studentId=${encodeURIComponent(studentId)}`, undefined, options),
    available: ({ startsAt, endsAt, participants, equipment = [] }, options) => {
      const query = new URLSearchParams({ startsAt, endsAt });
      if (participants) query.set('participants', String(participants));
      for (const item of equipment) query.append('equipment', item);
      return call('reservations', 'GET', `/spaces/available?${query}`, undefined, options);
    },
    devEvent: (kind, id) => call('reservations', 'POST', `/dev/events/${kind}/${id}`),
  },
  approvals: {
    pending: (options) => call('approvals', 'GET', '/approvals/pending', undefined, options),
    approve: (id, librarianId) => call('approvals', 'POST', `/approvals/${id}/approve`, { librarianId }),
  },
  usage: {
    checkIn: (reservationId, studentId) => call('usage', 'POST', '/check-ins', { reservationId, studentId }),
    attendances: (studentId, options) =>
      call('usage', 'GET', `/attendances?studentId=${encodeURIComponent(studentId)}`, undefined, options),
  },
  clock: {
    get: (service, options) => call(service, 'GET', '/dev/clock', undefined, options),
    getAll: (options) => each((service) => api.clock.get(service, options)),
    setAll: (now) => each((service) => call(service, 'PUT', '/dev/clock', { now })),
    resetAll: () => each((service) => call(service, 'DELETE', '/dev/clock')),
  },
};
