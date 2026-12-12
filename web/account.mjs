// The public account service is independent of the remote computer's access code.
// Never derive the API or sign-in destination from a custom gateway or peer.
const API = 'https://admin.rustdesk.com';
const providers = {
  google: 'https://accounts.google.com/o/oauth2/v2/auth',
  github: 'https://github.com/login/oauth/authorize',
  microsoft: 'https://login.microsoftonline.com/common/oauth2/v2.0/authorize',
};
const options = {
  credentials: 'omit', cache: 'no-store', redirect: 'error', referrerPolicy: 'no-referrer',
};

function post(body) {
  return { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

async function request(path, signal, init) {
  const response = await fetch(API + '/api/' + path, {
    ...options, ...init, signal: AbortSignal.any([signal, AbortSignal.timeout(15000)]),
  });
  if (!response.ok) throw Error('Account service unavailable');
  return response.json();
}

export async function beginLogin(op, signal) {
  if (!Object.hasOwn(providers, op)) throw Error('Invalid provider');
  const id = crypto.randomUUID();
  const uuid = btoa(crypto.randomUUID());
  const result = await request('oidc/auth', signal, post({
    op, id, uuid, apiDomain: API,
    deviceInfo: { type: 'browser', os: 'Web', name: 'YoriDesk Web' },
  }));
  const url = new URL(result.url);
  if (url.username || url.password || url.origin + url.pathname !== providers[op] ||
      typeof result.code !== 'string' || !result.code || result.error) {
    throw Error('Invalid sign-in response');
  }
  return { id, uuid, code: result.code, url: url.href };
}

export async function queryLogin({ id, uuid, code }, signal) {
  const result = await request('oidc/auth-query?' + new URLSearchParams({ code, id, uuid }), signal);
  if (result.error?.includes('No authed oidc is found')) return null;
  if (result.error || result.type !== 'access_token' ||
      typeof result.access_token !== 'string' || !result.access_token.trim()) {
    throw Error('Sign-in not completed');
  }
  return { id, uuid, token: result.access_token };
}

export async function endLogin({ id, uuid, token }) {
  const init = post({ id, uuid });
  init.headers.Authorization = 'Bearer ' + token;
  await fetch(API + '/api/logout', { ...options, ...init, signal: AbortSignal.timeout(5000), keepalive: true });
}

export function needsPublicLogin(error) {
  return error?.layer === 'rendezvous' &&
    /log[ -]?in before connecting|please log[ -]?in first|login[-_ ]required|unauthorized|(?:invalid|expired) (?:access )?token/i.test(error.message);
}
