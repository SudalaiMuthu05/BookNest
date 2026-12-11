import { api } from './api.js';
import { byId, el, button, badge, money, day, timestamp, table, actions, toast, editor } from './ui.js';

const passwordToggle = byId('show-password');
if (passwordToggle) passwordToggle.onclick = () => {
    const password = byId('password');
    const reveal = password.type === 'password';
    password.type = reveal ? 'text' : 'password';
    passwordToggle.textContent = reveal ? 'Hide' : 'Show';
    passwordToggle.setAttribute('aria-pressed', String(reveal));
};

const shell = document.querySelector('.shell');
const theme = localStorage.getItem('booknest-theme') ??
    (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
document.documentElement.dataset.theme = theme;

if (shell) start();

function start() {
    const role = shell.dataset.role;
    const admin = role === 'Admin';
    const member = role === 'Teacher' ? 'teachers' : 'students';
    const view = byId('view');
    const catalogue = { q: '', page: 1 };
    const submenu = admin
        ? { dashboard: 'Dashboard', students: 'Students', teachers: 'Teachers', books: 'Books', borrow: 'Borrow requests',
            returns: 'Return requests', history: 'Transactions', wallet: 'Fines & loyalty', reports: 'Defaulter reports', notifications: 'Notification logs' }
        : { dashboard: 'Dashboard', books: 'Browse books', active: 'My borrowings', borrow: 'Borrow requests',
            returns: 'Return requests', history: 'My history', wallet: 'Fine & wallet', recommendations: 'Recommendations',
            profile: 'Profile', notifications: 'Notifications' };
    let controller;
    const chartInstances = [];
    const nav = byId('links');
    for (const [key, label] of Object.entries(submenu)) {
        const link = el('a', label);
        link.href = '#' + key;
        link.dataset.page = key;
        nav.append(link);
    }
    const mobile = matchMedia('(max-width: 860px)');
    function setMenu(open) {
        shell.classList.toggle('menu-open', mobile.matches && open);
        shell.classList.toggle('collapsed', !mobile.matches && !open);
        byId('menu').setAttribute('aria-expanded', String(open));
    }
    setMenu(!mobile.matches);
    mobile.addEventListener('change', () => setMenu(!mobile.matches));
    nav.addEventListener('click', () => { if (mobile.matches) setMenu(false); });
    byId('menu').onclick = () => setMenu(byId('menu').getAttribute('aria-expanded') !== 'true');
    byId('theme').onclick = () => {
        const next = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
        document.documentElement.dataset.theme = next;
        localStorage.setItem('booknest-theme', next);
        if (location.hash === '#dashboard' || !location.hash) load();
    };
    byId('notifications').onclick = () => { location.hash = 'notifications'; };
    byId('global-search').onsubmit = event => {
        event.preventDefault();
        catalogue.q = byId('global-query').value.trim();
        catalogue.page = 1;
        if (location.hash === '#books') load();
        else location.hash = 'books';
    };
    addEventListener('hashchange', load);
    load();

    async function load() {
        controller?.abort();
        for (const chart of chartInstances.splice(0)) chart.destroy();
        controller = new AbortController();
        const { signal } = controller;
        const key = Object.hasOwn(submenu, location.hash.slice(1)) ? location.hash.slice(1) : 'dashboard';
        byId('section').textContent = submenu[key];
        for (const link of nav.children) {
            if (link.dataset.page === key) link.setAttribute('aria-current', 'page');
            else link.removeAttribute('aria-current');
        }
        view.replaceChildren(el('p', 'Loading…', 'skeleton'));
        try {
            const pages = { dashboard, books, students: () => people('students', signal), teachers: () => people('teachers', signal),
                borrow: () => requests('borrow', signal), returns: () => requests('returns', signal),
                history: () => loans(false, signal), active: () => loans(true, signal), wallet, reports, profile,
                notifications, recommendations: recommendationPage };
            const page = await pages[key](signal);
            if (!signal.aborted) view.replaceChildren(page);
        } catch (error) {
            if (!signal.aborted) view.replaceChildren(el('p', error.message, 'error'), button('Try again', load));
        }
    }

    function heading(title, subtitle) {
        const box = el('section', null, 'page');
        box.append(el('h1', title));
        if (subtitle) box.append(el('p', subtitle, 'subtle intro'));
        return box;
    }

    function metrics(items) {
        const grid = el('div', null, 'metrics');
        for (const item of items) {
            const card = el('article', null, 'card statistic');
            const currency = /fine|wallet|loyalty|credit/i.test(item.label);
            card.append(el('span', item.label, 'subtle'), el('strong', currency ? money(item.value) : String(item.value)));
            grid.append(card);
        }
        return grid;
    }

    async function dashboard(signal) {
        const data = await api(admin ? 'admin/dashboard' : `${member}/me/dashboard`, 'GET', undefined, signal);
        const box = heading(admin ? 'Library overview' : `Welcome, ${data.profile.name}`,
            admin ? 'Manage circulation, members and catalogue inventory.' :
                `${data.profile.department} · ${data.profile.academicYearOrDesignation}`);
        box.append(metrics(data.metrics));
        if (admin) {
            const shortcuts = actions(...[['Borrow approvals','borrow'], ['Physical returns','returns'], ['Overdue report','reports']]
                .map(([label, path]) => button(label, () => { location.hash = path; }, true)));
            box.append(shortcuts, chartPanel(data.charts), el('h2', 'Recent transactions'), loanTable(data.loans, false));
            const notices = await api('admin/notifications', 'GET', undefined, signal);
            box.append(el('h2', 'Recent notification activity'), notificationTable(notices.slice(0, 5)));
        } else {
            const [recent, returnRequests] = await Promise.all([
                api('recommendations/recently-borrowed', 'GET', undefined, signal),
                api('returns/requests/me', 'GET', undefined, signal)
            ]);
            box.append(walletCard(data.profile), el('h2', 'Current loans and due dates'),
                loanTable(data.loans, true, returnRequests), el('h2', 'Recently borrowed'), loanTable(recent, false));
        }
        box.append(el('h2', 'New arrivals'), cardGrid(data.newArrivals));
        if (!admin) {
            const recommendation = el('section');
            box.append(recommendation);
            fillRecommendations(recommendation, signal);
        }
        return box;
    }

    function chartPanel(charts) {
        const panel = el('section');
        panel.append(el('h2', 'Circulation analytics'));
        const grid = el('div', null, 'chart-grid');
        for (const [title, values] of Object.entries(charts)) {
            const card = el('article', null, 'card');
            card.append(el('h3', title));
            const max = Math.max(1, ...values.map(item => item.value));
            if (!values.length) card.append(el('p', 'No activity yet.', 'subtle'));
            if (values.length && globalThis.Chart) {
                const chartHost = el('div', null, 'chart-host');
                const canvas = el('canvas');
                canvas.setAttribute('role', 'img');
                canvas.setAttribute('aria-label', values.map(item => `${item.label}: ${item.value}`).join(', '));
                chartHost.append(canvas);
                card.append(chartHost);
                requestAnimationFrame(() => {
                    if (!canvas.isConnected) return;
                    const ink = getComputedStyle(document.documentElement).getPropertyValue('--ink').trim();
                    chartInstances.push(new globalThis.Chart(canvas, {
                        type: 'bar',
                        data: { labels: values.map(item => item.label),
                            datasets: [{ label: title, data: values.map(item => item.value), backgroundColor: '#5e84ef', borderRadius: 5 }] },
                        options: { responsive: true, maintainAspectRatio: false, color: ink,
                            animation: !matchMedia('(prefers-reduced-motion: reduce)').matches,
                            plugins: { legend: { display: false } },
                            scales: { x: { ticks: { color: ink } }, y: { beginAtZero: true, ticks: { color: ink } } } }
                    }));
                });
            }
            for (const value of values) {
                const row = el('div', null, 'chart-row');
                const track = el('meter');
                track.min = 0;
                track.max = max;
                track.value = value.value;
                track.setAttribute('aria-label', value.label);
                track.title = `${value.label}: ${value.value}`;
                row.append(el('span', value.label), track, el('strong', /fine|reward/i.test(title) ? money(value.value) : value.value));
                card.append(row);
            }
            grid.append(card);
        }
        panel.append(grid);
        return panel;
    }

    function walletCard(profile) {
        const card = el('section', null, 'card wallet');
        const progress = el('progress');
        progress.max = 5;
        progress.value = Math.min(5, profile.onTimeReturns);
        progress.setAttribute('aria-label', 'Progress toward loyalty eligibility');
        const eligible = profile.onTimeReturns >= 5;
        card.append(el('h2', 'Loyalty wallet'), el('strong', money(profile.walletBalance)),
            el('p', eligible ? 'Eligible for ₹100 on your next punctual return.' :
                `${profile.onTimeReturns} of 5 punctual returns completed.`), progress);
        return card;
    }

    function cardGrid(books, reasons = {}) {
        const grid = el('div', null, 'books');
        if (!books.length) grid.append(el('p', 'No books matched your filters.', 'empty'));
        for (const book of books) {
            const card = el('article', null, 'card book');
            const cover = el('div', book.category, 'cover');
            cover.setAttribute('aria-hidden', 'true');
            card.append(cover, el('h3', book.title), el('p', book.author, 'subtle'),
                badge(book.isActive ? `${book.availableCopies} available` : 'Inactive', book.availableCopies > 0 ? 'good' : 'warn'));
            if (reasons[book.id]) card.append(el('p', reasons[book.id], 'reason'));
            const controls = actions(button('Details', () => details(book), true));
            if (!admin) {
                const request = button('Request borrow', () => run('borrow/requests', 'POST', { bookId: book.id }, 'Borrow request submitted.'));
                request.disabled = !book.isActive || book.availableCopies === 0;
                controls.append(request);
            } else controls.append(button('Edit', () => bookEditor(book), true),
                button(book.isActive ? 'Deactivate' : 'Activate', () => {
                    if (confirm('Change this title’s catalogue status?'))
                        run(`books/${book.id}/status`, 'PATCH', { isActive: !book.isActive }, 'Catalogue status updated.');
                }, true));
            card.append(controls);
            grid.append(card);
        }
        return grid;
    }

    async function details(book) {
        try {
            const item = await api(`books/${book.id}`);
            const dialog = el('dialog', null, 'book-detail');
            dialog.setAttribute('aria-label', item.title);
            const close = button('Close', () => dialog.close(), true);
            dialog.append(el('h2', item.title), el('p', item.author, 'subtle'), el('p', item.description || 'No description available.'),
                el('p', `ISBN: ${item.isbn} · ${item.category} · ${item.department}`),
                el('p', `${item.availableCopies} of ${item.totalCopies} copies available · ${money(item.price)}`));
            if (!admin && item.availableCopies > 0) dialog.append(button('Request borrow', () => {
                dialog.close();
                run('borrow/requests', 'POST', { bookId: item.id }, 'Borrow request submitted.');
            }));
            dialog.append(close);
            dialog.addEventListener('close', () => dialog.remove(), { once: true });
            document.body.append(dialog);
            dialog.showModal();
        } catch (error) { toast(error.message); }
    }

    const bookFields = [['isbn','ISBN'], ['title','Title'], ['author','Author'], ['category','Category'],
        ['department','Department'], ['description','Description','textarea',false], ['price','Price (₹)','number'], ['totalCopies','Total copies','number']];
    function bookEditor(book) {
        editor(book ? 'Edit book' : 'Add book', bookFields, book, async data => {
            await api(book ? `books/${book.id}` : 'books', book ? 'PUT' : 'POST', data);
            toast('Book saved.');
            load();
        });
    }

    function filter(form, name, label, type, initial, choices) {
        const field = el('label', label);
        const input = el(choices ? 'select' : 'input');
        input.name = name;
        if (choices) {
            for (const [value, text] of choices) {
                const option = el('option', text);
                option.value = value;
                input.append(option);
            }
        } else input.type = type ?? 'text';
        input.value = initial ?? '';
        field.append(input);
        form.append(field);
        return input;
    }

    async function books(signal) {
        const box = heading(admin ? 'Catalogue management' : 'Browse books', 'Search by title, author, category, department or ISBN.');
        const form = el('form', null, 'filters');
        const search = filter(form, 'q', 'Search', 'search', catalogue.q);
        filter(form, 'category', 'Category', 'text', catalogue.category);
        filter(form, 'department', 'Department', 'text', catalogue.department);
        filter(form, 'available', 'Availability', null, catalogue.available, [['','All copies'], ['true','Available only']]);
        filter(form, 'sort', 'Order', null, catalogue.sort, [['','Title'], ['new','Newest first']]);
        const submit = el('button', 'Apply filters');
        form.append(submit);
        if (admin) box.append(button('Add book', () => bookEditor()));
        const results = el('div');
        box.append(form, results);
        let searchRequest;
        let debounce;
        async function refresh() {
            searchRequest?.abort();
            searchRequest = new AbortController();
            const current = searchRequest;
            results.replaceChildren(el('p','Loading catalogue…','skeleton'));
            try {
                const params = new URLSearchParams();
                for (const [key, value] of Object.entries(catalogue)) if (value) params.set(key, value);
                const data = await api('books?' + params, 'GET', undefined, AbortSignal.any([signal, current.signal]));
                if (current.signal.aborted || signal.aborted) return;
                const max = Math.max(1, Math.ceil(data.total / 12));
                const previous = button('Previous', () => { catalogue.page--; refresh(); }, true);
                const next = button('Next', () => { catalogue.page++; refresh(); }, true);
                previous.disabled = catalogue.page <= 1;
                next.disabled = catalogue.page >= max;
                results.replaceChildren(el('p', `${data.total} titles`, 'subtle'), cardGrid(data.items),
                    actions(previous, el('span', `Page ${catalogue.page} of ${max}`), next));
            } catch (error) {
                if (!current.signal.aborted && !signal.aborted) results.replaceChildren(el('p', error.message, 'error'));
            }
        }
        form.onsubmit = event => {
            event.preventDefault();
            Object.assign(catalogue, Object.fromEntries(new FormData(form)), { page: 1 });
            refresh();
        };
        search.oninput = () => {
            clearTimeout(debounce);
            debounce = setTimeout(() => { if (!signal.aborted) form.requestSubmit(); }, 320);
        };
        refresh();
        return box;
    }

    function memberEditor(group, item) {
        const fields = [['username','Username'], ['name','Full name'], ['code', group === 'students' ? 'Register number' : 'Employee ID'],
            ['department','Department'], ['academicYearOrDesignation', group === 'students' ? 'Academic year' : 'Designation'],
            ['email','Email','email',false], ['phone','Phone (+country code)','tel',false]];
        if (group === 'students') fields.push(['section','Section','text',false]);
        if (!item) fields.push(['password','Temporary password','password']);
        editor(item ? 'Edit member' : 'Add member', fields, item, async data => {
            await api(`admin/${group}${item ? '/' + item.id : ''}`, item ? 'PUT' : 'POST', data);
            toast('Member saved.');
            load();
        });
    }

    async function people(group, signal) {
        const box = heading(submenu[group], 'Manage library accounts and review member borrowing records.');
        const form = el('form', null, 'filters');
        const search = filter(form, 'q', 'Name, ID or department', 'search');
        form.append(el('button', 'Search'));
        const list = el('div');
        async function update() {
            try {
                const rows = await api(`admin/${group}?q=${encodeURIComponent(search.value)}`, 'GET', undefined, signal);
                list.replaceChildren(paged(['Name','ID','Department','Active loans','Fine due','Wallet','Status','Actions'],
                    rows.map(row => [row.name, row.code, row.department, row.activeBorrowings,
                        money(Math.max(0, row.totalFine - (row.paidFine ?? 0))), money(row.walletBalance),
                        badge(row.isActive ? 'Active' : 'Inactive', row.isActive ? 'good' : 'warn'),
                        actions(button('Edit', () => memberEditor(group, row), true),
                            button('History', async () => {
                                try {
                                    const data = await api('admin/transactions?userId=' + encodeURIComponent(row.userId));
                                    const dialog = el('dialog');
                                    dialog.setAttribute('aria-label', 'Member borrowing history');
                                    dialog.append(el('h2', row.name), loanTable(data, false),
                                        button('Close', () => dialog.close(), true));
                                    dialog.onclose = () => dialog.remove();
                                    document.body.append(dialog);
                                    dialog.showModal();
                                } catch (error) { toast(error.message); }
                            }, true),
                            button(row.isActive ? 'Deactivate' : 'Activate', () => {
                                if (confirm('Change this account’s access status?'))
                                    run(`admin/${group}/${row.id}/status`, 'PATCH', { isActive: !row.isActive }, 'Account status updated.');
                            }, true))])));
            } catch (error) { if (!signal.aborted) list.replaceChildren(el('p', error.message, 'error')); }
        }
        form.onsubmit = event => { event.preventDefault(); update(); };
        box.append(button('Add member', () => memberEditor(group)), form, list);
        await update();
        return box;
    }

    async function requests(type, signal) {
        const data = await api(`${type}/requests${admin ? '' : '/me'}`, 'GET', undefined, signal);
        const borrowing = type === 'borrow';
        const box = heading(borrowing ? 'Borrow requests' : 'Return requests',
            admin && !borrowing ? 'Confirm each request after receiving the physical book.' : 'Review requests and their current status.');
        box.append(paged(['Book', 'Borrower', 'Requested', 'Status', 'Reason / actions'], data.map(item => {
            let control = item.rejectionReason ?? '—';
            if (admin && item.status === 'Pending') {
                const base = `${type}/requests/${item.id}/`;
                control = actions(button(borrowing ? 'Approve' : 'Confirm return', () => {
                    if (confirm(borrowing ? 'Approve and issue this book?' : 'Confirm physical receipt of this book?'))
                        run(base + (borrowing ? 'approve' : 'confirm'), 'POST', undefined, 'Request processed.');
                }));
                if (borrowing) control.append(button('Reject', () => editor('Reject borrowing request', [['reason','Rejection reason','textarea']],
                    null, async data => { await api(base + 'reject', 'POST', data); toast('Request rejected.'); load(); }), true));
            }
            return [item.title, item.borrower, timestamp(item.requestedAt),
                badge(item.status, item.status === 'Pending' ? 'warn' : item.status === 'Rejected' ? 'bad' : 'good'), control];
        })));
        return box;
    }

    function loanTable(data, actionable, requests = []) {
        const pending = new Set(requests.filter(row => row.status === 'Pending').map(row => row.transactionId));
        const headers = ['Book', ...(admin ? ['Borrower'] : []), 'Borrowed', 'Due', 'Status', 'Overdue days', 'Fine assessed', 'Credit'];
        if (actionable) headers.push('Action');
        const rows = data.map(item => {
            const due = Math.ceil((new Date(item.dueDate + 'T00:00:00+05:30') - new Date()) / 86400000);
            const status = item.classification ?? (item.overdueDays > 0 ? 'Overdue' : due <= 3 ? 'Due soon' : 'On loan');
            const row = [item.title, ...(admin ? [item.borrower] : []), day(item.borrowDate), day(item.dueDate),
                badge(status, item.overdueDays ? 'bad' : status === 'Due soon' ? 'warn' : 'good'),
                item.overdueDays, money(item.fine), money(item.credit)];
            if (actionable) row.push(pending.has(item.id) ? badge('Return pending', 'warn')
                : button('Request return', () => run('returns/requests', 'POST', { transactionId: item.id }, 'Return request submitted.'), true));
            return row;
        });
        return paged(headers, rows);
    }

    async function loans(active, signal) {
        const data = await api(admin ? 'admin/transactions' : active ? 'borrow/active/me' : `${member}/me/history`, 'GET', undefined, signal);
        const requested = active ? await api('returns/requests/me', 'GET', undefined, signal) : [];
        const box = heading(active ? 'My borrowings' : admin ? 'Transactions' : 'My history');
        box.append(loanTable(data, active, requested));
        return box;
    }

    let razorpayLoader;
    function loadRazorpay() {
        if (globalThis.Razorpay) return Promise.resolve(globalThis.Razorpay);
        razorpayLoader ??= new Promise((resolve, reject) => {
            const script = document.createElement('script');
            script.src = 'https://checkout.razorpay.com/v1/checkout.js';
            script.onload = () => globalThis.Razorpay ? resolve(globalThis.Razorpay) : reject(new Error('Razorpay checkout failed to load.'));
            script.onerror = () => { razorpayLoader = null; reject(new Error('Could not load Razorpay checkout. Check your internet connection.')); };
            document.head.append(script);
        });
        return razorpayLoader;
    }

    function paymentTable(data) {
        const headers = [...(admin ? ['Borrower'] : []), 'Order ID', 'Payment ID', 'Amount', 'Status', 'Email', 'Created', 'Paid', 'Note'];
        return paged(headers, data.map(item => [
            ...(admin ? [item.borrower] : []),
            item.orderId,
            item.paymentId ?? '—',
            money(item.amount),
            badge(item.status, item.status === 'Paid' ? 'good' : item.status === 'Failed' ? 'bad' : 'warn'),
            item.emailStatus ? badge(item.emailStatus, item.emailStatus === 'Sent' ? 'good' : item.emailStatus === 'Failed' ? 'bad' : 'warn') : '—',
            timestamp(item.createdAt),
            timestamp(item.paidAt),
            item.failureReason ?? '—'
        ]));
    }

    async function payFine(payButton) {
        payButton.disabled = true;
        try {
            const [Razorpay, order] = await Promise.all([loadRazorpay(), api('payments/razorpay/order', 'POST', {})]);
            const checkout = new Razorpay({
                key: order.keyId,
                amount: order.amountPaise,
                currency: order.currency,
                name: 'BookNest Library',
                description: order.description,
                order_id: order.orderId,
                prefill: { name: order.memberName, email: order.email ?? '', contact: order.phone ?? '' },
                handler: async response => {
                    try {
                        await api('payments/razorpay/verify', 'POST', {
                            razorpayOrderId: response.razorpay_order_id,
                            razorpayPaymentId: response.razorpay_payment_id,
                            razorpaySignature: response.razorpay_signature
                        });
                        toast('Fine payment confirmed.');
                        load();
                    } catch (error) {
                        payButton.disabled = false;
                        toast(error.message);
                        load();
                    }
                },
                modal: { ondismiss: () => { payButton.disabled = false; } }
            });
            checkout.on('payment.failed', async event => {
                payButton.disabled = false;
                const reason = event?.error?.description || 'Razorpay payment failed.';
                await api('payments/razorpay/fail', 'POST', {
                    razorpayOrderId: order.orderId,
                    razorpayPaymentId: event?.error?.metadata?.payment_id ?? null,
                    reason
                }).catch(() => null);
                toast(reason);
                load();
            });
            checkout.open();
        } catch (error) {
            payButton.disabled = false;
            toast(error.message);
        }
    }

    async function wallet(signal) {
        const box = heading('Fines and loyalty', 'Fines are assessed when the librarian confirms a return.');
        if (!admin) {
            const [profileData, history, payments] = await Promise.all([
                api(`${member}/me/wallet`, 'GET', undefined, signal),
                api('returns/history/me', 'GET', undefined, signal),
                api('payments/me', 'GET', undefined, signal)
            ]);
            const outstanding = Math.max(0, profileData.totalFine - (profileData.paidFine ?? 0));
            const fineCard = el('section', null, 'card statistic');
            fineCard.append(
                el('h2', 'Fine balance'),
                el('p', `Assessed: ${money(profileData.totalFine)} · Paid: ${money(profileData.paidFine ?? 0)}`, 'subtle'),
                el('strong', money(outstanding))
            );
            if (outstanding > 0) {
                const payButton = button(`Pay ${money(outstanding)} via Razorpay`, () => payFine(payButton));
                fineCard.append(actions(payButton));
            } else {
                fineCard.append(actions(badge('No dues', 'good')));
            }
            box.append(walletCard(profileData), fineCard, el('h2', 'Fine payments'), paymentTable(payments),
                el('h2', 'Returned books'), loanTable(history, false));
        } else {
            const [fines, payments, rewards] = await Promise.all([
                api('reports/fines', 'GET', undefined, signal),
                api('admin/payments', 'GET', undefined, signal),
                api('reports/loyalty', 'GET', undefined, signal)
            ]);
            const assessed = fines.reduce((sum, row) => sum + row.fine, 0);
            const collected = payments.filter(row => row.status === 'Paid').reduce((sum, row) => sum + row.amount, 0);
            box.append(metrics([
                { label: 'Fines assessed', value: assessed },
                { label: 'Fines collected', value: collected },
                { label: 'Outstanding fine', value: Math.max(0, assessed - collected) }
            ]), el('h2', 'Fine payments'), paymentTable(payments),
                el('h2', 'Assessed fines'), loanTable(fines, false),
                el('h2', 'Issued rewards'), loanTable(rewards, false));
        }
        return box;
    }

    async function profile(signal) {
        const data = await api(`${member}/me`, 'GET', undefined, signal);
        const box = heading('My profile', data.name);
        box.append(table(['Field', 'Value'], [['Library ID', data.code], ['Department', data.department],
            [role === 'Teacher' ? 'Designation' : 'Academic year', data.academicYearOrDesignation],
            ['Section', data.section], ['Email', data.email], ['Phone', data.phone]]));
        return box;
    }

    function notificationTable(data) {
        return paged(['Event','Loan ID','SMS Status','Email Status','Attempts','Created','Processed','Provider ID'],
            data.map(item => [item.type, item.transactionId, badge(item.status),
                item.emailStatus ? badge(item.emailStatus, item.emailStatus === 'Sent' ? 'good' : item.emailStatus === 'Failed' ? 'bad' : 'warn') : '—',
                item.attempts, timestamp(item.createdAt), timestamp(item.sentAt), item.providerId]));
    }

    async function notifications(signal) {
        const data = await api(admin ? 'admin/notifications' : 'notifications/me', 'GET', undefined, signal);
        const box = heading('Notifications', 'Track the status of borrowing and return messages.');
        box.append(notificationTable(data));
        return box;
    }

    function recommendationPage(signal) {
        const box = heading('Book recommendations');
        const container = el('section');
        box.append(container);
        fillRecommendations(container, signal);
        return box;
    }

    async function fillRecommendations(container, signal) {
        const refresh = button('Refresh', () => fillRecommendations(container, signal), true);
        refresh.disabled = true;
        container.replaceChildren(actions(el('h2', 'Recommended for you'), refresh), el('p', 'Finding books…', 'skeleton'));
        try {
            const result = await api('recommendations/me', 'GET', undefined, signal);
            if (signal.aborted) return;
            container.lastChild.replaceWith(el('p', `Source: ${result.source}`, 'subtle'),
                cardGrid(result.items.map(x => x.book), Object.fromEntries(result.items.map(x => [x.book.id, x.reason]))));
        } catch (error) {
            if (!signal.aborted) container.lastChild.replaceWith(el('p', error.message, 'error'));
        } finally { refresh.disabled = false; }
    }

    async function reports(signal) {
        const box = heading('Defaulter reports', 'Estimated fines for loans that are still overdue.');
        const form = el('form', null, 'filters');
        filter(form, 'role', 'Role', null, '', [['','All'],['Student','Student'],['Teacher','Teacher']]);
        filter(form, 'department', 'Department');
        filter(form, 'from', 'Due from', 'date');
        filter(form, 'to', 'Due through', 'date');
        const search = filter(form, 'search', 'Find borrower or book', 'search');
        form.append(el('button', 'Apply filters'));
        const result = el('div');
        const headers = ['Borrower','Role','ID','Department','Book','Borrowed','Due','Overdue days','Estimated fine'];
        let filtered = [];
        let rows = [];
        function display() {
            const query = search.value.toLowerCase();
            filtered = rows.filter(x => [x.name,x.title,x.code].some(value => value.toLowerCase().includes(query)));
            result.replaceChildren(metrics([{label:'Overdue loans',value:filtered.length},
                {label:'Estimated fines',value:filtered.reduce((sum,row) => sum + row.estimatedFine,0)}]),
                paged(headers, filtered.map(x => [x.name,x.role,x.code,x.department,x.title,day(x.borrowDate),day(x.dueDate),
                    x.overdueDays,money(x.estimatedFine)]), true));
        }
        async function update() {
            const params = new URLSearchParams();
            for (const [key,value] of new FormData(form)) if (key !== 'search' && value) params.set(key,value);
            try { rows = await api('reports/defaulters?' + params, 'GET', undefined, signal); display(); }
            catch (error) { if (!signal.aborted) result.replaceChildren(el('p', error.message, 'error')); }
        }
        search.oninput = display;
        form.onsubmit = event => { event.preventDefault(); update(); };
        box.append(form, actions(button('Print', () => window.print(), true), button('Export CSV', () => csv(headers, filtered), true)), result);
        await update();
        return box;
    }

    function paged(headers, rows, expandForPrint = false) {
        if (rows.length <= 12) return table(headers, rows);
        const wrapper = el('section');
        let position = 0;
        const last = Math.ceil(rows.length / 12) - 1;
        const current = el('div', null, expandForPrint ? 'screen-only' : '');
        wrapper.append(current);
        if (expandForPrint) {
            const print = el('div', null, 'print-only');
            print.append(table(headers, rows));
            wrapper.append(print);
        }
        function show() {
            const previous = button('Previous', () => { position--; show(); }, true);
            const next = button('Next', () => { position++; show(); }, true);
            previous.disabled = position === 0;
            next.disabled = position === last;
            current.replaceChildren(table(headers, rows.slice(position * 12, position * 12 + 12)),
                actions(previous, el('span', `Page ${position + 1} of ${last + 1}`), next));
        }
        show();
        return wrapper;
    }

    function csv(headers, rows) {
        const escape = value => {
            const text = String(value ?? '');
            const safe = /^[\s]*[=+@-]/.test(text) || /^[\t\r\n]/.test(text) ? "'" + text : text;
            return '"' + safe.replaceAll('"','""') + '"';
        };
        const data = [headers, ...rows.map(x => [x.name,x.role,x.code,x.department,x.title,x.borrowDate,x.dueDate,x.overdueDays,x.estimatedFine])];
        const url = URL.createObjectURL(new Blob(['\uFEFF' + data.map(values => values.map(escape).join(',')).join('\r\n')], {type:'text/csv;charset=utf-8'}));
        const link = el('a');
        link.href = url;
        link.download = 'booknest-defaulters.csv';
        link.click();
        setTimeout(() => URL.revokeObjectURL(url), 500);
    }

    async function run(path, method, data, message) {
        try {
            await api(path, method, data);
            toast(message);
            load();
        } catch (error) { toast(error.message); }
    }
}
