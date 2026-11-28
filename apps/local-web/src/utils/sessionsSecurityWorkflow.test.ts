import assert from 'node:assert/strict';
import test from 'node:test';
import { act, createElement } from 'react';
import { apiClient, ApiError } from '../core/api/apiClient';
import { SessionsSecurityModal } from '../modules/auth';
import type { AppLanguage, UserSessionDto } from '../types/erp';
import { deferred, renderReact } from './testSupport/renderReact';

const sessions: UserSessionDto[] = ['current', 'other'].map((id) => ({
  id, createdAtUtc: '2026-11-25T10:00:00Z', lastSeenAtUtc: '2026-11-25T11:00:00Z',
  expiresAtUtc: '2026-11-26T22:00:00Z', ipAddress: '192.0.2.10',
  userAgent: `PRIVATE-${id}`, isCurrentSession: id === 'current',
}));

async function mount(language: AppLanguage, initialList = async (_signal?: AbortSignal) => sessions) {
  const original = { listOwnSessions: apiClient.listOwnSessions, revokeOwnSession: apiClient.revokeOwnSession };
  const state = {
    reads: [] as Array<AbortSignal | undefined>, writes: [] as Array<[string, boolean]>, closed: 0, loggedOut: 0,
    list: initialList, revoke: async (_id: string, _current: boolean): Promise<void> => {},
  };
  apiClient.listOwnSessions = (signal) => { state.reads.push(signal); return state.list(signal); };
  apiClient.revokeOwnSession = (id, current) => { state.writes.push([id, current]); return state.revoke(id, current); };
  const element = (lang = language) => createElement(SessionsSecurityModal, {
    language: lang, hasUnsavedChanges: true,
    onClose: () => { state.closed++; }, onCurrentSessionRevoked: () => { state.loggedOut++; },
  });
  const ui = await renderReact(element());
  return { ...ui, state, element, cleanup: async () => { await ui.cleanup(); Object.assign(apiClient, original); } };
}

for (const language of ['ar', 'fr'] as const) {
  const retry = language === 'ar' ? 'إعادة المحاولة' : 'Réessayer';
  const close = language === 'ar' ? 'إغلاق' : 'Fermer';
  const revoke = language === 'ar' ? 'إنهاء الجلسة' : 'Révoquer la session';
  const current = language === 'ar' ? 'تسجيل الخروج من هذا الجهاز' : 'Déconnecter cet appareil';
  const confirm = language === 'ar' ? 'تأكيد تسجيل الخروج' : 'Confirmer la déconnexion';
  const cancel = language === 'ar' ? 'إلغاء' : 'Annuler';

  test(`sessions (${language}): refresh clears rows and confirmation; failure is not an empty list; read retry only`, async () => {
    const ui = await mount(language);
    try {
      await ui.click(current);
      assert.ok(ui.button(confirm));
      const read = deferred<UserSessionDto[]>();
      ui.state.list = () => read.promise;
      await ui.click(retry);
      assert.equal(ui.container.querySelector('li'), null);
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-/);
      assert.equal([...ui.container.querySelectorAll('button')].some((button) => button.textContent === confirm), false);
      await act(async () => read.reject(new Error('PRIVATE-DATABASE-DETAIL')));
      assert.ok(ui.container.querySelector('[role="alert"]'));
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-|Aucune autre session active|لا توجد جلسات نشطة أخرى/);
      ui.state.list = async () => [];
      await ui.click(retry);
      assert.equal(ui.container.querySelector('[role="alert"]'), null);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /لا توجد جلسات نشطة أخرى/ : /Aucune autre session active/);
      assert.equal(ui.state.writes.length, 0);
    } finally { await ui.cleanup(); }
  });

  test(`sessions (${language}): one pending revoke blocks all close paths, retry and duplicate writes; success survives failed reload`, async () => {
    const ui = await mount(language);
    try {
      const write = deferred<void>();
      ui.state.revoke = () => write.promise;
      await act(async () => { ui.button(revoke).click(); ui.button(revoke).click(); });
      assert.deepEqual(ui.state.writes, [['other', false]]);
      const closeButtons = [...ui.container.querySelectorAll('button')].filter((button) =>
        button.textContent === close || button.getAttribute('aria-label') === close);
      assert.equal(closeButtons.length, 2);
      assert.ok(closeButtons.every((button) => button.disabled));
      await act(async () => {
        closeButtons.forEach((button) => { button.click(); });
        document.dispatchEvent(new window.KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
      });
      await ui.click(retry);
      assert.equal(ui.state.closed, 0);
      assert.equal(ui.state.reads.length, 1);
      ui.state.list = async () => { throw new Error('PRIVATE-RELOAD'); };
      await act(async () => write.resolve());
      assert.ok(ui.container.querySelector('[role="status"]'));
      assert.ok(ui.container.querySelector('[role="alert"]'));
      assert.equal(ui.container.querySelector('li'), null);
      ui.state.list = async () => [sessions[0]];
      await ui.click(retry);
      assert.deepEqual(ui.state.writes, [['other', false]]);
      assert.equal(ui.state.loggedOut, 0);
      await ui.click(close);
      assert.equal(ui.state.closed, 1);
    } finally { await ui.cleanup(); }
  });

  test(`sessions (${language}): current-session cancel preserves work, explicit confirmation revokes once and logs out only after success`, async () => {
    const ui = await mount(language);
    try {
      await ui.click(current);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /التغييرات غير المحفوظة/ : /modifications non enregistrées/);
      await ui.click(cancel);
      assert.equal(ui.state.writes.length, 0);
      assert.equal(ui.state.loggedOut, 0);
      await ui.click(current);
      const write = deferred<void>();
      ui.state.revoke = () => write.promise;
      await act(async () => { ui.button(confirm).click(); ui.button(confirm).click(); });
      assert.deepEqual(ui.state.writes, [['current', true]]);
      assert.equal(ui.state.loggedOut, 0);
      await act(async () => write.resolve());
      assert.equal(ui.state.loggedOut, 1);
      assert.equal(ui.state.reads.length, 1);
    } finally { await ui.cleanup(); }
  });

  test(`sessions (${language}): unknown mutation outcome triggers only a read; failed reconciliation leaves no stale actions`, async () => {
    const ui = await mount(language);
    try {
      ui.state.revoke = async () => { throw new Error('PRIVATE-WRITE'); };
      ui.state.list = async () => { throw new Error('PRIVATE-READ'); };
      await ui.click(revoke);
      assert.equal(ui.state.writes.length, 1);
      assert.equal(ui.state.reads.length, 2);
      assert.equal(ui.container.querySelector('li'), null);
      assert.ok(ui.container.querySelector('[role="alert"]'));
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-/);
      assert.equal(ui.state.loggedOut, 0);
      ui.state.list = async () => [sessions[0]];
      await ui.click(retry);
      assert.equal(ui.state.writes.length, 1);
      assert.equal(ui.container.querySelectorAll('li').length, 1);
    } finally { await ui.cleanup(); }
  });
}

