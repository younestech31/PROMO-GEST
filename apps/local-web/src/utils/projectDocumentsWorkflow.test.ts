import assert from 'node:assert/strict';
import test from 'node:test';
import { act, createElement } from 'react';
import { ProjectDocumentsModal } from '../modules/module-k-documents';
import { apiClient, ApiError } from '../core/api/apiClient';
import type { AppLanguage, DocumentLinkDto, PartyDirectoryItemDto, ProjectDocumentDto, ProjectDto, ProjectSalesReservationDto } from '../types/erp';
import { deferred, renderReact } from './testSupport/renderReact';

function document(id: string, category = 'Plans'): ProjectDocumentDto {
  return {
    id, originalFileName: `${id}.pdf`, category, description: id === 'plan' ? 'Building A layout' : 'Permit dossier',
    contentType: 'application/pdf', sizeBytes: 128, sha256Checksum: 'a'.repeat(64),
    uploadedByUserId: 'operator', uploadedByFullName: 'Operator', createdAtUtc: '2026-11-20T10:00:00Z',
    isCustomerIdentitySensitive: false, requiresSensitivityReview: false, concurrencyStamp: 'v1',
    lifecycleState: 'Active', archivedAtUtc: null, restoredAtUtc: null, retentionClass: null,
  };
}

async function mount(language: AppLanguage, canUpload = true) {
  const original = {
    listProjectDocuments: apiClient.listProjectDocuments,
    uploadProjectDocument: apiClient.uploadProjectDocument,
    downloadProjectDocument: apiClient.downloadProjectDocument,
    updateProjectDocumentMetadata: apiClient.updateProjectDocumentMetadata,
    archiveProjectDocument: apiClient.archiveProjectDocument,
    restoreProjectDocument: apiClient.restoreProjectDocument,
  };
  const state = {
    dirty: false, reads: [] as string[], archivedFlags: [] as (boolean | undefined)[],
    uploads: [] as FormData[], downloads: [] as string[],
    updates: [] as { fileId: string; payload: { description?: string | null; category?: string | null; retentionClass?: string | null; expectedConcurrencyStamp: string } }[],
    archives: [] as { fileId: string; reason: string; stamp: string }[],
    restores: [] as { fileId: string; reason: string; stamp: string }[],
    list: async (_project: string): Promise<ProjectDocumentDto[]> => [document('plan'), document('permit', 'Permits')],
    upload: async (): Promise<ProjectDocumentDto> => document('uploaded'),
    download: async (): Promise<Blob> => new Blob(['document']),
    update: async (_fileId: string, _payload: unknown): Promise<ProjectDocumentDto> => document('updated'),
    archive: async (_fileId: string, _reason: string, _stamp: string): Promise<ProjectDocumentDto> => document('archived'),
    restore: async (_fileId: string, _reason: string, _stamp: string): Promise<ProjectDocumentDto> => document('restored'),
  };
  apiClient.listProjectDocuments = (project, includeArchived) => {
    state.reads.push(project);
    state.archivedFlags.push(includeArchived);
    return state.list(project);
  };
  apiClient.uploadProjectDocument = (_project, data) => { state.uploads.push(data); return state.upload(); };
  apiClient.downloadProjectDocument = (_project, id) => { state.downloads.push(id); return state.download(); };
  apiClient.updateProjectDocumentMetadata = (_project, fileId, payload) => {
    state.updates.push({ fileId, payload });
    return state.update(fileId, payload);
  };
  apiClient.archiveProjectDocument = (_project, fileId, reason, stamp) => {
    state.archives.push({ fileId, reason, stamp });
    return state.archive(fileId, reason, stamp);
  };
  apiClient.restoreProjectDocument = (_project, fileId, reason, stamp) => {
    state.restores.push({ fileId, reason, stamp });
    return state.restore(fileId, reason, stamp);
  };
  const element = (id = 'project', lang = language) => createElement(ProjectDocumentsModal, {
    project: { id, code: id } as ProjectDto, language: lang, canUpload, mode: 'embedded',
    onDirtyChange: (dirty) => { state.dirty = dirty; },
  });
  const ui = await renderReact(element());
  const selectFile = async (file: File) => {
    const input = ui.container.querySelector('input[type="file"]');
    assert.ok(input);
    await act(async () => {
      Object.defineProperty(input, 'files', { configurable: true, value: [file] });
      input.dispatchEvent(new window.Event('change', { bubbles: true }));
    });
  };
  return {
    ...ui, state, selectFile,
    renderProject: async (id: string, lang = language) => ui.render(element(id, lang)),
    cleanup: async () => { await ui.cleanup(); Object.assign(apiClient, original); },
  };
}

