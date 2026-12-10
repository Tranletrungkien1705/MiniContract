// Single source of truth for the MiniSSO origin on the client. No hardcoded host.
// Order: value pushed by the app (from the server's ssoAuthority) -> VITE_SSO_AUTHORITY -> cached -> '' (unknown).
const KEY = 'vc_sso_authority_v1';
let current = '';

function clean(v) {
  return String(v || '').trim().replace(/\/+$/, '');
}

export function setSsoAuthority(v) {
  const c = clean(v);
  if (!c) return;
  current = c;
  try { window.sessionStorage.setItem(KEY, c); } catch {}
}

export function getSsoAuthority() {
  if (current) return current;
  const envVal = clean(typeof import.meta !== 'undefined' ? import.meta.env?.VITE_SSO_AUTHORITY : '');
  if (envVal) return envVal;
  try { return clean(window.sessionStorage.getItem(KEY)); } catch { return ''; }
}
