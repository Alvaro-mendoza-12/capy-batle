const requestPattern = /^sso_[A-Za-z0-9_-]{24}$/;
const opaque = /^[A-Za-z0-9_-]{20,128}$/;
const scopes = new Set(['profile:read', 'avatar:read', 'game:capy_battle']);

export function readRequest(search) {
  const query = new URLSearchParams(search);
  const id = query.get('requestId');
  return [...query.keys()].length === 2 && query.get('client') === 'capy-battle' && requestPattern.test(id || '') ? id : null;
}

export function isPending(data, id, now) {
  return data?.requestId === id && data.clientId === 'capy-battle' && data.status === 'pending' &&
    opaque.test(data.state || '') && Date.parse(data.expiresAt) > now &&
    Array.isArray(data.scopes) && data.scopes.includes('game:capy_battle') && data.scopes.every(scope => scopes.has(scope));
}

export function callbackFor(data, request, allow) {
  if (data?.requestId !== request?.requestId || data.status !== (allow ? 'approved' : 'rejected')) return null;
  try {
    const callback = new URL(data.callbackUrl);
    const mobile = callback.protocol === 'capybattle:' && callback.host === 'auth' && callback.pathname === '/callback';
    const desktop = callback.protocol === 'http:' && callback.hostname === '127.0.0.1' && Number(callback.port) >= 1024 &&
      callback.pathname === '/capybattle/callback';
    if ((!mobile && !desktop) || callback.username || callback.password || callback.hash ||
        [...callback.searchParams.keys()].length !== 2 || callback.searchParams.get('state') !== request.state) return null;
    if (allow ? !/^[A-Za-z0-9_-]{24,128}$/.test(callback.searchParams.get('code') || '') :
        callback.searchParams.get('error') !== 'access_denied') return null;
    return callback.href;
  } catch { return null; }
}

export function consentController({ request, session, decide, clock = Date.now }) {
  let pending, account, complete = false, busy = false;
  async function load(id) {
    account = null;
    pending = await request(id);
    if (!isPending(pending, id, clock())) throw Error('Esta solicitud caducó. Vuelve al juego para iniciar otra.');
    const active = await session();
    account = active?.user?.id || null;
    return account ? (active.user.displayName || active.user.username || 'tu cuenta NOVVIN') : null;
  }
  async function submit(allow) {
    if (busy || complete) return null;
    if (!account || !isPending(pending, pending?.requestId, clock())) throw Error('La solicitud caducó. Vuelve a abrirla desde Capy Battle.');
    busy = true;
    try {
      const active = await session();
      if (!active?.accessToken || active.user?.id !== account) {
        account = null;
        throw Error('Tu sesión cambió. Vuelve a comprobar qué cuenta deseas vincular.');
      }
      const result = await decide(pending.requestId, allow, active.accessToken);
      const url = callbackFor(result, pending, allow);
      if (!url) throw Error('Respuesta inválida. Vuelve al juego y genera una nueva solicitud.');
      complete = true;
      return url;
    } finally { busy = false; }
  }
  return { load, submit };
}

async function api(path, options = {}) {
  const response = await fetch(path, { credentials: 'omit', cache: 'no-store', referrerPolicy: 'no-referrer',
    redirect: 'error', ...options });
  if (response.status === 401 && path === '/v1/auth/web-session/refresh') return null;
  if (!response.ok) throw Error('NOVVIN no pudo completar la solicitud. Reintenta desde el juego si caducó.');
  return response.json();
}

function mount() {
  const el = id => document.getElementById(id);
  const status = message => { el('status').textContent = message; };
  const id = readRequest(window.location.search);
  if (!id) { status('Abre Capy Battle y toca «Vincular NOVVIN» para comenzar.'); return; }
  const json = { 'Content-Type': 'application/json' };
  const controller = consentController({
    request: id => api('/v1/auth/app-sso/status/' + id),
    // The standard NOVVIN login owns the HttpOnly refresh cookie. Access tokens live only within this call.
    session: () => api('/v1/auth/web-session/refresh', { method: 'POST', credentials: 'same-origin',
      headers: { ...json, 'X-Novvin-Web-Session': 'web-v1' }, body: JSON.stringify({ client: 'web' }) }),
    decide: (requestId, allow, token) => api('/v1/auth/app-sso/' + (allow ? 'approve' : 'reject'), {
      method: 'POST', headers: { ...json, Authorization: 'Bearer ' + token }, body: JSON.stringify({ requestId }) })
  });
  let checking = false;
  async function load() {
    if (checking) return;
    checking = true;
    el('login').hidden = el('choice').hidden = true;
    try {
      const name = await controller.load(id);
      if (name) {
        status('Cuenta de NOVVIN · ' + name);
        el('choice').hidden = false;
      } else {
        status('Inicia sesión en NOVVIN para elegir la cuenta que quieres vincular.');
        el('open-login').href = '/login?next=' + encodeURIComponent(window.location.pathname + window.location.search);
        el('login').hidden = false;
      }
    } catch (err) { status(err.message); }
    finally { checking = false; }
  }
  async function submit(allow) {
    el('accept').disabled = el('cancel').disabled = true;
    try {
      const url = await controller.submit(allow);
      if (!url) return;
      el('choice').hidden = true;
      el('back').href = url;
      el('back').hidden = false;
      status(allow ? 'Cuenta autorizada. Vuelve al juego para completar la vinculación.' : 'Autorización cancelada.');
      el('back').focus();
    } catch (err) { status(err.message); el('choice').hidden = true; el('login').hidden = false; }
    finally { el('accept').disabled = el('cancel').disabled = false; }
  }
  el('refresh').onclick = load;
  el('accept').onclick = () => submit(true);
  el('cancel').onclick = () => submit(false);
  window.addEventListener('focus', () => { if (!el('login').hidden) void load(); });
  void load();
}

if (typeof document !== 'undefined') mount();