for (const language of ['ar', 'fr'] as const) {
  test(`documents (${language}) failed list reads never report an empty project and recover on retry`, async () => {
    const ui = await mount(language);
    try {
      ui.state.list = async () => { throw new ApiError(500, 'INTERNAL_ERROR', 'Server unavailable'); };
      await ui.click(language === 'ar' ? 'تحديث القائمة' : 'Actualiser');

      const documentHeading = [...ui.container.querySelectorAll('h3')].find((item) =>
        item.textContent?.includes(language === 'ar' ? 'الوثائق المسجلة' : 'Documents enregistrés'));
      const visibleCount = ui.container.querySelector('p[aria-live="polite"]');
      assert.ok(documentHeading);
      assert.match(documentHeading.textContent ?? '', language === 'ar' ? /غير متاح/ : /indisponible/);
      assert.match(visibleCount?.textContent ?? '', language === 'ar' ? /غير متاح/ : /indisponible/);
      assert.doesNotMatch(visibleCount?.textContent ?? '', /عرض 0 من 0|0 sur 0/);
      assert.ok(ui.container.querySelector('[role="alert"]'), 'the API error remains visible');
      assert.equal(ui.container.querySelector('article'), null, 'no stale document is presented as current');

      ui.state.list = async () => [document('recovered')];
      await ui.click(language === 'ar' ? 'تحديث القائمة' : 'Actualiser');
      assert.match(documentHeading.textContent ?? '', /(1)/);
      assert.match(visibleCount?.textContent ?? '', language === 'ar' ? /عرض 1 من 1/ : /1 sur 1/);
      assert.match(ui.container.querySelector('article')?.textContent ?? '', /recovered\.pdf/);
    } finally { await ui.cleanup(); }
  });

  test(`documents (${language}) validates files, retains failed draft and distinguishes upload success from failed list reload`, async () => {
    const ui = await mount(language);
    try {
      await ui.selectFile(new File([], 'empty.pdf', { type: 'application/pdf' }));
      await ui.submit('input[type="file"]');
      assert.equal(ui.state.uploads.length, 0);
      await ui.selectFile(new File(['data'], 'draft.pdf', { type: 'application/pdf' }));
      await ui.change('form input[type="text"]', 'My upload description');
      ui.state.upload = async () => { throw new ApiError(400, 'VALIDATION_ERROR', 'Invalid'); };
      await ui.submit('input[type="file"]');
      assert.equal(ui.state.dirty, true);
      assert.equal((ui.container.querySelector('form input[type="text"]') as HTMLInputElement).value, 'My upload description');
      const write = deferred<ProjectDocumentDto>();
      ui.state.upload = () => write.promise;
      await ui.submit('input[type="file"]');
      assert.ok(ui.container.querySelector('form fieldset:disabled'));
      const planned = [...ui.container.querySelectorAll('button')].find((item) => item.textContent?.includes('DocumentLink'));
      assert.ok(planned?.disabled, 'cannot leave upload while its outcome is unknown');
      await ui.submit('input[type="file"]');
      assert.equal(ui.state.uploads.length, 2, 'pending write cannot be submitted twice');
      ui.state.list = async () => { throw new Error('Offline after upload'); };
      await act(async () => write.resolve(document('uploaded')));
      assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /draft.pdf/);
      assert.ok(ui.container.querySelector('[role="alert"]'));
      assert.equal(ui.container.querySelector('article'), null);
      assert.doesNotMatch(ui.container.textContent ?? '', /Aucun document enregistré|لا توجد وثائق مسجلة/);
      assert.equal(ui.state.dirty, false);
      assert.equal((ui.container.querySelector('form input[type="text"]') as HTMLInputElement).value, '');
      assert.equal(ui.state.uploads[1].get('description'), 'My upload description');
      ui.state.list = async () => [document('uploaded')];
      await ui.click(language === 'ar' ? 'إعادة تحميل الوثائق' : 'Recharger les documents');
      assert.equal(ui.state.uploads.length, 2, 'read retry never uploads again');
      assert.match(ui.container.querySelector('article')?.textContent ?? '', /uploaded.pdf/);
    } finally { await ui.cleanup(); }
  });

  test(`documents (${language}) filtering preserves upload draft and Stay/Discard navigation`, async () => {
    const ui = await mount(language);
    try {
      await ui.selectFile(new File(['data'], 'draft.pdf'));
      await ui.change('form input[type="text"]', 'Keep this draft');
      await ui.change('input[type="search"]', 'LAYOUT');
      assert.equal(ui.container.querySelectorAll('article').length, 1);
      assert.match(ui.container.querySelector('article')?.textContent ?? '', /plan.pdf/);
      await ui.change('select[aria-label]', 'Permits');
      assert.equal(ui.container.querySelector('article'), null);
      assert.match(ui.container.textContent ?? '', language === 'ar' ? /لا توجد وثائق تطابق/ : /Aucun document ne correspond/);
      await ui.click(language === 'ar' ? 'مسح التصفية' : 'Effacer les filtres');
      assert.equal(ui.container.querySelectorAll('article').length, 2);
      assert.equal(ui.state.reads.length, 1, 'local filters do not fetch or change access scope');
      const planned = [...ui.container.querySelectorAll('button')].find((item) => item.textContent?.includes('DocumentLink'));
      assert.ok(planned);
      await act(async () => planned.click());
      await ui.click(language === 'ar' ? 'البقاء في النموذج' : 'Rester sur le formulaire');
      assert.equal((ui.container.querySelector('form input[type="text"]') as HTMLInputElement).value, 'Keep this draft');
      await act(async () => planned.click());
      await ui.click(language === 'ar' ? 'تجاهل والمتابعة' : 'Abandonner et continuer');
      assert.equal(ui.state.dirty, false);
      assert.equal(ui.state.uploads.length, 0);
    } finally { await ui.cleanup(); }
  });

  test(`documents (${language}) obsolete list and upload completions do not affect another project`, async () => {
    const ui = await mount(language);
    try {
      const oldRead = deferred<ProjectDocumentDto[]>();
      ui.state.list = () => oldRead.promise;
      await ui.click(language === 'ar' ? 'تحديث القائمة' : 'Actualiser');
      ui.state.list = async () => [document('NEW-PROJECT')];
      await ui.renderProject('project-2');
      await act(async () => oldRead.resolve([document('OLD-PROJECT')]));
      assert.match(ui.container.textContent ?? '', /NEW-PROJECT/);
      assert.doesNotMatch(ui.container.textContent ?? '', /OLD-PROJECT/);
      const upload = deferred<ProjectDocumentDto>();
      ui.state.upload = () => upload.promise;
      await ui.selectFile(new File(['data'], 'old-project-draft.pdf'));
      await ui.submit('input[type="file"]');
      await ui.renderProject('project-3');
      await ui.change('form input[type="text"]', 'New project draft');
      const readsBefore = ui.state.reads.length;
      await act(async () => upload.resolve(document('OLD-UPLOAD')));
      assert.equal(ui.state.reads.length, readsBefore, 'obsolete write must not reload the old project');
      assert.equal((ui.container.querySelector('form input[type="text"]') as HTMLInputElement).value, 'New project draft');
      assert.doesNotMatch(ui.container.textContent ?? '', /old-project-draft.pdf|OLD-UPLOAD/);
    } finally { await ui.cleanup(); }
  });

  test(`documents (${language}) language change does not unlock a pending upload`, async () => {
    const ui = await mount(language);
    try {
      const upload = deferred<ProjectDocumentDto>();
      ui.state.upload = () => upload.promise;
      await ui.selectFile(new File(['data'], 'language-draft.pdf'));
      await ui.submit('input[type="file"]');
      await ui.renderProject('project', language === 'ar' ? 'fr' : 'ar');
      assert.ok(ui.container.querySelector('form fieldset:disabled'));
      await ui.submit('input[type="file"]');
      assert.equal(ui.state.uploads.length, 1);
      await act(async () => upload.resolve(document('uploaded')));
      assert.equal(ui.state.dirty, false);
      assert.equal(ui.container.querySelector('form fieldset:disabled'), null);
      assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', language === 'ar' ? /téléversé/ : /تم رفع/);
    } finally { await ui.cleanup(); }
  });
}

