window.fmAuthLogin = async (username, password) => {
  try {
    const preferredLanguage = (navigator.languages && navigator.languages.length > 0)
      ? navigator.languages[0]
      : (navigator.language || null);
    let timeZoneId = null;
    try { timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone || null; } catch {}

    const resp = await fetch('api/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'same-origin',
      body: JSON.stringify({ username, password, preferredLanguage, timeZoneId })
    });
    if (!resp.ok) {
      let errText = '';
      let code = null;
      try {
        const data = await resp.json();
        errText = data.error || '';
        code = data.code || data.error || null;
      } catch { }
      return { ok: false, status: resp.status, code, error: errText };
    }
    return { ok: true, status: resp.status, code: null };
  } catch (e) {
    return { ok: false, status: 0, code: null, error: e?.message || 'Network error' };
  }
};

window.fmAuthChangePassword = async (currentPassword, newPassword) => {
  try {
    let requestVerificationToken = null;
    try {
      const tokenResponse = await fetch('api/antiforgery', { credentials: 'same-origin' });
      if (tokenResponse.ok) {
        requestVerificationToken = (await tokenResponse.json()).requestToken || null;
      }
    } catch { }

    const headers = { 'Content-Type': 'application/json' };
    if (requestVerificationToken) {
      headers.RequestVerificationToken = requestVerificationToken;
    }

    const resp = await fetch('api/user/settings/password', {
      method: 'PUT',
      headers,
      credentials: 'same-origin',
      body: JSON.stringify({ currentPassword, newPassword })
    });
    if (!resp.ok) {
      let errText = '';
      let code = null;
      try {
        const data = await resp.json();
        errText = data.message || data.error || '';
        code = data.code || data.error || null;
      } catch { }
      return { ok: false, status: resp.status, code, error: errText };
    }
    return { ok: true, status: resp.status, code: null };
  } catch (e) {
    return { ok: false, status: 0, code: null, error: e?.message || 'Network error' };
  }
};

window.fmAuthLogout = async () => {
  try {
    const resp = await fetch('api/auth/logout', {
      method: 'POST',
      credentials: 'same-origin'
    });
    return resp.ok;
  } catch {
    return false;
  }
};

window.fmAuthIsAuthenticated = async () => {
  try {
    const resp = await fetch('api/user/settings/profile', {
      method: 'GET',
      credentials: 'same-origin'
    });
    return resp.ok;
  } catch {
    return false;
  }
};