for (const status of [401, 403]) {
  test(`sessions: revoke ${status} clears private rows and confirmation without an automatic follow-up request`, async () => {
    const ui = await mount('fr');
    try {
      ui.state.revoke = async () => { throw new ApiError(status, 'FORBIDDEN', 'Access denied'); };
      await ui.click('Déconnecter cet appareil');
      await ui.click('Confirmer la déconnexion');
      assert.equal(ui.container.querySelector('li'), null);
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-/);
      assert.equal(ui.state.reads.length, 1);
      assert.equal(ui.state.loggedOut, 0);
    } finally { await ui.cleanup(); }
  });
}

test('sessions: changing language does not refetch; close aborts the read and late data cannot enter a new instance', async () => {
  const read = deferred<UserSessionDto[]>();
  const ui = await mount('fr', () => read.promise);
  try {
    await ui.render(ui.element('ar'));
    assert.equal(ui.state.reads.length, 1);
    await ui.render(null);
    assert.equal(ui.state.reads[0]?.aborted, true);
    ui.state.list = async () => [];
    await ui.render(ui.element());
    await act(async () => read.resolve(sessions));
    assert.equal(ui.container.querySelector('li'), null);
    assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-/);
  } finally { await ui.cleanup(); }
});

test('sessions: unmounted current-session revocation never calls a stale logout callback', async () => {
  const ui = await mount('fr');
  try {
    const write = deferred<void>();
    ui.state.revoke = () => write.promise;
    await ui.click('Déconnecter cet appareil');
    await ui.click('Confirmer la déconnexion');
    await ui.render(null);
    await act(async () => write.resolve());
    assert.equal(ui.state.loggedOut, 0);
    assert.equal(ui.state.reads.length, 1);
  } finally { await ui.cleanup(); }
});

test('sessions: overlapping refresh ignores an aborted result even when the transport returns it', async () => {
  const ui = await mount('fr');
  try {
    const first = deferred<UserSessionDto[]>();
    const second = deferred<UserSessionDto[]>();
    let calls = 0;
    ui.state.list = () => ++calls === 1 ? first.promise : second.promise;
    await act(async () => { ui.button('Réessayer').click(); ui.button('Réessayer').click(); });
    assert.equal(ui.state.reads.length, 3);
    assert.equal(ui.state.reads[1]?.aborted, true);
    await act(async () => first.resolve(sessions));
    assert.equal(ui.container.querySelector('li'), null);
    assert.ok(ui.container.querySelector('[role="status"]'), 'old completion must not clear the new loading state');
    await act(async () => second.reject(new Error('PRIVATE-ERROR')));
    assert.ok(ui.container.querySelector('[role="alert"]'));
    assert.equal(ui.container.querySelector('li'), null);
    assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-/);
  } finally { await ui.cleanup(); }
});