test('document read-only viewing and download errors never expose uploads or create a stale cross-project download', async () => {
  const ui = await mount('fr', false);
  const originalCreate = URL.createObjectURL;
  let objectUrls = 0;
  URL.createObjectURL = () => { ++objectUrls; return 'blob:test'; };
  try {
    assert.equal(ui.container.querySelector('form'), null);
    await ui.change('input[type="search"]', 'plan.pdf');
    const blob = deferred<Blob>();
    ui.state.download = () => blob.promise;
    await ui.click('Télécharger');
    assert.equal(ui.button('Télécharger').disabled, true);
    await ui.renderProject('another-project');
    await act(async () => blob.resolve(new Blob(['old file'])));
    assert.equal(objectUrls, 0, 'a prior project download cannot be delivered into the new view');
    ui.state.download = async () => { throw new ApiError(403, 'PROJECT_ACCESS_DENIED', 'Denied'); };
    await ui.change('input[type="search"]', 'plan.pdf');
    await ui.click('Télécharger');
    assert.ok(ui.container.querySelector('[role="alert"]'));
    assert.equal(ui.button('Télécharger').disabled, false);
    assert.equal(ui.state.uploads.length, 0);
    assert.equal(objectUrls, 0);
  } finally { await ui.cleanup(); URL.createObjectURL = originalCreate; }
});

