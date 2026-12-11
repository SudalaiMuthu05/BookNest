export const byId = id => document.getElementById(id);
export function el(tag, value, className) {
    const node = document.createElement(tag);
    if (value !== undefined && value !== null) node.textContent = value;
    if (className) node.className = className;
    return node;
}
export function button(label, click, secondary = false) {
    const node = el('button', label, secondary ? 'secondary' : '');
    node.type = 'button';
    node.addEventListener('click', click);
    return node;
}
export function badge(text, tone = '') { return el('span', text, 'badge ' + tone); }
export const money = value => new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' }).format(value);
export const day = value => value ? new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value)) : '—';
export const timestamp = value => value ? new Intl.DateTimeFormat('en-IN', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Kolkata' }).format(new Date(value)) : '—';

export function table(headers, rows) {
    if (!rows.length) return el('p', 'No matching records.', 'empty');
    const wrap = el('div', null, 'table-wrap');
    wrap.tabIndex = 0;
    wrap.setAttribute('role', 'region');
    wrap.setAttribute('aria-label', 'Data table');
    const grid = el('table');
    const head = grid.createTHead().insertRow();
    headers.forEach(label => {
        const th = el('th', label);
        th.scope = 'col';
        head.append(th);
    });
    const body = grid.createTBody();
    for (const row of rows) {
        const tr = body.insertRow();
        for (const item of row) {
            const td = tr.insertCell();
            if (item instanceof Node) td.append(item);
            else td.textContent = item ?? '—';
        }
    }
    wrap.append(grid);
    return wrap;
}

export function actions(...controls) {
    const box = el('div', null, 'actions');
    box.append(...controls);
    return box;
}

let toastTimer;
export function toast(message) {
    const node = byId('toast');
    node.textContent = message;
    node.classList.add('visible');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => node.classList.remove('visible'), 3500);
}

export function editor(title, fields, values, submit) {
    const dialog = byId('editor');
    byId('editor-title').textContent = title;
    const container = byId('fields');
    const error = byId('form-error');
    const form = byId('edit-form');
    container.replaceChildren();
    error.textContent = '';
    for (const [name, label, type = 'text', required = true] of fields) {
        const field = el('label', label);
        const input = el(type === 'textarea' ? 'textarea' : 'input');
        input.name = name;
        if (type !== 'textarea') input.type = type;
        input.required = required;
        if (type === 'number') { input.step = name === 'price' ? '.01' : '1'; input.min = name === 'price' ? '.01' : '0'; }
        input.value = values?.[name] ?? '';
        field.append(input);
        container.append(field);
    }
    byId('close-dialog').onclick = () => dialog.close();
    form.onsubmit = async event => {
        event.preventDefault();
        const save = form.querySelector('[type=submit]');
        save.disabled = true;
        error.textContent = '';
        try {
            const data = Object.fromEntries(new FormData(form));
            for (const [name, , type, required = true] of fields) {
                if (type === 'number') data[name] = Number(data[name]);
                else if (!required && data[name] === '') data[name] = null;
            }
            await submit(data);
            dialog.close();
        } catch (failure) { error.textContent = failure.message; }
        finally { save.disabled = false; }
    };
    if (!dialog.open) dialog.showModal();
}
