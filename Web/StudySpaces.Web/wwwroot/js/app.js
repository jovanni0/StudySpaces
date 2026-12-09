import { api, config, describe, onRequest, resetConfig, saveConfig, SERVICES } from './api.js';
import { h, json, muted, showResponse, statusBadge, tableHead } from './dom.js';
import { createControls, runScenarios, scenarios } from './scenarios.js';
import { addMinutes, formatDateTime, formatInterval, fromLocalInput, toIsoWithOffset, toLocalInput } from './time.js';

const $ = (id) => document.getElementById(id);
const EQUIPMENT = [['Projector', 'Proiector'], ['Whiteboard', 'Tablă'], ['Computer', 'Calculator']];
const REFRESH_MS = 3000;
const CLOCK_REFRESH_MS = 10_000;
const LOG_LIMIT = 200;

const state = { now: null, activeTab: 'student', controls: null };
const sameId = (a, b) => String(a).toLowerCase() === String(b).toLowerCase();

// ---------------------------------------------------------------------------
// Tab-uri
// ---------------------------------------------------------------------------

function showTab(name) {
  state.activeTab = name;
  for (const button of document.querySelectorAll('#tabs button')) {
    button.classList.toggle('active', button.dataset.tab === name);
  }
  for (const section of document.querySelectorAll('main > .tab')) {
    section.classList.toggle('active', section.id === `tab-${name}`);
  }
  if (name === 'student') loadStudent({ silent: true });
  if (name === 'librarian') loadPending({ silent: true });
}

function setupTabs() {
  for (const button of document.querySelectorAll('#tabs button')) {
    button.addEventListener('click', () => showTab(button.dataset.tab));
  }
}

// ---------------------------------------------------------------------------
// Ceasul și starea API-urilor
// ---------------------------------------------------------------------------

const signed = (n) => (n > 0 ? `+${n}` : String(n));

async function refreshClock() {
  const names = Object.keys(SERVICES);
  const results = await api.clock.getAll({ silent: true });

  $('services').replaceChildren(...results.map((entry, i) => h('span', {
    class: `service ${entry.ok ? 'up' : 'down'}`,
    title: entry.ok ? config[names[i]] : describe(entry),
  }, `${entry.ok ? '●' : '○'} ${SERVICES[names[i]]}`)));

  const status = $('clock-status');
  const up = results.filter((entry) => entry.ok);
  if (up.length === 0) {
    status.textContent = 'Niciun API nu răspunde.';
    status.className = 'down';
    return;
  }

  const clock = up[0].data;
  state.now = new Date(clock.now);
  const offsets = new Set(up.map((entry) => Math.round(entry.data.offsetMinutes)));
  status.textContent = clock.isSimulated
    ? `Ceas simulat: ${formatDateTime(clock.now)} (${signed(Math.round(clock.offsetMinutes))} min)`
    : `Ora reală: ${formatDateTime(clock.now)}`;
  if (offsets.size > 1) status.textContent += ' · atenție: ceasurile API-urilor diferă';
  status.className = clock.isSimulated || offsets.size > 1 ? 'simulated' : '';
}

async function setClockEverywhere(date) {
  const results = await api.clock.setAll(toIsoWithOffset(date));
  const failed = results.filter((entry) => !entry.ok);
  if (failed.length > 0) window.alert(`Ceasul nu s-a putut seta peste tot:\n${failed.map(describe).join('\n')}`);
  await refreshClock();
}

function setupClock() {
  $('clock-set').addEventListener('click', () => {
    const date = fromLocalInput($('clock-input').value);
    if (date) setClockEverywhere(date);
  });
  $('clock-plus15').addEventListener('click', () => setClockEverywhere(addMinutes(state.now ?? new Date(), 15)));
  $('clock-plus60').addEventListener('click', () => setClockEverywhere(addMinutes(state.now ?? new Date(), 60)));
  $('clock-reset').addEventListener('click', async () => {
    await api.clock.resetAll();
    await refreshClock();
    $('clock-input').value = toLocalInput(state.now ?? new Date());
  });
}

