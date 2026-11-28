import assert from 'node:assert/strict';
import test from 'node:test';
import { act, createElement } from 'react';
import { apiClient, ApiError } from '../core/api/apiClient';
import { StagedAdministrativeReferencePanel, TerritorialReferenceView } from '../modules/module-a-organization';
import type { AppLanguage, AuthenticatedUser, StagedAdministrativeSnapshotDto, StagedAdministrativeSnapshotPageDto } from '../types/erp';
import { deferred, renderReact } from './testSupport/renderReact';

const snapshotId = `sheets-sha256-${'a'.repeat(64)}`;
const otherId = `sheets-sha256-${'b'.repeat(64)}`;
const directory: StagedAdministrativeSnapshotPageDto = {
  page: 1, pageSize: 10, totalCount: 11, totalPages: 2,
  items: [{ snapshotId, claimedCaptureAtUtc: '2026-11-27T12:00:00Z', publicationStatus: 'StagedNotActivated',
    declaredWilayaCount: 69, declaredCommuneCount: 1541, declaredAliasCount: 151 }],
};

for (const language of ['ar', 'fr'] as AppLanguage[]) {
  const open = language === 'ar' ? 'استعراض النسخ المستوردة' : 'Parcourir les versions importées';
  const close = language === 'ar' ? 'إغلاق قائمة النسخ' : 'Fermer la liste des versions';
  const inspect = language === 'ar' ? 'فحص هذه النسخة' : 'Inspecter cette version';
  const next = language === 'ar' ? 'نسخ تالية' : 'Versions suivantes';
  const refresh = language === 'ar' ? 'تحديث قائمة النسخ' : 'Actualiser la liste des versions';
  const retry = language === 'ar' ? 'إعادة المحاولة' : 'Réessayer';

  test(`staged directory (${language}): explicit discovery and inspection only, declared counts and no automatic selection`, async () => {
    const original = { list: apiClient.getStagedAdministrativeSnapshots, snapshot: apiClient.getStagedAdministrativeSnapshot };
    const reads: string[] = [];
    const metadata = deferred<StagedAdministrativeSnapshotDto>();
    let listReads = 0;
    apiClient.getStagedAdministrativeSnapshots = async () => { listReads++; return directory; };
    apiClient.getStagedAdministrativeSnapshot = (id) => { reads.push(id); return metadata.promise; };
    const ui = await renderReact(createElement(StagedAdministrativeReferencePanel, { language }));
    try {
      assert.equal(listReads, 0, 'no directory fetch without operator action');
      await ui.click(open);
      assert.equal(listReads, 1);
      assert.deepEqual(reads, []);
      assert.equal((ui.container.querySelector('input') as HTMLInputElement).value, '');
      assert.match(ui.container.textContent ?? '', /69 \/ 1541 \/ 151/);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /مصرّح بها فقط/ : /déclarés uniquement/);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /غير مفعّلة/ : /non activée/);
      assert.match(ui.container.textContent ?? '', /2026-11-27T12:00:00Z/);
      await ui.click(inspect, false);
      assert.deepEqual(reads, [snapshotId]);
      assert.equal((ui.container.querySelector('input') as HTMLInputElement).value, snapshotId);
    } finally {
      await ui.cleanup(); apiClient.getStagedAdministrativeSnapshots = original.list; apiClient.getStagedAdministrativeSnapshot = original.snapshot;
    }
  });

  test(`staged directory (${language}): paging/refresh/close abort pending requests, stale results hidden and language does not refetch`, async () => {
    const original = apiClient.getStagedAdministrativeSnapshots;
    const reads: Array<{ page: number; signal?: AbortSignal; result: ReturnType<typeof deferred<StagedAdministrativeSnapshotPageDto>> }> = [];
    apiClient.getStagedAdministrativeSnapshots = (page, signal) => {
      const result = deferred<StagedAdministrativeSnapshotPageDto>(); reads.push({ page, signal, result }); return result.promise;
    };
    const element = (lang = language) => createElement(StagedAdministrativeReferencePanel, { language: lang });
    const ui = await renderReact(element());
    try {
      await ui.click(open);
      await act(async () => reads[0].result.resolve(directory));
      await ui.click(next);
      assert.equal(reads[1].page, 2);
      assert.equal(reads[0].signal?.aborted, true);
      assert.doesNotMatch(ui.container.textContent ?? '', new RegExp(snapshotId));
      await ui.click(refresh);
      assert.equal(reads[1].signal?.aborted, true);
      await act(async () => reads[1].result.resolve({ ...directory, page: 2, items: [{ ...directory.items[0], snapshotId: otherId }] }));
      assert.doesNotMatch(ui.container.textContent ?? '', new RegExp(otherId));
      await act(async () => reads[2].result.resolve({ ...directory, page: 2, items: [], totalCount: 1, totalPages: 1 }));
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /لا توجد نسخ في هذه الصفحة/ : /Aucune version sur cette page/);
      await ui.render(element(language === 'ar' ? 'fr' : 'ar'));
      assert.equal(reads.length, 3);
      await ui.render(element());
      await ui.click(refresh);
      await ui.click(close);
      assert.equal(reads[3].signal?.aborted, true);
      await act(async () => reads[3].result.resolve(directory));
      assert.doesNotMatch(ui.container.textContent ?? '', new RegExp(snapshotId));
      await ui.click(open);
      assert.equal(reads[4].page, 1, 'reopening starts a fresh directory');
    } finally { await ui.cleanup(); apiClient.getStagedAdministrativeSnapshots = original; }
    assert.equal(reads.at(-1)?.signal?.aborted, true);
  });

  test(`staged directory (${language}): failure differs from empty, retry works, revoked access clears directory and form`, async () => {
    const original = apiClient.getStagedAdministrativeSnapshots;
    let count = 0;
    apiClient.getStagedAdministrativeSnapshots = async () => {
      count++;
      if (count === 1) throw new Error('PRIVATE-DATABASE-DETAIL');
      if (count === 2) return { ...directory, totalCount: 0, totalPages: 0, items: [] };
      throw new ApiError(403, 'FORBIDDEN_REFERENCE_INSPECTION', 'PRIVATE-DATABASE-DETAIL');
    };
    const ui = await renderReact(createElement(StagedAdministrativeReferencePanel, { language }));
    try {
      await ui.click(open);
      assert.ok(ui.container.querySelector('[role="alert"]'));
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-DATABASE-DETAIL/);
      await ui.click(retry);
      assert.equal(ui.container.querySelector('[role="alert"]'), null);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /لا توجد نسخ مرحلية مستوردة/ : /Aucune version préparée importée/);
      await ui.change('input', snapshotId);
      await ui.click(refresh);
      assert.equal(ui.container.querySelector('form'), null);
      assert.doesNotMatch(ui.container.textContent ?? '', /PRIVATE-DATABASE-DETAIL|sheets-sha256-/);
      assert.ok(ui.container.querySelector('[role="alert"]'));
    } finally { await ui.cleanup(); apiClient.getStagedAdministrativeSnapshots = original; }
  });
}