test('metadata lifecycle edits metadata with the expected stamp and never offers hard delete', async () => {
  const ui = await mount('fr');
  try {
    await ui.click('Édition métadonnées & archivage souple');
    const toggle = ui.container.querySelector('input[type="checkbox"]') as HTMLElement | null;
    assert.ok(toggle, 'archived visibility toggle is available to document managers');
    await act(async () => toggle.click());
    assert.ok(ui.state.archivedFlags.includes(true), 'toggling reloads with includeArchived=true');
    await ui.click('Modifier les métadonnées');
    await ui.change('form input[maxlength="500"]', 'Updated description');
    await ui.change('form input[maxlength="64"]', 'statutory-7y');
    await ui.change('form select', 'Permits');
    await ui.submit('form input[maxlength="500"]');
    assert.equal(ui.state.updates.length, 1);
    assert.equal(ui.state.updates[0].fileId, 'plan');
    assert.equal(ui.state.updates[0].payload.description, 'Updated description');
    assert.equal(ui.state.updates[0].payload.retentionClass, 'statutory-7y');
    assert.equal(ui.state.updates[0].payload.category, 'Permits');
    assert.equal(ui.state.updates[0].payload.expectedConcurrencyStamp, 'v1');
    assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /mises à jour/);
    assert.ok(![...ui.container.querySelectorAll('button')].some((item) => /supprimer|delete|حذف/i.test(item.textContent ?? '')),
      'no hard-delete action is offered anywhere');
  } finally { await ui.cleanup(); }
});

test('metadata lifecycle archives only with a documented reason and restores archived documents', async () => {
  const ui = await mount('fr');
  try {
    await ui.click('Édition métadonnées & archivage souple');
    await ui.click('Archiver');
    await ui.submit('form textarea');
    assert.equal(ui.state.archives.length, 0, 'empty reason is rejected client-side');
    assert.match(ui.container.querySelector('[role="alert"]')?.textContent ?? '', /raison est requise/);
    await ui.change('form textarea', 'Superseded revision');
    await ui.submit('form textarea');
    assert.equal(ui.state.archives.length, 1);
    assert.equal(ui.state.archives[0].reason, 'Superseded revision');
    assert.equal(ui.state.archives[0].stamp, 'v1');

    const archivedDoc: ProjectDocumentDto = {
      ...document('old'), lifecycleState: 'Archived', archivedAtUtc: '2026-12-01T09:00:00Z',
      retentionClass: 'statutory-7y', concurrencyStamp: 'v9',
    };
    ui.state.list = async () => [archivedDoc];
    await ui.click('Actualiser');
    assert.match(ui.container.textContent ?? '', /Archivé/);
    assert.match(ui.container.textContent ?? '', /statutory-7y/);
    await ui.click('Modifier les métadonnées');
    assert.ok((ui.container.querySelector('form select') as HTMLSelectElement).disabled,
      'archived documents cannot be reclassified before restore');
    await ui.click('Annuler');
    await ui.click('Restaurer');
    await ui.change('form textarea', 'Besoin du dossier');
    await ui.submit('form textarea');
    assert.equal(ui.state.restores.length, 1);
    assert.equal(ui.state.restores[0].reason, 'Besoin du dossier');
    assert.equal(ui.state.restores[0].stamp, 'v9');
  } finally { await ui.cleanup(); }
});

