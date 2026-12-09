// Scenariile de test. Fiecare scenariu e o funcție care folosește un "context" cu pași (step),
// verificări (expect), așteptări (waitFor) și pași manuali (manual). Automate: rulează singure.
// Mixte: se opresc la pașii ✋ și așteaptă să faci tu acțiunea în interfață.

import { api, describe } from './api.js';
import { h } from './dom.js';
import { addMinutes, formatDateTime, formatInterval, sleep, toIsoWithOffset } from './time.js';

const TAB_NAMES = { student: 'Student', librarian: 'Bibliotecar' };

class StoppedError extends Error {
  constructor() {
    super('Oprit de utilizator');
  }
}

/** Starea unei rulări: oprire, mod pas-cu-pas și legăturile cu interfața (tab-uri, bannerul pașilor manuali). */
export function createControls({ showTab, banner, setStudent }) {
  const stopListeners = new Set();
  return {
    stopped: false,
    stepByStep: false,
    showTab,
    banner,
    setStudent,
    stop() {
      this.stopped = true;
      for (const listener of stopListeners) listener();
      stopListeners.clear();
    },
    onStop(listener) {
      stopListeners.add(listener);
    },
  };
}

const icon = (symbol) => h('span', { class: 'icon' }, symbol);

function setState(item, state, symbol) {
  item.className = `step ${state}`;
  item.querySelector('.icon').textContent = symbol;
}

class ScenarioContext {
  constructor(list, controls) {
    this.list = list;
    this.controls = controls;
  }

  checkStopped() {
    if (this.controls.stopped) throw new StoppedError();
  }

  /** Un pas: apare în listă cu ⏳, apoi ✓ sau ✗ (cu motivul). */
  async step(title, action) {
    this.checkStopped();
    const item = h('li', { class: 'step running' }, icon('⏳'), h('span', {}, title));
    this.list.append(item);
    try {
      if (this.controls.stepByStep) await this.pauseBefore(item);
      const value = await action();
      setState(item, 'ok', '✓');
      return value;
    } catch (error) {
      setState(item, 'fail', '✗');
      if (!(error instanceof StoppedError)) item.append(h('div', { class: 'detail' }, error.message));
      throw error;
    }
  }

  note(text) {
    this.list.append(h('li', { class: 'step note' }, icon('ℹ'), h('span', {}, text)));
  }

  expect(condition, message) {
    if (!condition) throw new Error(message);
  }

  expectStatus(entry, ...expected) {
    if (!expected.includes(entry.status)) {
      throw new Error(`Așteptat ${expected.join(' sau ')}, primit ${describe(entry)}`);
    }
  }

  /** Repetă `probe` până întoarce o valoare (evenimentele ajung asincron) sau expiră timpul. */
  async waitFor(probe, description, timeoutMs = 15_000) {
    const deadline = Date.now() + timeoutMs;
    for (;;) {
      this.checkStopped();
      const value = await probe();
      if (value) return value;
      if (Date.now() > deadline) {
        const what = typeof description === 'function' ? description() : description;
        throw new Error(`Timp expirat după ${timeoutMs / 1000} s așteptând ${what}`);
      }
      await sleep(500);
    }
  }

  /** Un pas pe care îl faci tu. Continuă la click pe "Am făcut" sau singur, când `until` detectează rezultatul. */
  async manual(instruction, { tab, until } = {}) {
    this.checkStopped();
    const item = h('li', { class: 'step manual' }, icon('✋'), h('span', {}, instruction));
    this.list.append(item);

    let done = false;
    const banner = this.controls.banner;
    banner.replaceChildren(
      h('strong', {}, '✋ Pas manual: '),
      h('span', {}, instruction),
      tab ? h('button', { class: 'secondary', onclick: () => this.controls.showTab(tab) }, `Deschide ${TAB_NAMES[tab]}`) : null,
      h('button', { onclick: () => { done = true; } }, 'Am făcut, continuă'),
      until ? h('small', {}, 'Continui singur când văd rezultatul.') : null,
    );
    banner.hidden = false;

    try {
      for (;;) {
        this.checkStopped();
        if (done || (until && await until())) break;
        await sleep(1000);
      }
      setState(item, 'ok', '✓');
    } catch (error) {
      setState(item, 'fail', '✗');
      throw error;
    } finally {
      banner.hidden = true;
      banner.replaceChildren();
    }
  }