test('staged directory: unauthorized never mounts; session identity/stamp and revocation abort and clear the directory', async () => {
  const original = { public: apiClient.getAdministrativeUnits, list: apiClient.getStagedAdministrativeSnapshots };
  apiClient.getAdministrativeUnits = async () => { throw new Error('offline'); };
  const reads: Array<{ signal?: AbortSignal; result: ReturnType<typeof deferred<StagedAdministrativeSnapshotPageDto>> }> = [];
  apiClient.getStagedAdministrativeSnapshots = (_page, signal) => {
    const result = deferred<StagedAdministrativeSnapshotPageDto>(); reads.push({ signal, result }); return result.promise;
  };
  const admin = { id: 'admin1', isActive: true, isSystemAdministrator: true, concurrencyStamp: 'v1' } as AuthenticatedUser;
  const element = (user?: AuthenticatedUser) => createElement(TerritorialReferenceView, { language: 'fr', currentUser: user, onNavigateHome: () => {} });
  const ui = await renderReact(element());
  try {
    for (const user of [undefined, { ...admin, isSystemAdministrator: false }, { ...admin, isActive: false }]) {
      await ui.render(element(user));
      assert.doesNotMatch(ui.container.textContent ?? '', /Parcourir les versions importées/);
    }
    assert.equal(reads.length, 0);
    await ui.render(element(admin));
    await ui.click('Parcourir les versions importées');
    await ui.render(element({ ...admin, concurrencyStamp: 'v2' }));
    assert.equal(reads[0].signal?.aborted, true);
    await act(async () => reads[0].result.resolve(directory));
    assert.doesNotMatch(ui.container.textContent ?? '', new RegExp(snapshotId));
    await ui.click('Parcourir les versions importées');
    await ui.render(element({ ...admin, isSystemAdministrator: false }));
    assert.equal(reads[1].signal?.aborted, true);
    assert.equal(ui.container.querySelector('form'), null);
  } finally { await ui.cleanup(); apiClient.getAdministrativeUnits = original.public; apiClient.getStagedAdministrativeSnapshots = original.list; }
});

for (const status of [401, 403]) {
  test(`staged directory: inspection ${status} also aborts pending list and prevents late data reappearance`, async () => {
    const original = { list: apiClient.getStagedAdministrativeSnapshots, snapshot: apiClient.getStagedAdministrativeSnapshot };
    const pending = deferred<StagedAdministrativeSnapshotPageDto>();
    const metadata = deferred<StagedAdministrativeSnapshotDto>();
    let listReads = 0;
    let listSignal: AbortSignal | undefined;
    apiClient.getStagedAdministrativeSnapshots = async (_page, signal) => {
      listSignal = signal;
      return ++listReads === 1 ? directory : pending.promise;
    };
    apiClient.getStagedAdministrativeSnapshot = () => metadata.promise;
    const ui = await renderReact(createElement(StagedAdministrativeReferencePanel, { language: 'fr' }));
    try {
      await ui.click('Parcourir les versions importées');
      await ui.click('Inspecter cette version', false);
      await ui.click('Actualiser la liste des versions');
      await act(async () => metadata.reject(new ApiError(status, 'DENIED', 'PRIVATE')));
      assert.equal(listSignal?.aborted, true);
      await act(async () => pending.resolve(directory));
      assert.doesNotMatch(ui.container.textContent ?? '', /sheets-sha256-|PRIVATE/);
      assert.equal(ui.container.querySelector('form'), null);
    } finally { await ui.cleanup(); apiClient.getStagedAdministrativeSnapshots = original.list; apiClient.getStagedAdministrativeSnapshot = original.snapshot; }
  });
}