// ---------------------------------------------------------------------------
// Student: rezervări, căutare, check-in
// ---------------------------------------------------------------------------

const studentId = () => $('student-id').value.trim();

async function loadStudent({ silent = false } = {}) {
  const id = studentId();
  const container = $('student-reservations');
  if (!id) {
    container.replaceChildren(muted('Introdu un număr matricol.'));
    return;
  }

  const [reservations, attendances] = await Promise.all([
    api.reservations.byStudent(id, { silent }),
    api.usage.attendances(id, { silent }),
  ]);
  if (!reservations.ok) {
    container.replaceChildren(muted(describe(reservations)));
    return;
  }
  if (reservations.data.length === 0) {
    container.replaceChildren(muted(`${id} nu are rezervări.`));
    return;
  }

  const attendanceRows = attendances.ok ? attendances.data : [];
  container.replaceChildren(h('table', {},
    tableHead(['Interval', 'Sală', 'Pers.', 'Status', 'Prezență', '']),
    h('tbody', {}, ...reservations.data.map((reservation) => reservationRow(
      reservation, attendanceRows.find((row) => sameId(row.reservationId, reservation.reservationId)))))));
}

function reservationRow(reservation, attendance) {
  const checkedInAt = attendance?.checkedInAt;
  let presence = '—';
  if (checkedInAt) presence = `check-in ${formatDateTime(checkedInAt)}${attendance.minutesLate ? `, +${attendance.minutesLate} min` : ''}`;
  else if (attendance) presence = 'așteptat';

  return h('tr', {},
    h('td', {}, formatInterval(reservation.startsAt, reservation.endsAt)),
    h('td', {}, `${reservation.spaceName} (${reservation.spaceId})`),
    h('td', {}, reservation.participants),
    h('td', {}, statusBadge(reservation.status)),
    h('td', {}, presence),
    h('td', { class: 'actions' },
      h('button', { disabled: reservation.status !== 'Confirmed' || Boolean(checkedInAt), onclick: () => checkIn(reservation) }, 'Check-in'),
      h('button', { class: 'secondary', title: reservation.reservationId, onclick: () => navigator.clipboard?.writeText(reservation.reservationId) }, 'Copiază ID'),
      h('details', { class: 'dev' },
        h('summary', {}, 'evenimente de test'),
        ...[['approval-requested', 'ApprovalRequested'], ['reservation-confirmed', 'ReservationConfirmed'], ['checked-in', 'CheckedIn']]
          .map(([kind, label]) => h('button', { class: 'secondary', onclick: () => sendDevEvent(kind, reservation) }, label)))));
}

async function checkIn(reservation) {
  showResponse($('student-response'), await api.usage.checkIn(reservation.reservationId, reservation.studentId));
  await loadStudent();
}

async function sendDevEvent(kind, reservation) {
  showResponse($('student-response'), await api.reservations.devEvent(kind, reservation.reservationId));
  window.setTimeout(() => loadStudent({ silent: true }), 1500);
}

function defaultSearchStart() {
  const start = new Date(state.now ?? Date.now());
  start.setDate(start.getDate() + 1);
  start.setHours(10, 0, 0, 0);
  return start;
}

function searchCriteria() {
  const start = fromLocalInput($('search-start').value);
  if (!start) return null;
  return {
    start,
    end: addMinutes(start, Number($('search-duration').value)),
    participants: Number($('search-participants').value) || 1,
    equipment: [...document.querySelectorAll('#search-equipment input:checked')].map((input) => input.value),
  };
}