test('metadata lifecycle stale-stamp conflicts close the form and refresh without a blind retry', async () => {
  const ui = await mount('fr');
  try {
    await ui.click('Édition métadonnées & archivage souple');
    const readsBefore = ui.state.reads.length;
    await ui.click('Modifier les métadonnées');
    ui.state.update = async () => { throw new ApiError(409, 'FILE_STALE_METADATA_UPDATE', 'Stale'); };
    await ui.change('form input[maxlength="500"]', 'Will not stick');
    await ui.submit('form input[maxlength="500"]');
    assert.equal(ui.state.updates.length, 1);
    assert.ok(ui.container.querySelector('[role="alert"]'));
    assert.equal(ui.container.querySelector('form'), null, 'the conflicted form must close');
    assert.equal(ui.state.reads.length, readsBefore + 1, 'state drift triggers exactly one refresh');
  } finally { await ui.cleanup(); }
});

test('metadata lifecycle Arabic labels enforce the required lifecycle reason', async () => {
  const ui = await mount('ar');
  try {
    await ui.click('تحرير البيانات الوصفية والأرشفة المرنة');
    await ui.click('أرشفة');
    await ui.submit('form textarea');
    assert.match(ui.container.querySelector('[role="alert"]')?.textContent ?? '', /السبب مطلوب/);
    await ui.change('form textarea', 'نسخة قديمة');
    await ui.submit('form textarea');
    assert.equal(ui.state.archives.length, 1);
    assert.equal(ui.state.archives[0].reason, 'نسخة قديمة');
    assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /تمت أرشفة/);
  } finally { await ui.cleanup(); }
});

// ===== P2-02b: typed DocumentLink panel =====

function linkRow(id: string, overrides: Partial<DocumentLinkDto> = {}): DocumentLinkDto {
  return {
    id, projectId: 'project', storedFileId: 'plan', storedFileName: 'plan.pdf', storedFileLifecycleState: 'Active',
    linkRole: 'HOLD_ATTACHMENT', reservationId: 'res-1', salesContractId: null, contractVersionId: null,
    milestoneEvidenceId: null, paymentReceiptId: null, partyId: null,
    createdByUserId: 'operator', createdByFullName: 'Operator', createdAtUtc: '2026-12-10T10:00:00Z',
    supersededAtUtc: null, supersededByUserId: null, supersedeReason: null, ...overrides,
  };
}

