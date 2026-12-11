// The public service's device login and rendezvous identity are published by
// RustDesk in src/hbbs_http/account.rs and hbb_common/src/config.rs.
const api = 'https://admin.rustdesk.com';
const idServer = 'rs-ny.rustdesk.com';
const serverKey = 'OeVuKk5nlHiXp+APNn0Y3pC1Iwpwn44JGqrQCsWqmBw=';
const get = id => document.getElementById(id);
let identity;
let pending;

async function request(path, options, signal) {
  const response = await fetch(api + path, {
    ...options, mode: 'cors', credentials: 'omit', cache: 'no-store',
    referrerPolicy: 'no-referrer', redirect: 'error',
    signal: AbortSignal.any([signal, AbortSignal.timeout(12000)]),
  });
  if (!response.ok) throw Error('公共登录服务暂时不可用，请重试。');
  return response.json();
}

export function publicConnection() {
  if (!identity) throw Error('请先登录公共测试线路。');
  return { ...identity, idServer, serverKey, endpoint(url) {
    const addr = new URL(url);
    // The account token is sent only on the pinned rendezvous connection.
    if (addr.port === '21118' && addr.hostname === idServer)
      return 'wss://' + idServer + '/ws/id';
    if (addr.port === '21119' && addr.hostname.endsWith('.rustdesk.com'))
      return 'wss://' + addr.hostname + '/ws/relay';
    throw Error('该中继地址尚未适配公共网页演示。');
  }};
}

function reset() {
  pending?.abort();
  pending = identity = undefined;
  const link = get('authorize');
  link.removeAttribute('href');
  link.hidden = true;
  get('signin').hidden = false;
  get('cancel-login').hidden = get('connect').hidden = get('signout').hidden = true;
  get('login').hidden = false;
  get('status').textContent = get('login-status').textContent = '';
  get('device').value = '';
}

async function signIn() {
  reset();
  const attempt = new AbortController();
  pending = attempt;
  const signal = attempt.signal;
  const clientId = crypto.randomUUID();
  const uuid = btoa(String.fromCharCode(...crypto.getRandomValues(new Uint8Array(16))));
  get('signin').hidden = true;
  get('cancel-login').hidden = false;
  get('login-status').textContent = '正在获取官方授权链接…';
  try {
    const auth = await request('/api/oidc/auth', {
      method: 'POST', headers: {'Content-Type':'application/json'},
      body: JSON.stringify({op:'github', id:clientId, uuid, apiDomain:api,
        deviceInfo:{os:navigator.platform, type:'browser', name:'ReachDesk Web Demo'}}),
    }, signal);
    signal.throwIfAborted();
    const url = new URL(auth.url);
    if (url.origin !== 'https://github.com' || url.pathname !== '/login/oauth/authorize' ||
        url.username || url.password || typeof auth.code !== 'string' || !auth.code)
      throw Error('未获得有效的 GitHub 授权链接。');
    const link = get('authorize');
    link.href = url.href;
    link.hidden = false;
    get('login-status').textContent = '请打开授权页，完成后回到这里。';
    const query = new URLSearchParams({code:auth.code, id:clientId, uuid});
    const until = Date.now() + 180000;
    while (Date.now() < until) {
      await new Promise(resolve => setTimeout(resolve, 2000));
      signal.throwIfAborted();
      const result = await request('/api/oidc/auth-query?' + query, {}, signal);
      signal.throwIfAborted();
      if (result.type === 'access_token' && typeof result.access_token === 'string' && result.access_token) {
        reset();
        identity = {clientId, token:result.access_token};
        get('login').hidden = true;
        get('connect').hidden = get('signout').hidden = false;
        get('device').focus();
        return;
      }
      if (typeof result.error === 'string' && result.error.includes('No authed oidc is found')) continue;
      throw Error('官方登录未完成，请重试。');
    }
    throw Error('授权链接已过期，请重新登录。');
  } catch (error) {
    if (pending !== attempt) return;
    reset();
    get('login-status').textContent = '登录未完成。' + (error instanceof TypeError ? '请检查网络后重试。' : error.message);
  }
}

export function enablePublicDemo() {
  get('signin').onclick = signIn;
  get('cancel-login').onclick = get('signout').onclick = reset;
  window.addEventListener('pagehide', reset);
  window.addEventListener('pageshow', event => { if (event.persisted) reset(); });
}