async function search() {
  const out = $('search-results');
  const criteria = searchCriteria();
  if (!criteria) {
    out.replaceChildren(muted('Alege ora de început.'));
    return;
  }

  const entry = await api.reservations.available({
    startsAt: toIsoWithOffset(criteria.start),
    endsAt: toIsoWithOffset(criteria.end),
    participants: criteria.participants,
    equipment: criteria.equipment,
  });
  if (!entry.ok) {
    showResponse($('student-response'), entry);
    out.replaceChildren(muted(describe(entry)));
    return;
  }
  if (entry.data.length === 0) {
    out.replaceChildren(muted('Nicio sală liberă pentru criteriile alese.'));
    return;
  }

  out.replaceChildren(h('table', {},
    tableHead(['Sală', 'Tip', 'Capacitate', 'Dotări', '']),
    h('tbody', {}, ...entry.data.map((space) => h('tr', {},
      h('td', {}, `${space.name} (${space.spaceId})`),
      h('td', {}, space.type === 'Group' ? 'grup' : 'individuală'),
      h('td', {}, space.capacity),
      h('td', {}, space.equipment.join(', ') || '—'),
      h('td', {}, h('button', { onclick: () => reserve(space, criteria) }, `Rezervă pentru ${studentId()}`)))))));
}

async function reserve(space, criteria) {
  const entry = await api.reservations.create({
    studentId: studentId(),
    spaceId: space.spaceId,
    startsAt: toIsoWithOffset(criteria.start),
    endsAt: toIsoWithOffset(criteria.end),
    participants: criteria.participants,
    requiredEquipment: criteria.equipment,
  });
  showResponse($('student-response'), entry);
  await Promise.all([loadStudent(), search()]);
}

function setupStudent() {
  const duration = $('search-duration');
  for (let minutes = 30; minutes <= 240; minutes += 30) {
    duration.append(h('option', { value: String(minutes), selected: minutes === 60 },
      minutes < 60 ? `${minutes} min` : `${minutes / 60} h`));
  }
  $('search-equipment').replaceChildren(...EQUIPMENT.map(([value, label]) =>
    h('label', { class: 'inline' }, h('input', { type: 'checkbox', value }), label)));

  $('student-load').addEventListener('click', () => loadStudent());
  $('student-id').addEventListener('keydown', (event) => { if (event.key === 'Enter') loadStudent(); });
  $('search-run').addEventListener('click', search);
}

// ---------------------------------------------------------------------------
// Bibliotecar
// ---------------------------------------------------------------------------

async function loadPending({ silent = false } = {}) {
  const out = $('pending');
  const entry = await api.approvals.pending({ silent });
  if (!entry.ok) {
    out.replaceChildren(muted(describe(entry)));
    return;
  }
  if (entry.data.length === 0) {
    out.replaceChildren(muted('Nicio cerere în așteptare.'));
    return;
  }

  out.replaceChildren(h('table', {},
    tableHead(['Interval', 'Student', 'Sală', 'Durată', 'Cerută la', '']),
    h('tbody', {}, ...entry.data.map((request) => h('tr', {},
      h('td', {}, formatInterval(request.startsAt, request.endsAt)),
      h('td', {}, request.studentId),
      h('td', {}, `${request.spaceId} (${request.spaceType})`),
      h('td', {}, `${Math.round((new Date(request.endsAt) - new Date(request.startsAt)) / 60_000)} min`),
      h('td', {}, formatDateTime(request.requestedAt)),
      h('td', {}, h('button', { onclick: () => approve(request) }, 'Aprobă')))))));
}

async function approve(request) {
  showResponse($('librarian-response'), await api.approvals.approve(request.reservationId, $('librarian-id').value.trim()));
  await loadPending();
}

function setupLibrarian() {
  $('librarian-load').addEventListener('click', () => loadPending());
}

// ---------------------------------------------------------------------------
// Scenarii
// ---------------------------------------------------------------------------

function selectedScenarios() {
  const ids = new Set([...document.querySelectorAll('#scenario-list input:checked')].map((input) => input.value));
  return scenarios.filter((scenario) => ids.has(scenario.id));
}