async function mountLinks(language: AppLanguage = 'fr') {
  const original = {
    listProjectDocuments: apiClient.listProjectDocuments,
    listDocumentLinks: apiClient.listDocumentLinks,
    createDocumentLink: apiClient.createDocumentLink,
    supersedeDocumentLink: apiClient.supersedeDocumentLink,
    listProjectSalesReservations: apiClient.listProjectSalesReservations,
    searchPartyDirectory: apiClient.searchPartyDirectory,
    listDocumentLinksByTarget: apiClient.listDocumentLinksByTarget,
  };
  const state = {
    linkReads: [] as { fileId: string; includeSuperseded: boolean }[],
    creates: [] as { fileId: string; payload: { linkRole: string; reservationId?: string | null; partyId?: string | null } }[],
    supersedes: [] as { fileId: string; linkId: string; reason: string }[],
    partySearches: [] as string[],
    links: [] as DocumentLinkDto[],
    createResult: async (_payload: unknown): Promise<DocumentLinkDto> => linkRow('created-link'),
    supersedeResult: async (_linkId: string, _reason: string): Promise<DocumentLinkDto> => linkRow('superseded-link'),
  };
  apiClient.listProjectDocuments = async () => [document('plan'), document('permit', 'Permits')];
  apiClient.listDocumentLinks = (_project, fileId, includeSuperseded) => {
    state.linkReads.push({ fileId, includeSuperseded: includeSuperseded ?? false });
    return Promise.resolve(state.links);
  };
  apiClient.createDocumentLink = (_project, fileId, payload) => {
    state.creates.push({ fileId, payload: payload as { linkRole: string; reservationId?: string | null; partyId?: string | null } });
    return state.createResult(payload);
  };
  apiClient.supersedeDocumentLink = (_project, fileId, linkId, reason) => {
    state.supersedes.push({ fileId, linkId, reason });
    return state.supersedeResult(linkId, reason);
  };
  apiClient.listProjectSalesReservations = () => Promise.resolve([
    {
      id: 'res-1', projectId: 'project', propertyUnitId: 'unit-1', unitNumber: 'A-01', projectCustomerId: 'cust-1',
      customerName: 'Amine Client', reservationNumber: 'RES-0001', status: 'Active',
      reservedAtUtc: '2026-12-01T09:00:00Z', expiresAtUtc: '2026-12-20T09:00:00Z', closedAtUtc: null,
      closedByUserId: null, closeReason: null, createdByUserId: 'operator', createdAtUtc: '2026-12-01T09:00:00Z',
      concurrencyStamp: 'r1', reviewRequiredAtUtc: null, reviewCompletedAtUtc: null, isAwaitingReview: false,
    } as ProjectSalesReservationDto,
  ]);
  apiClient.searchPartyDirectory = (query) => {
    state.partySearches.push(query);
    return Promise.resolve([{ id: 'party-1', kind: 'Person', displayName: 'Karima Client', concurrencyStamp: 'p1' } as PartyDirectoryItemDto]);
  };
  apiClient.listDocumentLinksByTarget = () => Promise.resolve([]);
  const element = () => createElement(ProjectDocumentsModal, {
    project: { id: 'project', code: 'project' } as ProjectDto, language, canUpload: true, mode: 'embedded',
  });
  const ui = await renderReact(element());
  return {
    ...ui, state,
    cleanup: async () => { await ui.cleanup(); Object.assign(apiClient, original); },
  };
}

test('document links create a typed HOLD_ATTACHMENT link and reveal superseded history on demand', async () => {
  const ui = await mountLinks('fr');
  try {
    ui.state.links = [linkRow('l1'), linkRow('l2', {
      supersededAtUtc: '2026-12-11T09:00:00Z', supersededByUserId: 'operator', supersedeReason: 'Renumbered',
    })];
    await ui.click('Liens structurés DocumentLink');
    await ui.change('select[aria-label="Document du lien"]', 'plan');
    assert.equal(ui.state.linkReads.at(-1)?.includeSuperseded, false, 'default listing hides superseded rows');
    await ui.change('select[aria-label="Cible réservation"]', 'res-1');
    await ui.submit('select[aria-label="Rôle du lien"]');
    assert.equal(ui.state.creates.length, 1);
    assert.equal(ui.state.creates[0].fileId, 'plan');
    assert.equal(ui.state.creates[0].payload.linkRole, 'HOLD_ATTACHMENT');
    assert.equal(ui.state.creates[0].payload.reservationId, 'res-1');
    assert.equal(ui.state.creates[0].payload.partyId, undefined, 'only the typed role target is sent');
    assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /créé/);
    const historyToggle = ui.container.querySelector('input[aria-label="Afficher les liens remplacés"]') as HTMLInputElement;
    assert.ok(historyToggle, 'superseded-history toggle is available');
    await act(async () => historyToggle.click());
    assert.equal(ui.state.linkReads.at(-1)?.includeSuperseded, true, 'history toggle reloads with includeSuperseded=true');
  } finally { await ui.cleanup(); }
});