  async pauseBefore(item) {
    const button = h('button', { class: 'small' }, '▶ Rulează pasul');
    item.append(button);
    await new Promise((resolve) => {
      button.addEventListener('click', resolve, { once: true });
      this.controls.onStop(resolve);
    });
    button.remove();
    this.checkStopped();
  }
}

/** Rulează scenariile pe rând; fiecare își afișează pașii în `container`. */
export async function runScenarios(list, container, controls) {
  container.replaceChildren();
  let passed = 0;
  let failed = 0;

  for (const scenario of list) {
    if (controls.stopped) break;
    const steps = h('ol', { class: 'steps' });
    const badge = h('span', { class: 'badge running' }, 'rulează');
    container.append(h('section', { class: 'scenario-run' }, h('h3', {}, scenario.title, ' ', badge), steps));

    try {
      await scenario.run(new ScenarioContext(steps, controls));
      badge.className = 'badge ok';
      badge.textContent = 'trecut';
      passed += 1;
    } catch (error) {
      const stopped = error instanceof StoppedError;
      badge.className = `badge ${stopped ? 'stopped' : 'fail'}`;
      badge.textContent = stopped ? 'oprit' : 'eșuat';
      failed += 1;
    }
  }

  return { passed, failed };
}

// ---------------------------------------------------------------------------
// Ajutoare comune scenariilor
// ---------------------------------------------------------------------------

const randomInt = (min, max) => min + Math.floor(Math.random() * (max - min + 1));
const sameId = (a, b) => String(a).toLowerCase() === String(b).toLowerCase();

/** Un număr matricol nou la fiecare rulare, ca limitele zilnice să nu se adune între rulări. */
const newStudent = () => `LM${randomInt(10000, 89999)}`;

/** Ora API-ului (poate fi simulată), nu a browserului. */
async function apiNow() {
  const entry = await api.clock.get('reservations', { silent: true });
  return entry.ok ? new Date(entry.data.now) : new Date();
}

/** Alege la întâmplare un interval în zilele următoare, până găsește o sală liberă de tipul cerut. */
function findFreeSlot(ctx, { type, minutes, participants = 1, equipment = [] }) {
  const kind = type === 'Group' ? 'de grup' : 'individuală';
  return ctx.step(`Caut o sală ${kind} liberă pentru ${minutes} min`, async () => {
    const now = await apiNow();
    for (let attempt = 0; attempt < 25; attempt += 1) {
      const start = new Date(now);
      start.setDate(start.getDate() + randomInt(1, 6));
      start.setHours(randomInt(8, 18), randomInt(0, 1) * 30, 0, 0);
      const end = addMinutes(start, minutes);
      const entry = await api.reservations.available(
        { startsAt: toIsoWithOffset(start), endsAt: toIsoWithOffset(end), participants, equipment },
        { silent: true });
      if (!entry.ok) throw new Error(`Căutarea a eșuat: ${describe(entry)}`);
      const space = entry.data.find((candidate) => candidate.type === type);
      if (space) return { space, start, end };
    }
    throw new Error('N-am găsit nicio sală liberă după 25 de încercări.');
  });
}

function createReservation(student, slot, participants = 1, equipment = []) {
  return api.reservations.create({
    studentId: student,
    spaceId: slot.space.spaceId,
    startsAt: toIsoWithOffset(slot.start),
    endsAt: toIsoWithOffset(slot.end),
    participants,
    requiredEquipment: equipment,
  });
}

