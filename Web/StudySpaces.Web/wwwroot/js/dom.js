import { describe } from './api.js';

/** Construiește un element: h('button', { class: 'x', onclick: f }, 'text', copil, ...). */
export function h(tag, props = {}, ...children) {
  const element = document.createElement(tag);
  for (const [key, value] of Object.entries(props ?? {})) {
    if (value === undefined || value === null || value === false) continue;
    if (key.startsWith('on')) element.addEventListener(key.slice(2).toLowerCase(), value);
    else if (key === 'class') element.className = value;
    else if (key in element && typeof value !== 'string') element[key] = value;
    else element.setAttribute(key, value === true ? '' : value);
  }
  for (const child of children.flat()) {
    if (child === null || child === undefined || child === false) continue;
    element.append(child instanceof Node ? child : String(child));
  }
  return element;
}

export const json = (value) => JSON.stringify(value, null, 2);

export function tableHead(titles) {
  return h('thead', {}, h('tr', {}, ...titles.map((title) => h('th', {}, title))));
}

export function statusBadge(status) {
  return h('span', { class: `badge status-${status}` }, status);
}

export const muted = (text) => h('p', { class: 'muted' }, text);

/** Afișează un răspuns: cererea, statusul, mesajele de eroare și corpul JSON. */
export function showResponse(container, entry) {
  container.replaceChildren(
    h('div', { class: entry.ok ? 'ok' : 'fail' },
      `${entry.method} ${entry.path} → ${entry.error ? 'fără răspuns' : entry.status} (${entry.ms} ms)`),
    entry.ok ? null : h('p', {}, describe(entry)),
    entry.data === null ? null : h('pre', {}, json(entry.data)),
  );
}