test('document links 400 keeps the create form open while 409 resets the draft and refreshes once', async () => {
  const ui = await mountLinks('fr');
  try {
    await ui.click('Liens structurés DocumentLink');
    await ui.change('select[aria-label="Document du lien"]', 'plan');
    const readsBeforeDenial = ui.state.linkReads.length;
    ui.state.createResult = async () => { throw new ApiError(400, 'DOCUMENT_LINK_TARGET_INVALID', 'Invalid'); };
    await ui.change('select[aria-label="Cible réservation"]', 'res-1');
    await ui.submit('select[aria-label="Rôle du lien"]');
    assert.equal(ui.state.creates.length, 1);
    assert.match(ui.container.querySelector('[role="alert"]')?.textContent ?? '', /cible|target/i);
    assert.ok(ui.container.querySelector('select[aria-label="Rôle du lien"]'), '400/403 keep the form open');
    assert.equal(ui.state.linkReads.length, readsBeforeDenial, 'validation failures do not trigger a reload');

    ui.state.createResult = async () => { throw new ApiError(409, 'DOCUMENT_LINK_EXISTS', 'Exists'); };
    await ui.submit('select[aria-label="Rôle du lien"]');
    assert.equal(ui.state.creates.length, 2);
    assert.equal(ui.state.linkReads.length, readsBeforeDenial + 1, 'conflicts refresh exactly once');
    const reservationSelect = ui.container.querySelector('select[aria-label="Cible réservation"]') as HTMLSelectElement;
    assert.equal(reservationSelect.value, '', 'the conflicted target draft is reset — never a blind retry');
  } finally { await ui.cleanup(); }
});

test('document links supersede requires a documented reason and closes on stale conflicts', async () => {
  const ui = await mountLinks('fr');
  try {
    ui.state.links = [linkRow('l1')];
    await ui.click('Liens structurés DocumentLink');
    await ui.change('select[aria-label="Document du lien"]', 'plan');
    await ui.click('Remplacer le lien (motif requis)');
    await ui.submit('form textarea');
    assert.equal(ui.state.supersedes.length, 0, 'empty reason is rejected client-side');
    assert.match(ui.container.querySelector('[role="alert"]')?.textContent ?? '', /motif/);
    await ui.change('form textarea', 'Réservation renumérotée');
    await ui.submit('form textarea');
    assert.equal(ui.state.supersedes.length, 1);
    assert.equal(ui.state.supersedes[0].linkId, 'l1');
    assert.equal(ui.state.supersedes[0].reason, 'Réservation renumérotée');
    assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /remplacé/);

    await ui.click('Remplacer le lien (motif requis)');
    ui.state.supersedeResult = async () => { throw new ApiError(409, 'DOCUMENT_LINK_ALREADY_SUPERSEDED', 'Stale'); };
    const readsBefore = ui.state.linkReads.length;
    await ui.change('form textarea', 'Trop tard');
    await ui.submit('form textarea');
    assert.equal(ui.state.supersedes.length, 2);
    assert.ok(ui.container.querySelector('[role="alert"]'));
    assert.equal(ui.container.querySelector('form[aria-label="Formulaire de remplacement du lien"]'), null,
      'the conflicted supersede form must close');
    assert.equal(ui.state.linkReads.length, readsBefore + 1, 'state drift triggers exactly one refresh');
  } finally { await ui.cleanup(); }
});

test('document links Arabic labels, disabled planned roles and PARTY_KYC party search', async () => {
  const ui = await mountLinks('ar');
  try {
    ui.state.links = [linkRow('k1', { linkRole: 'PARTY_KYC', reservationId: null, partyId: 'party-1' })];
    await ui.click('الروابط المهيكلة DocumentLink');
    await ui.change('select[aria-label="وثيقة الرابط"]', 'plan');
    assert.match(ui.container.textContent ?? '', /وثائق هوية طرف/);
    await ui.change('select[aria-label="دور الرابط"]', 'PARTY_KYC');
    const roleSelect = ui.container.querySelector('select[aria-label="دور الرابط"]') as HTMLSelectElement;
    const planned = roleSelect.querySelector('option[value="CONTRACT_ATTACHMENT"]') as HTMLOptionElement;
    assert.ok(planned.disabled, 'planned module roles stay disabled');
    await ui.change('input[aria-label="بحث عن الطرف"]', 'Karima');
    await ui.click('بحث');
    assert.deepEqual(ui.state.partySearches, ['Karima']);
    await ui.click('Karima Client');
    await ui.submit('select[aria-label="دور الرابط"]');
    assert.equal(ui.state.creates.length, 1);
    assert.equal(ui.state.creates[0].payload.linkRole, 'PARTY_KYC');
    assert.equal(ui.state.creates[0].payload.partyId, 'party-1');
    assert.match(ui.container.querySelector('[role="status"]')?.textContent ?? '', /تم إنشاء الرابط/);
  } finally { await ui.cleanup(); }
});