function reserve(ctx, student, slot, participants = 1) {
  return ctx.step(`${student} rezervă ${slot.space.spaceId}, ${formatInterval(slot.start, slot.end)} → 201`, async () => {
    const entry = await createReservation(student, slot, participants);
    ctx.expectStatus(entry, 201);
    return entry.data;
  });
}

async function hasStatus(reservationId, status) {
  const entry = await api.reservations.get(reservationId, { silent: true });
  return entry.ok && entry.data.status === status;
}

function waitForStatus(ctx, reservationId, status) {
  let seen = '—';
  return ctx.step(`Rezervări: statusul devine ${status}`, () => ctx.waitFor(async () => {
    const entry = await api.reservations.get(reservationId, { silent: true });
    if (entry.ok) seen = entry.data.status;
    return entry.ok && entry.data.status === status ? entry.data : null;
  }, () => `statusul ${status} (ultimul văzut: ${seen})`));
}

function waitForAttendance(ctx, student, reservationId) {
  return ctx.step('Utilizare: prezența așteptată apare', () => ctx.waitFor(async () => {
    const entry = await api.usage.attendances(student, { silent: true });
    return entry.ok ? entry.data.find((row) => sameId(row.reservationId, reservationId)) ?? null : null;
  }, 'prezența în Utilizare'));
}

function waitForPending(ctx, reservationId) {
  return ctx.step('Aprobări: cererea apare în lista bibliotecarului', () => ctx.waitFor(async () => {
    const entry = await api.approvals.pending({ silent: true });
    return entry.ok ? entry.data.find((row) => sameId(row.reservationId, reservationId)) ?? null : null;
  }, 'cererea în lista de aprobat'));
}

function setClock(ctx, date, why) {
  return ctx.step(`Ceasul simulat → ${formatDateTime(date)} (${why})`, async () => {
    const results = await api.clock.setAll(toIsoWithOffset(date));
    const failed = results.filter((entry) => !entry.ok);
    if (failed.length > 0) throw new Error(failed.map(describe).join('; '));
  });
}

async function resetClock(ctx) {
  await api.clock.resetAll();
  ctx.note('Ceasul a revenit la ora reală.');
}

/** Sală individuală, 1 oră: confirmată automat și cunoscută de Utilizare. */
async function confirmedReservation(ctx, student) {
  const slot = await findFreeSlot(ctx, { type: 'Individual', minutes: 60 });
  const reservation = await reserve(ctx, student, slot);
  await waitForStatus(ctx, reservation.reservationId, 'Confirmed');
  await waitForAttendance(ctx, student, reservation.reservationId);
  return { slot, reservation };
}

function checkIn(ctx, title, reservationId, student, ...expected) {
  return ctx.step(title, async () => ctx.expectStatus(await api.usage.checkIn(reservationId, student), ...expected));
}

// ---------------------------------------------------------------------------
// Scenariile
// ---------------------------------------------------------------------------