function setRunning(running) {
  $('scenario-run').disabled = running;
  $('scenario-run-auto').disabled = running;
  $('scenario-stop').disabled = !running;
}

async function run(list) {
  if (state.controls || list.length === 0) return;

  const controls = createControls({
    showTab,
    banner: $('manual-banner'),
    setStudent: (id) => {
      $('student-id').value = id;
      loadStudent({ silent: true });
    },
  });
  controls.stepByStep = $('scenario-step').checked;
  state.controls = controls;
  setRunning(true);
  $('scenario-summary').textContent = `Rulează ${list.length} scenarii…`;

  try {
    const { passed, failed } = await runScenarios(list, $('scenario-output'), controls);
    $('scenario-summary').textContent = `${passed} trecute, ${failed} eșuate.`;
  } finally {
    state.controls = null;
    setRunning(false);
    refreshClock();
  }
}

function setupScenarios() {
  $('scenario-list').replaceChildren(...scenarios.map((scenario) => h('label', { class: 'scenario' },
    h('input', { type: 'checkbox', value: scenario.id, checked: scenario.mode === 'auto' }),
    h('span', { class: `badge mode-${scenario.mode}` }, scenario.mode === 'auto' ? 'automat' : 'mixt'),
    h('strong', {}, scenario.title),
    h('small', {}, scenario.description))));

  $('scenario-run').addEventListener('click', () => run(selectedScenarios()));
  $('scenario-run-auto').addEventListener('click', () => run(scenarios.filter((scenario) => scenario.mode === 'auto')));
  $('scenario-stop').addEventListener('click', () => state.controls?.stop());
}

// ---------------------------------------------------------------------------
// Jurnalul cererilor și setările
// ---------------------------------------------------------------------------

function setupLog() {
  onRequest((entry) => {
    const list = $('log-list');
    list.prepend(h('details', { class: entry.ok ? 'ok' : 'fail' },
      h('summary', {}, `${entry.at.toLocaleTimeString('ro-RO')}  ${SERVICES[entry.service]}  ${entry.method} ${entry.path} → `
        + `${entry.error ? 'fără răspuns' : entry.status} (${entry.ms} ms)`),
      entry.requestBody === null ? null : h('pre', {}, `Cerere:\n${json(entry.requestBody)}`),
      h('pre', {}, entry.error ?? `Răspuns:\n${entry.data === null ? '(gol)' : json(entry.data)}`)));
    while (list.children.length > LOG_LIMIT) list.lastElementChild.remove();
  });
  $('log-clear').addEventListener('click', () => $('log-list').replaceChildren());
}

function renderSettings() {
  $('settings-fields').replaceChildren(...Object.keys(SERVICES).map((service) => h('label', {},
    SERVICES[service], h('input', { 'data-service': service, value: config[service], size: 28 }))));
}

function setupSettings() {
  renderSettings();
  $('settings-save').addEventListener('click', () => {
    const values = {};
    for (const input of document.querySelectorAll('#settings-fields input')) values[input.dataset.service] = input.value.trim();
    saveConfig(values);
    refreshClock();
  });
  $('settings-reset').addEventListener('click', () => {
    resetConfig();
    renderSettings();
    refreshClock();
  });
}

// ---------------------------------------------------------------------------
// Pornire
// ---------------------------------------------------------------------------

setupTabs();
setupClock();
setupStudent();
setupLibrarian();
setupScenarios();
setupLog();
setupSettings();

await refreshClock();
$('clock-input').value = toLocalInput(state.now ?? new Date());
$('search-start').value = toLocalInput(defaultSearchStart());
loadStudent({ silent: true });

window.setInterval(() => {
  if (state.activeTab === 'student' && $('student-auto').checked) loadStudent({ silent: true });
  if (state.activeTab === 'librarian' && $('librarian-auto').checked) loadPending({ silent: true });
}, REFRESH_MS);
window.setInterval(refreshClock, CLOCK_REFRESH_MS);
