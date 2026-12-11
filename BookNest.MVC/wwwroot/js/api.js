export async function api(path, method = 'GET', body, signal) {
    const headers = {};
    if (method !== 'GET') {
        headers['X-CSRF-TOKEN'] = document.querySelector('#csrf input').value;
        if (body !== undefined) headers['Content-Type'] = 'application/json';
    }
    const result = await fetch('/data/' + path, {
        method, headers, signal,
        body: body === undefined ? undefined : JSON.stringify(body)
    });
    if (result.status === 401) {
        location.assign('/login');
        throw new Error('Your session expired. Sign in again.');
    }
    if (result.status === 204) return null;
    const data = await result.json().catch(() => null);
    if (!result.ok) {
        const validation = Object.values(data?.errors ?? {}).flat().join(' ');
        throw new Error(validation || data?.detail || data?.title || `The request failed (${result.status}).`);
    }
    return data;
}