export const scenarios = [
  {
    id: 'auto-confirm',
    mode: 'auto',
    title: 'Confirmare automată',
    description: 'Sală individuală, 1 oră: Aprobări confirmă singur, Rezervări trece în Confirmed, Utilizare primește prezența.',
    async run(ctx) {
      await confirmedReservation(ctx, newStudent());
    },
  },
  {
    id: 'librarian-approval',
    mode: 'auto',
    title: 'Aprobare de către bibliotecar',
    description: 'Sală de grup, 3 ore: cererea ajunge la bibliotecar, B-01 o aprobă, rezervarea devine Confirmed.',
    async run(ctx) {
      const student = newStudent();
      const slot = await findFreeSlot(ctx, { type: 'Group', minutes: 180, participants: 2 });
      const reservation = await reserve(ctx, student, slot, 2);
      await waitForStatus(ctx, reservation.reservationId, 'PendingApproval');
      await waitForPending(ctx, reservation.reservationId);
      await ctx.step('B-01 aprobă → 200', async () =>
        ctx.expectStatus(await api.approvals.approve(reservation.reservationId, 'B-01'), 200));
      await waitForStatus(ctx, reservation.reservationId, 'Confirmed');
      await waitForAttendance(ctx, student, reservation.reservationId);
    },
  },
  {
    id: 'librarian-approval-you',
    mode: 'mixt',
    title: 'Aprobare făcută de tine',
    description: 'Ca mai sus, dar aprobi tu cererea din tab-ul Bibliotecar.',
    async run(ctx) {
      const student = newStudent();
      const slot = await findFreeSlot(ctx, { type: 'Group', minutes: 180, participants: 2 });
      const reservation = await reserve(ctx, student, slot, 2);
      await waitForStatus(ctx, reservation.reservationId, 'PendingApproval');
      await waitForPending(ctx, reservation.reservationId);
      await ctx.manual(
        `Aprobă cererea lui ${student} (sala ${slot.space.spaceId}, ${formatInterval(slot.start, slot.end)}) din tab-ul Bibliotecar.`,
        { tab: 'librarian', until: () => hasStatus(reservation.reservationId, 'Confirmed') });
      await waitForStatus(ctx, reservation.reservationId, 'Confirmed');
    },
  },
  {
    id: 'check-in',
    mode: 'auto',
    title: 'Check-in la timp',
    description: 'Rezervare confirmată, ceasul mutat cu 5 minute înainte de început, check-in reușit, rezervarea devine Used.',
    async run(ctx) {
      const student = newStudent();
      const { slot, reservation } = await confirmedReservation(ctx, student);
      try {
        await setClock(ctx, addMinutes(slot.start, -5), 'cu 5 minute înainte de început');
        await checkIn(ctx, 'Check-in → 200', reservation.reservationId, student, 200);
        await waitForStatus(ctx, reservation.reservationId, 'Used');
      } finally {
        await resetClock(ctx);
      }
    },
  },
  {
    id: 'check-in-refused',
    mode: 'auto',
    title: 'Check-in refuzat',
    description: 'Prea devreme (422), alt student (403), de două ori (409), prea târziu (422).',
    async run(ctx) {
      const student = newStudent();
      const { slot, reservation } = await confirmedReservation(ctx, student);
      try {
        await setClock(ctx, addMinutes(slot.start, -60), 'cu o oră înainte de început');
        await checkIn(ctx, 'Prea devreme → 422', reservation.reservationId, student, 422);

        await setClock(ctx, addMinutes(slot.start, -5), 'cu 5 minute înainte de început');
        await checkIn(ctx, 'Alt student → 403', reservation.reservationId, newStudent(), 403);
        await checkIn(ctx, 'Titularul → 200', reservation.reservationId, student, 200);
        await checkIn(ctx, 'A doua oară → 409', reservation.reservationId, student, 409);

        const lateStudent = newStudent();
        const late = await confirmedReservation(ctx, lateStudent);
        await setClock(ctx, addMinutes(late.slot.start, 20), '20 de minute după început');
        await checkIn(ctx, 'Prea târziu → 422', late.reservation.reservationId, lateStudent, 422);
      } finally {
        await resetClock(ctx);
      }
    },
  },
  {
    id: 'check-in-you',
    mode: 'mixt',
    title: 'Check-in făcut de tine',
    description: 'Scenariul pregătește o rezervare confirmată și mută ceasul; tu apeși Check-in în tab-ul Student.',
    async run(ctx) {
      const student = newStudent();
      const { slot, reservation } = await confirmedReservation(ctx, student);
      try {
        await setClock(ctx, addMinutes(slot.start, -5), 'cu 5 minute înainte de început');
        ctx.controls.setStudent(student);
        await ctx.manual(
          `În tab-ul Student (studentul ${student} e deja încărcat), apasă Check-in la rezervarea din ${formatInterval(slot.start, slot.end)}.`,
          { tab: 'student', until: () => hasStatus(reservation.reservationId, 'Used') });
        await waitForStatus(ctx, reservation.reservationId, 'Used');
      } finally {
        await resetClock(ctx);
      }
    },
  },
  {
    id: 'rejected',
    mode: 'auto',
    title: 'Cereri respinse',
    description: 'Date greșite (400), două persoane într-o sală individuală (422), interval deja ocupat (409).',
    async run(ctx) {
      await ctx.step('Date greșite în toate câmpurile → 400', async () => ctx.expectStatus(
        await api.reservations.create({
          studentId: 'x', spaceId: 'sala', startsAt: 'mâine', endsAt: '', participants: 0, requiredEquipment: ['Imprimantă'],
        }), 400));

      const slot = await findFreeSlot(ctx, { type: 'Individual', minutes: 60 });
      await ctx.step('Două persoane într-o sală individuală → 422', async () =>
        ctx.expectStatus(await createReservation(newStudent(), slot, 2), 422));
      await reserve(ctx, newStudent(), slot);
      await ctx.step('Alt student, același interval → 409', async () =>
        ctx.expectStatus(await createReservation(newStudent(), slot), 409));
    },
  },
  {
    id: 'blocked',
    mode: 'auto',
    title: 'Student blocat',
    description: 'LM99999 e blocat de scriptul SQL pentru 7 zile de la crearea bazei. Dacă baza e mai veche, recreează volumul (docker compose down -v).',
    async run(ctx) {
      const slot = await findFreeSlot(ctx, { type: 'Individual', minutes: 60 });
      await ctx.step('LM99999 rezervă → 403', async () =>
        ctx.expectStatus(await createReservation('LM99999', slot), 403));
    },
  },
  {
    id: 'concurrency',
    mode: 'auto',
    title: 'Două rezervări simultane',
    description: 'Două cereri trimise în același timp pentru același interval: exact una reușește.',
    async run(ctx) {
      const slot = await findFreeSlot(ctx, { type: 'Individual', minutes: 60 });
      const [first, second] = await ctx.step('Trimit două cereri în același timp', () =>
        Promise.all([createReservation(newStudent(), slot), createReservation(newStudent(), slot)]));
      await ctx.step('Una primește 201, cealaltă 409', () => {
        const statuses = [first.status, second.status].sort();
        ctx.expect(statuses[0] === 201 && statuses[1] === 409, `Primit ${first.status} și ${second.status}`);
      });
    },
  },
  {
    id: 'idempotency',
    mode: 'auto',
    title: 'Evenimente duplicate și întârziate',
    description: 'După confirmare: un ReservationConfirmed duplicat și un ApprovalRequested întârziat nu schimbă nimic.',
    async run(ctx) {
      const student = newStudent();
      const { reservation } = await confirmedReservation(ctx, student);
      const id = reservation.reservationId;
      await ctx.step('Trimit din nou ReservationConfirmed (duplicat)', async () =>
        ctx.expectStatus(await api.reservations.devEvent('reservation-confirmed', id), 202));
      await ctx.step('Trimit un ApprovalRequested întârziat', async () =>
        ctx.expectStatus(await api.reservations.devEvent('approval-requested', id), 202));
      await ctx.step('Aștept procesarea (3 s)', () => sleep(3000));
      await ctx.step('Statusul a rămas Confirmed', async () =>
        ctx.expect(await hasStatus(id, 'Confirmed'), 'Statusul s-a schimbat'));
      await ctx.step('Utilizare are o singură prezență pentru rezervare', async () => {
        const entry = await api.usage.attendances(student, { silent: true });
        const count = entry.ok ? entry.data.filter((row) => sameId(row.reservationId, id)).length : -1;
        ctx.expect(count === 1, `Găsite ${count} prezențe`);
      });
    },
  },
];
