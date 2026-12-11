import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { Download, FileText, LoaderCircle, Upload, X } from 'lucide-react';
import type { AppLanguage, ProjectDocumentDto, ProjectDto } from '@/types/erp';
import { apiClient, ApiError } from '@/core/api/apiClient';
import { translateApiError } from '@/core/localization/translations';
import { Modal } from '@/shared/components/Modal';
import { ConfirmDialog } from '@/shared/components/StateViews';

interface ProjectDocumentsModalProps {
  project: ProjectDto;
  language: AppLanguage;
  canUpload: boolean;
  canReviewSensitivity?: boolean;
  mode?: 'modal' | 'embedded';
  onClose?: () => void;
  onDirtyChange?: (dirty: boolean) => void;
}

const MAX_DOCUMENT_BYTES = 25 * 1024 * 1024;

const CATEGORIES = [
  { code: 'Legal', ar: 'وثائق قانونية', fr: 'Documents juridiques' },
  { code: 'LandAndTitle', ar: 'عقود وملكية الأرض', fr: 'Foncier et propriété' },
  { code: 'Permits', ar: 'الرخص والتراخيص', fr: 'Permis et autorisations' },
  { code: 'Plans', ar: 'المخططات', fr: 'Plans' },
  { code: 'Engineering', ar: 'الدراسات التقنية والهندسية', fr: 'Études techniques' },
  { code: 'Commercial', ar: 'وثائق تجارية', fr: 'Documents commerciaux' },
  { code: 'Financial', ar: 'وثائق مالية', fr: 'Documents financiers' },
  { code: 'Correspondence', ar: 'المراسلات', fr: 'Correspondances' },
  { code: 'Other', ar: 'أخرى', fr: 'Autres' },
] as const;

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

function formatDate(value: string, language: AppLanguage): string {
  return new Intl.DateTimeFormat(language === 'ar' ? 'ar-DZ' : 'fr-FR', {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(new Date(value));
}

function categoryLabel(category: string, language: AppLanguage): string {
  const found = CATEGORIES.find((item) => item.code === category);
  return found ? (language === 'ar' ? found.ar : found.fr) : category;
}

export function ProjectDocumentsModal({
  project,
  language,
  canUpload,
  canReviewSensitivity = false,
  mode = 'modal',
  onClose,
  onDirtyChange,
}: ProjectDocumentsModalProps) {
  const isArabic = language === 'ar';
  const [subView, setSubView] = useState<'vault' | 'metadataPlanned' | 'linksPlanned' | 'retentionPlanned'>('vault');
  const [documents, setDocuments] = useState<ProjectDocumentDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [category, setCategory] = useState<string>('Other');
  // Fail closed: identity sensitivity is the default unless explicitly changed.
  const [identitySensitive, setIdentitySensitive] = useState(true);
  const [reviewChoice, setReviewChoice] = useState<{ document: ProjectDocumentDto; isIdentity: boolean } | null>(null);
  const [reviewing, setReviewing] = useState(false);
  const reviewRequest = useRef<object | null>(null);
  const [description, setDescription] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [uploadSuccess, setUploadSuccess] = useState<string | null>(null);
  const [query, setQuery] = useState('');
  const [categoryFilter, setCategoryFilter] = useState('');
  const listRequest = useRef(0);
  const viewLifetime = useRef<object | null>(null);
  const uploadRequest = useRef<object | null>(null);
  const downloadRequest = useRef<object | null>(null);
  const fileInput = useRef<HTMLInputElement | null>(null);
  const [submitting, setSubmitting] = useState(false);
  const [downloadingId, setDownloadingId] = useState<string | null>(null);
  // P2-01 lifecycle: metadata edit + soft archive/restore.
  const [showArchived, setShowArchived] = useState(false);
  const [lifecycleTarget, setLifecycleTarget] = useState<
    { document: ProjectDocumentDto; kind: 'edit' | 'archive' | 'restore' } | null>(null);
  const [editDescription, setEditDescription] = useState('');
  const [editCategory, setEditCategory] = useState('Other');
  const [editRetention, setEditRetention] = useState('');
  const [lifecycleReason, setLifecycleReason] = useState('');
  const [actionError, setActionError] = useState<string | null>(null);
  const [actionSuccess, setActionSuccess] = useState<string | null>(null);
  const [actionBusy, setActionBusy] = useState(false);
  const actionRequest = useRef<object | null>(null);
  const [pendingAction, setPendingAction] = useState<
    | { kind: 'close' }
    | { kind: 'subView'; target: 'vault' | 'metadataPlanned' | 'linksPlanned' | 'retentionPlanned' }
    | null
  >(null);

  const normalizedQuery = query.trim().normalize('NFKC').toLocaleLowerCase();
  const visibleDocuments = documents.filter((item) =>
    (!categoryFilter || item.category === categoryFilter) &&
    (!normalizedQuery || [item.originalFileName, item.description]
      .some((value) => value?.normalize('NFKC').toLocaleLowerCase().includes(normalizedQuery))));

  const isDirty = canUpload && (selectedFile !== null || description.trim() !== '' || category !== 'Other' || !identitySensitive);

  useEffect(() => {
    onDirtyChange?.(isDirty);
  }, [isDirty, onDirtyChange]);

  useEffect(() => {
    return () => {
      onDirtyChange?.(false);
    };
  }, [onDirtyChange]);

  const resetUploadDraft = () => {
    setSelectedFile(null);
    setDescription('');
    setCategory('Other');
    setIdentitySensitive(true);
    if (fileInput.current) fileInput.current.value = '';
  };

  const requestClose = () => {
    if (uploadRequest.current || reviewRequest.current || actionRequest.current) return;
    if (isDirty || lifecycleTarget) {
      setPendingAction({ kind: 'close' });
      return;
    }
    onClose?.();
  };

  const requestSwitchSubView = (target: 'vault' | 'metadataPlanned' | 'linksPlanned' | 'retentionPlanned') => {
    if (uploadRequest.current || reviewRequest.current || actionRequest.current || target === subView) return;
    if (isDirty || lifecycleTarget) {
      setPendingAction({ kind: 'subView', target });
      return;
    }
    setSubView(target);
  };

  const loadDocuments = useCallback(async () => {
    const request = ++listRequest.current;
    setDocuments([]);
    setLoading(true);
    setLoadError(null);
    try {
      const result = await apiClient.listProjectDocuments(project.id, showArchived);
      if (request === listRequest.current) setDocuments(result);
    } catch (err) {
      if (request !== listRequest.current) return;
      setLoadError(err instanceof ApiError
        ? translateApiError(err.code, err.message, language)
        : (isArabic ? 'تعذر تحميل وثائق المشروع.' : 'Impossible de charger les documents du projet.'));
    } finally {
      if (request === listRequest.current) setLoading(false);
    }
  }, [project.id, isArabic, showArchived]);

  useEffect(() => {
    viewLifetime.current = { projectId: project.id };
    uploadRequest.current = null;
    downloadRequest.current = null;
    reviewRequest.current = null;
    setReviewChoice(null);
    setReviewing(false);
    setIdentitySensitive(true);
    setSubmitting(false);
    setDownloadingId(null);
    setSelectedFile(null);
    setDescription('');
    setCategory('Other');
    if (fileInput.current) fileInput.current.value = '';
    setQuery('');
    setCategoryFilter('');
    setSubView('vault');
    setShowArchived(false);
    setLifecycleTarget(null);
    setEditDescription('');
    setEditCategory('Other');
    setEditRetention('');
    setLifecycleReason('');
    setActionError(null);
    setActionSuccess(null);
    setActionBusy(false);
    actionRequest.current = null;
    setPendingAction(null);
    setError(null);
    setUploadSuccess(null);
    return () => { viewLifetime.current = null; };
  }, [project.id]);

  useEffect(() => {
    void loadDocuments();
    return () => { ++listRequest.current; };
  }, [loadDocuments]);

  const handleUpload = async (event: FormEvent) => {
    event.preventDefault();
    if (!canUpload || uploadRequest.current || reviewRequest.current) return;
    setError(null);
    setUploadSuccess(null);

    if (!selectedFile) {
      setError(isArabic ? 'اختر ملفاً أولاً.' : 'Sélectionnez d’abord un fichier.');
      return;
    }
    if (selectedFile.size <= 0 || selectedFile.size > MAX_DOCUMENT_BYTES) {
      setError(isArabic
        ? 'حجم الملف يجب أن يكون أكبر من صفر ولا يتجاوز 25 ميغابايت.'
        : 'Le fichier doit être non vide et ne pas dépasser 25 Mo.');
      return;
    }

    const form = new FormData();
    form.append('file', selectedFile, selectedFile.name);
    form.append('category', category);
    form.append('isCustomerIdentitySensitive', String(identitySensitive));
    form.append('description', description.trim());

    const lifetime = viewLifetime.current;
    const request = {};
    uploadRequest.current = request;
    setSubmitting(true);
    try {
      await apiClient.uploadProjectDocument(project.id, form);
      if (lifetime !== viewLifetime.current) return;
      setUploadSuccess(selectedFile.name);
      resetUploadDraft();
      await loadDocuments();
    } catch (err) {
      if (lifetime !== viewLifetime.current) return;
      setError(err instanceof ApiError
        ? translateApiError(err.code, err.message, language)
        : (isArabic ? 'فشل رفع الوثيقة إلى الخادم المحلي.' : 'Échec du téléversement vers le serveur local.'));
    } finally {
      if (uploadRequest.current === request) uploadRequest.current = null;
      if (lifetime === viewLifetime.current) setSubmitting(false);
    }
  };

  const handleReview = async () => {
    if (!canReviewSensitivity || !reviewChoice || reviewRequest.current || uploadRequest.current) return;
    const { document, isIdentity } = reviewChoice;
    const lifetime = viewLifetime.current;
    const request = {};
    reviewRequest.current = request;
    setReviewing(true);
    setError(null);
    try {
      await apiClient.reviewProjectDocumentSensitivity(project.id, document.id, isIdentity, document.concurrencyStamp);
      if (lifetime !== viewLifetime.current) return;
      setReviewChoice(null);
      await loadDocuments();
    } catch (err) {
      if (lifetime !== viewLifetime.current) return;
      setReviewChoice(null);
      setError(err instanceof ApiError ? translateApiError(err.code, err.message, language)
        : (isArabic ? 'تعذرت مراجعة الوثيقة. حدّث القائمة قبل المحاولة مجدداً.' : 'Impossible de vérifier le résultat. Rechargez la liste avant de réessayer.'));
      // A network error may have occurred after commit. Never offer a blind retry.
      await loadDocuments();
    } finally {
      if (reviewRequest.current === request) reviewRequest.current = null;
      if (lifetime === viewLifetime.current) setReviewing(false);
    }
  };

  const handleDownload = async (item: ProjectDocumentDto) => {
    if (downloadRequest.current || loading || loadError) return;
    const request = {};
    const lifetime = viewLifetime.current;
    downloadRequest.current = request;
    setError(null);
    setDownloadingId(item.id);
    try {
      const blob = await apiClient.downloadProjectDocument(project.id, item.id);
      if (lifetime !== viewLifetime.current) return;
      const objectUrl = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = objectUrl;
      anchor.download = item.originalFileName;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      window.setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
    } catch (err) {
      if (lifetime !== viewLifetime.current) return;
      setError(err instanceof ApiError
        ? translateApiError(err.code, err.message, language)
        : (isArabic ? 'تعذر تنزيل الوثيقة.' : 'Impossible de télécharger le document.'));
    } finally {
      if (downloadRequest.current === request) downloadRequest.current = null;
      if (lifetime === viewLifetime.current) setDownloadingId(null);
    }
  };

  const startLifecycle = (kind: 'edit' | 'archive' | 'restore', item: ProjectDocumentDto) => {
    setActionError(null);
    setActionSuccess(null);
    setEditDescription(item.description ?? '');
    setEditCategory(item.category);
    setEditRetention(item.retentionClass ?? '');
    setLifecycleReason('');
    setLifecycleTarget({ document: item, kind });
  };

  const handleLifecycleAction = async (event: FormEvent) => {
    event.preventDefault();
    if (!lifecycleTarget || actionRequest.current || uploadRequest.current || reviewRequest.current) return;
    const { document: target, kind } = lifecycleTarget;
    const reason = lifecycleReason.trim();
    if (kind !== 'edit' && !reason) {
      setActionError(isArabic
        ? 'السبب مطلوب ولا يتجاوز 500 حرف.'
        : 'Une raison est requise et ne doit pas dépasser 500 caractères.');
      return;
    }
    const lifetime = viewLifetime.current;
    const request = {};
    actionRequest.current = request;
    setActionBusy(true);
    setActionError(null);
    setActionSuccess(null);
    try {
      if (kind === 'edit') {
        await apiClient.updateProjectDocumentMetadata(project.id, target.id, {
          description: editDescription.trim() || null,
          category: editCategory,
          retentionClass: editRetention.trim() || null,
          expectedConcurrencyStamp: target.concurrencyStamp,
        });
      } else if (kind === 'archive') {
        await apiClient.archiveProjectDocument(project.id, target.id, reason, target.concurrencyStamp);
      } else {
        await apiClient.restoreProjectDocument(project.id, target.id, reason, target.concurrencyStamp);
      }
      if (lifetime !== viewLifetime.current) return;
      setActionSuccess(kind === 'edit'
        ? (isArabic ? `تم تحديث بيانات «${target.originalFileName}».` : `Métadonnées de « ${target.originalFileName} » mises à jour.`)
        : kind === 'archive'
          ? (isArabic ? `تمت أرشفة «${target.originalFileName}» بنجاح.` : `« ${target.originalFileName} » a été archivé.`)
          : (isArabic ? `تمت استعادة «${target.originalFileName}» من الأرشيف.` : `« ${target.originalFileName} » a été restauré.`));
      setLifecycleTarget(null);
      await loadDocuments();
    } catch (err) {
      if (lifetime !== viewLifetime.current) return;
      const code = err instanceof ApiError ? err.code : null;
      setActionError(err instanceof ApiError
        ? translateApiError(err.code, err.message, language)
        : (isArabic
            ? 'تعذّر إتمام العملية. حدّث القائمة قبل المحاولة مجدداً.'
            : 'Action impossible. Rechargez la liste avant de réessayer.'));
      // Conflicts or unknown failures may mean the server state moved on: never offer a blind retry.
      if (code === null || code === 'CONCURRENCY_CONFLICT' || code === 'FILE_STALE_METADATA_UPDATE' ||
          code === 'FILE_ALREADY_ARCHIVED' || code === 'FILE_NOT_ARCHIVED' || code === 'FILE_ARCHIVED_METADATA_FROZEN') {
        setLifecycleTarget(null);
        await loadDocuments();
      }
    } finally {
      if (actionRequest.current === request) actionRequest.current = null;
      if (lifetime === viewLifetime.current) setActionBusy(false);
    }
  };

  const canListArchived = canUpload || canReviewSensitivity;

  const lifecycleForm = lifecycleTarget ? (
    <form
      onSubmit={handleLifecycleAction}
      aria-label={isArabic ? 'نموذج دورة حياة الوثيقة' : 'Formulaire du cycle de vie du document'}
      className="space-y-3 rounded-md border border-teal-300 bg-teal-50/60 p-4"
    >
      <fieldset disabled={actionBusy} className="space-y-3">
        <h3 className="text-sm font-bold text-slate-900">
          {lifecycleTarget.kind === 'edit'
            ? (isArabic ? 'تحرير البيانات الوصفية' : 'Modifier les métadonnées')
            : lifecycleTarget.kind === 'archive'
              ? (isArabic ? 'أرشفة مرنة (قابلة للاستعادة)' : 'Archivage souple (restaurable)')
              : (isArabic ? 'استعادة من الأرشيف' : 'Restaurer depuis les archives')}
          {' — '}
          <span className="font-normal break-all">{lifecycleTarget.document.originalFileName}</span>
        </h3>
        {lifecycleTarget.kind === 'edit' ? (
          <>
            <label className="block space-y-1.5 text-xs font-medium text-slate-700">
              <span>{isArabic ? 'الوصف' : 'Description'}</span>
              <input
                type="text" maxLength={500} value={editDescription}
                onChange={(event) => setEditDescription(event.target.value)}
                placeholder={isArabic ? 'وصف مختصر للوثيقة...' : 'Brève description du document...'}
                className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs"
              />
            </label>
            <label className="block space-y-1.5 text-xs font-medium text-slate-700">
              <span>{isArabic ? 'تصنيف الوثيقة' : 'Catégorie'}</span>
              <select
                value={editCategory}
                disabled={lifecycleTarget.document.lifecycleState === 'Archived'}
                onChange={(event) => setEditCategory(event.target.value)}
                className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs disabled:bg-slate-100"
              >
                {CATEGORIES.map((item) => (
                  <option key={item.code} value={item.code}>{isArabic ? item.ar : item.fr}</option>
                ))}
              </select>
              {lifecycleTarget.document.lifecycleState === 'Archived' && (
                <span className="text-[11px] font-normal text-amber-800">
                  {isArabic
                    ? 'الوثيقة المؤرشفة لا يُعاد تصنيفها — استعدها أولًا.'
                    : 'Un document archivé ne peut pas être reclassifié — restaurez-le d’abord.'}
                </span>
              )}
            </label>
            <label className="block space-y-1.5 text-xs font-medium text-slate-700">
              <span>{isArabic ? 'صنف الاحتفاظ (اختياري، يدوي)' : 'Classe de rétention (facultative, manuelle)'}</span>
              <input
                type="text" maxLength={64} value={editRetention}
                onChange={(event) => setEditRetention(event.target.value)}
                placeholder={isArabic ? 'مثال: statutory-7y' : 'Ex. : statutory-7y'}
                className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs"
              />
              <span className="text-[11px] font-normal text-slate-500">
                {isArabic
                  ? 'قيمة يدوية بحد أقصى 64 محرفًا. الألزامات القانونية الاحتفاظية غير مفعّلة قبل مراجعة P2-03.'
                  : 'Valeur manuelle de 64 caractères maximum. Aucune durée réglementaire n’est contraignante avant la revue P2-03.'}
              </span>
            </label>
          </>
        ) : (
          <label className="block space-y-1.5 text-xs font-medium text-slate-700">
            <span>{lifecycleTarget.kind === 'archive'
              ? (isArabic ? 'سبب الأرشفة (مطلوب)' : 'Motif de l’archivage (obligatoire)')
              : (isArabic ? 'سبب الاستعادة (مطلوب)' : 'Motif de la restauration (obligatoire)')}</span>
            <textarea
              rows={3} maxLength={500} value={lifecycleReason}
              onChange={(event) => setLifecycleReason(event.target.value)}
              placeholder={isArabic ? 'توثيق السبب يُحفظ في سجل التدقيق...' : 'Le motif est conservé dans le journal d’audit...'}
              className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs"
            />
            <span className="text-[11px] font-normal text-slate-500">
              {isArabic ? 'حتى 500 حرف.' : '500 caractères maximum.'}
            </span>
          </label>
        )}
        <div className="flex justify-end gap-2">
          <button
            type="button"
            onClick={() => { setLifecycleTarget(null); setActionError(null); }}
            className="rounded border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
          >
            {isArabic ? 'إلغاء' : 'Annuler'}
          </button>
          <button
            type="submit"
            className="inline-flex items-center gap-2 rounded bg-teal-800 px-4 py-2 text-xs font-semibold text-white hover:bg-teal-900 disabled:opacity-50"
          >
            {actionBusy && <LoaderCircle className="h-4 w-4 animate-spin" />}
            {lifecycleTarget.kind === 'edit'
              ? (isArabic ? 'حفظ التعديلات' : 'Enregistrer')
              : lifecycleTarget.kind === 'archive'
                ? (isArabic ? 'تأكيد الأرشفة' : 'Confirmer l’archivage')
                : (isArabic ? 'تأكيد الاستعادة' : 'Confirmer la restauration')}
          </button>
        </div>
      </fieldset>
    </form>
  ) : null;

  const metadataBody = (
    <div className="flex-1 space-y-5 overflow-y-auto p-5">
      {actionError && (
        <div role="alert" className="rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
          {actionError}
        </div>
      )}
      {actionSuccess && (
        <p role="status" className="rounded border border-teal-200 bg-teal-50 px-3 py-2 text-xs text-teal-950">
          {actionSuccess}
        </p>
      )}
      <p className="rounded border border-slate-200 bg-slate-50 px-3 py-2 text-xs text-slate-600">
        {isArabic
          ? 'الحذف الفعلي غير مدعوم إطلاقًا. الأرشفة المرنة مع توثيق السبب هي البديل المعتمد، وكل حلقة (أرشفة/استعادة) تبقى مسجّلة في سجل التدقيق مع الطابع الزمني.'
          : 'La suppression définitive n’est jamais proposée. L’archivage souple avec motif documenté est la seule voie ; chaque épisode (archivage/restauration) reste tracé dans le journal d’audit.'}
      </p>
      {loadError && (
        <div role="alert" className="space-y-2 rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
          <p>{loadError}</p>
          <button type="button" disabled={loading || submitting || actionBusy} onClick={() => void loadDocuments()} className="rounded border border-red-300 px-3 py-2">
            {isArabic ? 'إعادة تحميل الوثائق' : 'Recharger les documents'}
          </button>
        </div>
      )}
      {lifecycleForm}
      <section className="space-y-3">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h3 className="text-sm font-bold text-slate-900">
            {isArabic ? 'إدارة دورة حياة الوثائق' : 'Gestion du cycle de vie des documents'} ({documents.length})
          </h3>
          <div className="flex flex-wrap items-center gap-3">
            {canListArchived && (
              <label className="flex items-center gap-2 text-xs font-medium text-slate-700">
                <input
                  type="checkbox"
                  checked={showArchived}
                  onChange={(event) => setShowArchived(event.target.checked)}
                  className="rounded border-slate-300"
                />
                {isArabic ? 'عرض الوثائق المؤرشفة' : 'Afficher les documents archivés'}
              </label>
            )}
            <button
              type="button"
              onClick={() => void loadDocuments()}
              disabled={loading || submitting || actionBusy}
              className="text-xs font-medium text-teal-800 hover:underline disabled:opacity-50"
            >
              {isArabic ? 'تحديث القائمة' : 'Actualiser'}
            </button>
          </div>
        </div>
        {loading ? (
          <div className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
            <LoaderCircle className="h-4 w-4 animate-spin" />
            {isArabic ? 'جارٍ تحميل الوثائق...' : 'Chargement des documents...'}
          </div>
        ) : loadError ? null : visibleDocuments.length === 0 ? (
          <div className="rounded border border-dashed border-slate-300 px-4 py-10 text-center text-xs text-slate-500">
            {showArchived
              ? (isArabic ? 'لا توجد وثائق للعرض.' : 'Aucun document à afficher.')
              : canListArchived
                ? (isArabic
                    ? 'لا توجد وثائق نشطة حاليًا. فعّل «عرض الوثائق المؤرشفة» لعرض الأرشيف.'
                    : 'Aucun document actif. Cochez « Afficher les documents archivés » pour voir les archives.')
                : (isArabic ? 'لا توجد وثائق مسجلة لهذا المشروع بعد.' : 'Aucun document enregistré pour ce projet.')}
          </div>
        ) : (
          <div className="divide-y divide-slate-100 rounded border border-slate-200">
            {visibleDocuments.map((item) => (
              <article key={item.id} className="flex flex-col gap-3 p-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="min-w-0 space-y-1">
                  <div className="break-all text-xs font-semibold text-slate-900">{item.originalFileName}</div>
                  <div className="flex flex-wrap items-center gap-1.5 text-[11px]">
                    <span className="rounded bg-slate-100 px-2 py-0.5 text-slate-700">{categoryLabel(item.category, language)}</span>
                    {item.lifecycleState === 'Archived'
                      ? <span className="rounded bg-slate-300 px-2 py-0.5 font-bold text-slate-800">{isArabic ? 'مؤرشف' : 'Archivé'}{item.archivedAtUtc ? ` · ${formatDate(item.archivedAtUtc, language)}` : ''}</span>
                      : <span className="rounded bg-teal-100 px-2 py-0.5 font-bold text-teal-900">{isArabic ? 'نشط' : 'Actif'}</span>}
                    {item.retentionClass && (
                      <span className="rounded bg-indigo-50 px-2 py-0.5 text-indigo-800">
                        {isArabic ? 'صنف حفظ' : 'Rétention'}: {item.retentionClass}
                      </span>
                    )}
                    {item.restoredAtUtc && (
                      <span className="rounded bg-indigo-50 px-2 py-0.5 text-indigo-800">
                        {isArabic ? 'آخر استعادة' : 'Dernière restauration'}: {formatDate(item.restoredAtUtc, language)}
                      </span>
                    )}
                  </div>
                  {item.description && <p className="text-[11px] text-slate-500">{item.description}</p>}
                  <div className="text-[11px] text-slate-400">
                    {item.uploadedByFullName} · {formatDate(item.createdAtUtc, language)}
                  </div>
                </div>
                {canUpload && (
                  <div className="flex shrink-0 flex-wrap gap-2">
                    <button
                      type="button"
                      disabled={actionBusy || loading}
                      onClick={() => startLifecycle('edit', item)}
                      className="rounded border border-slate-300 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                      {isArabic ? 'تحرير البيانات الوصفية' : 'Modifier les métadonnées'}
                    </button>
                    {item.lifecycleState === 'Archived' ? (
                      <button
                        type="button"
                        disabled={actionBusy || loading}
                        onClick={() => startLifecycle('restore', item)}
                        className="rounded border border-teal-400 px-3 py-2 text-xs font-semibold text-teal-900 hover:bg-teal-50 disabled:opacity-50"
                      >
                        {isArabic ? 'استعادة' : 'Restaurer'}
                      </button>
                    ) : (
                      <button
                        type="button"
                        disabled={actionBusy || loading}
                        onClick={() => startLifecycle('archive', item)}
                        className="rounded border border-amber-400 px-3 py-2 text-xs font-semibold text-amber-900 hover:bg-amber-50 disabled:opacity-50"
                      >
                        {isArabic ? 'أرشفة' : 'Archiver'}
                      </button>
                    )}
                  </div>
                )}
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  );

  const title = isArabic ? 'وثائق المشروع' : 'Documents du projet';
  const closeLabel = isArabic ? 'إغلاق' : 'Fermer';

  const documentsBody = (
    <>
      {mode === 'embedded' && (
        <div className="flex flex-wrap gap-1.5 border-b border-slate-200 px-4 pt-3 bg-slate-50/70">
          {[
            { id: 'vault' as const, ar: 'وثائق المشروع (رفع/عرض/تنزيل)', fr: 'Documents projet (dépôt/lecture/téléchargement)' },
            { id: 'metadataPlanned' as const, ar: 'تحرير البيانات الوصفية والأرشفة المرنة', fr: 'Édition métadonnées & archivage souple' },
            { id: 'linksPlanned' as const, ar: 'الروابط المهيكلة DocumentLink (مخطط)', fr: 'Liens DocumentLink (Planifié)' },
            { id: 'retentionPlanned' as const, ar: 'سياسات الحفظ K-Full (مخطط)', fr: 'Rétention K-Full (Planifié)' },
          ].map((tab) => (
            <button
              key={tab.id}
              type="button"
              disabled={submitting} onClick={() => requestSwitchSubView(tab.id)}
              className={`px-3 py-2 text-xs font-semibold border-b-2 transition-colors whitespace-nowrap ${
                subView === tab.id
                  ? 'border-teal-800 text-teal-900 bg-white rounded-t'
                  : 'border-transparent text-slate-600 hover:text-slate-900'
              }`}
            >
              {isArabic ? tab.ar : tab.fr}
            </button>
          ))}
        </div>
      )}

      {mode === 'embedded' && subView === 'metadataPlanned' ? (
        metadataBody
      ) : mode === 'embedded' && subView !== 'vault' ? (
        <div className="p-5 text-xs text-slate-600">
          <div className="rounded-md border border-amber-200 bg-amber-50/70 p-4 text-amber-950 space-y-1.5">
            <div className="font-bold">
              {subView === 'linksPlanned'
                ? (isArabic ? 'الربط المهيكل بالسجلات التجارية والهندسية (DocumentLink) — مخطط' : 'Liens structurés vers contrats, lots et chantiers (DocumentLink) — Planifié')
                : (isArabic ? 'سياسات الاحتفاظ والأرشيف القانوني (K-Full) — مخطط' : 'Politiques de rétention et archivage probant (K-Full) — Planifié')}
            </div>
            <p className="leading-relaxed">
              {isArabic
                ? 'طبقة K-Min الحالية مفعّلة لرفع وثائق المشروع وعرضها وتنزيلها والتحقق التلقائي من بصمة SHA-256، وتحرير البيانات الوصفية والأرشفة المرنة (soft-archive). الروابط المهيكلة DocumentLink وسياسات الحفظ K-Full ما زالت مخططة للمرحلة القادمة.'
                : 'Le socle K-Min actif couvre le dépôt, la consultation, le téléchargement sécurisé, le contrôle SHA-256, l’édition des métadonnées après dépôt et l’archivage souple (soft-archive). Les liens DocumentLink et les politiques K-Full restent planifiés.'}
            </p>
          </div>
        </div>
      ) : (
        <div className="flex-1 space-y-5 overflow-y-auto p-5">
          {error && (
            <div role="alert" className="rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
              {error}
            </div>
          )}

          {uploadSuccess && <p role="status" className="rounded border border-teal-200 bg-teal-50 px-3 py-2 text-xs text-teal-950">
            {isArabic
              ? `تم رفع «${uploadSuccess}» إلى الخادم. لا تُعد رفعه إذا تعذر تحديث القائمة.`
              : `« ${uploadSuccess} » a été téléversé sur le serveur. Ne le renvoyez pas si le rechargement de la liste échoue.`}
          </p>}
          {loadError && <div role="alert" className="space-y-2 rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
            <p>{loadError}</p>
            <button type="button" disabled={loading || submitting} onClick={() => void loadDocuments()} className="rounded border border-red-300 px-3 py-2">
              {isArabic ? 'إعادة تحميل الوثائق' : 'Recharger les documents'}
            </button>
          </div>}

          {canUpload && (
            <form onSubmit={handleUpload} className="space-y-3 rounded-md border border-slate-200 bg-slate-50 p-4">
              <fieldset disabled={submitting} className="space-y-3">
              <h3 className="text-sm font-bold text-slate-900">
                {isArabic ? 'رفع وثيقة جديدة إلى الخادم المحلي' : 'Ajouter un document au serveur local'}
              </h3>
              <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
                <label className="block space-y-1.5 text-xs font-medium text-slate-700">
                  <span>{isArabic ? 'الملف' : 'Fichier'}</span>
                  <input
                    id="project-document-file"
                    ref={fileInput}
                    type="file"
                    accept=".pdf,.png,.jpg,.jpeg,.webp,.doc,.docx,.xls,.xlsx,.txt,.csv"
                    onChange={(event) => setSelectedFile(event.target.files?.[0] ?? null)}
                    className="block w-full rounded border border-slate-300 bg-white p-2 text-xs"
                  />
                  <span className="text-[11px] font-normal text-slate-500">
                    {isArabic ? 'PDF وصور ومستندات Office وTXT وCSV · الحد الأقصى 25 MB' : 'PDF, images, Office, TXT, CSV · 25 MB maximum'}
                  </span>
                </label>
                <label className="block space-y-1.5 text-xs font-medium text-slate-700">
                  <span>{isArabic ? 'تصنيف الوثيقة' : 'Catégorie'}</span>
                  <select
                    value={category}
                    onChange={(event) => setCategory(event.target.value)}
                    className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs"
                  >
                    {CATEGORIES.map((item) => (
                      <option key={item.code} value={item.code}>{isArabic ? item.ar : item.fr}</option>
                    ))}
                  </select>
                </label>
              </div>
              <label className="block space-y-1.5 text-xs font-medium text-slate-700">
                <span>{isArabic ? 'حساسية الوثيقة' : 'Sensibilité du document'}</span>
                <select value={identitySensitive ? 'identity' : 'general'} onChange={(event) => setIdentitySensitive(event.target.value === 'identity')}
                  className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs">
                  <option value="identity">{isArabic ? 'وثيقة هوية زبون — وصول مقيّد' : 'Pièce d’identité client — accès restreint'}</option>
                  <option value="general">{isArabic ? 'وثيقة عامة — ليست هوية زبون' : 'Document général — pas une pièce d’identité client'}</option>
                </select>
                <span className="text-[11px] font-normal text-slate-500">{isArabic
                  ? 'اختر عامة فقط إذا تأكدت أنها لا تحتوي وثيقة هوية؛ لا يمكن تحويلها لاحقاً إلى وثيقة هوية.'
                  : 'Choisissez général uniquement si le fichier ne contient pas de pièce d’identité ; il ne pourra pas être lié comme pièce d’identité.'}</span>
              </label>
              <label className="block space-y-1.5 text-xs font-medium text-slate-700">
                <span>{isArabic ? 'وصف مختصر (اختياري)' : 'Description (facultative)'}</span>
                <input
                  type="text"
                  maxLength={500}
                  value={description}
                  onChange={(event) => setDescription(event.target.value)}
                  placeholder={isArabic ? 'مثال: رخصة البناء للعمارة أ' : 'Ex. : permis de construire du bâtiment A'}
                  className="w-full rounded border border-slate-300 bg-white px-3 py-2 text-xs"
                />
              </label>
              {selectedFile && (
                <div className="text-xs text-slate-600">
                  {selectedFile.name} · {formatBytes(selectedFile.size)}
                </div>
              )}
              <div className="flex justify-end">
                <button
                  type="submit"
                  disabled={submitting || !selectedFile}
                  className="inline-flex items-center gap-2 rounded bg-teal-800 px-4 py-2 text-xs font-semibold text-white hover:bg-teal-900 disabled:cursor-not-allowed disabled:opacity-50"
                >
                  {submitting ? <LoaderCircle className="h-4 w-4 animate-spin" /> : <Upload className="h-4 w-4" />}
                  {submitting
                    ? (isArabic ? 'جارٍ الرفع...' : 'Téléversement...')
                    : (isArabic ? 'رفع الوثيقة' : 'Téléverser')}
                </button>
              </div>
              </fieldset>
            </form>
          )}

          {!canUpload && (
            <p className="rounded border border-slate-200 bg-slate-50 px-3 py-2 text-xs text-slate-600">
              {isArabic ? 'لديك صلاحية المطالعة فقط. لا تملك صلاحية رفع وثائق لهذا المشروع.' : 'Accès en lecture seule : vous ne pouvez pas ajouter de documents à ce projet.'}
            </p>
          )}

          <section className="space-y-3">
            <div className="flex items-center justify-between gap-3">
              <h3 className="text-sm font-bold text-slate-900">
                {isArabic ? 'الوثائق المسجلة' : 'Documents enregistrés'} ({documents.length})
              </h3>
              <button
                type="button"
                onClick={() => void loadDocuments()}
                disabled={loading || submitting}
                className="text-xs font-medium text-teal-800 hover:underline disabled:opacity-50"
              >
                {isArabic ? 'تحديث القائمة' : 'Actualiser'}
              </button>
            </div>

            <div className="grid gap-2 sm:grid-cols-2">
              <input type="search" aria-label={isArabic ? 'بحث في الوثائق المحملة' : 'Rechercher dans les documents chargés'}
                value={query} onChange={(event) => setQuery(event.target.value)}
                placeholder={isArabic ? 'اسم الملف أو الوصف...' : 'Nom du fichier ou description...'} className="rounded border border-slate-300 px-3 py-2 text-xs" />
              <select aria-label={isArabic ? 'تصفية تصنيف الوثائق' : 'Filtrer par catégorie de document'}
                value={categoryFilter} onChange={(event) => setCategoryFilter(event.target.value)} className="rounded border border-slate-300 px-3 py-2 text-xs">
                <option value="">{isArabic ? 'كل التصنيفات' : 'Toutes les catégories'}</option>
                {CATEGORIES.map((item) => <option key={item.code} value={item.code}>{isArabic ? item.ar : item.fr}</option>)}
              </select>
              <p aria-live="polite" className="text-[11px] text-slate-500">{isArabic ? `عرض ${visibleDocuments.length} من ${documents.length}` : `${visibleDocuments.length} sur ${documents.length}`}</p>
              {(query || categoryFilter) && <button type="button" onClick={() => { setQuery(''); setCategoryFilter(''); }} className="text-xs font-semibold text-teal-800">{isArabic ? 'مسح التصفية' : 'Effacer les filtres'}</button>}
            </div>
            {loading ? (
              <div className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
                <LoaderCircle className="h-4 w-4 animate-spin" />
                {isArabic ? 'جارٍ تحميل الوثائق...' : 'Chargement des documents...'}
              </div>
            ) : loadError ? null : visibleDocuments.length === 0 ? (
              <div className="rounded border border-dashed border-slate-300 px-4 py-10 text-center text-xs text-slate-500">
                {query || categoryFilter
                  ? (isArabic ? 'لا توجد وثائق تطابق البحث والتصفية.' : 'Aucun document ne correspond aux filtres.')
                  : (isArabic ? 'لا توجد وثائق مسجلة لهذا المشروع بعد.' : 'Aucun document enregistré pour ce projet.')}
              </div>
            ) : (
              <div className="divide-y divide-slate-100 rounded border border-slate-200">
                {visibleDocuments.map((item) => (
                  <article key={item.id} className="flex flex-col gap-3 p-3 sm:flex-row sm:items-center sm:justify-between">
                    <div className="flex min-w-0 items-start gap-3">
                      <div className="rounded bg-teal-50 p-2 text-teal-800">
                        <FileText className="h-4 w-4" aria-hidden="true" />
                      </div>
                      <div className="min-w-0 space-y-1">
                        <div className="break-all text-xs font-semibold text-slate-900">{item.originalFileName}</div>
                        <div className="text-[11px] text-slate-600">
                          {categoryLabel(item.category, language)} · {formatBytes(item.sizeBytes)}
                        </div>
                        <div className="flex flex-wrap items-center gap-1.5 text-[11px]">
                          {item.lifecycleState === 'Archived' && (
                            <span className="rounded bg-slate-300 px-2 py-0.5 font-bold text-slate-800">
                              {isArabic ? 'مؤرشف' : 'Archivé'}
                            </span>
                          )}
                          {item.retentionClass && (
                            <span className="rounded bg-indigo-50 px-2 py-0.5 text-indigo-800">
                              {isArabic ? 'صنف حفظ' : 'Rétention'}: {item.retentionClass}
                            </span>
                          )}
                        </div>
                        {item.requiresSensitivityReview && <p className="text-[11px] font-semibold text-amber-800">{isArabic ? 'ملف قديم مقيّد — يحتاج مراجعة مدير النظام' : 'Ancien fichier restreint — revue administrateur requise'}</p>}
                        {!item.requiresSensitivityReview && item.isCustomerIdentitySensitive && <p className="text-[11px] text-amber-800">{isArabic ? 'وثيقة هوية زبون مقيّدة' : 'Pièce d’identité client restreinte'}</p>}
                        {item.description && <p className="text-[11px] text-slate-500">{item.description}</p>}
                        <div className="text-[11px] text-slate-400">
                          {item.uploadedByFullName} · {formatDate(item.createdAtUtc, language)}
                        </div>
                        <details className="text-[10px] text-slate-400">
                          <summary className="cursor-pointer">{isArabic ? 'بصمة SHA-256' : 'Empreinte SHA-256'}</summary>
                          <code className="mt-1 block break-all select-all">{item.sha256Checksum}</code>
                        </details>
                      </div>
                    </div>
                    {canReviewSensitivity && item.requiresSensitivityReview && <div className="flex flex-wrap gap-2">
                      <button type="button" disabled={reviewing || submitting || loading} onClick={() => setReviewChoice({ document: item, isIdentity: true })}
                        className="rounded border border-amber-400 px-3 py-2 text-xs">{isArabic ? 'تصنيف هوية مقيّدة' : 'Classifier identité restreinte'}</button>
                      <button type="button" disabled={reviewing || submitting || loading} onClick={() => setReviewChoice({ document: item, isIdentity: false })}
                        className="rounded border border-amber-400 px-3 py-2 text-xs">{isArabic ? 'تصنيف وثيقة عامة' : 'Classifier document général'}</button>
                    </div>}
                    <button
                      type="button"
                      onClick={() => void handleDownload(item)}
                      disabled={downloadingId !== null || loading || reviewing}
                      className="inline-flex shrink-0 items-center justify-center gap-2 rounded border border-slate-200 px-3 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50"
                    >
                      {downloadingId === item.id
                        ? <LoaderCircle className="h-4 w-4 animate-spin" />
                        : <Download className="h-4 w-4" />}
                      {isArabic ? 'تنزيل' : 'Télécharger'}
                    </button>
                  </article>
                ))}
              </div>
            )}
          </section>
        </div>
      )}
    </>
  );

  const discardConfirmDialog = (
    <ConfirmDialog
      open={pendingAction !== null}
      title={isArabic ? 'تغييرات غير محفوظة' : 'Modifications non enregistrées'}
      message={
        lifecycleTarget
          ? (isArabic
              ? 'لديك نموذج تحرير أو أرشفة مفتوحًا لم يُرسل بعد. هل تريد تجاهله والمتابعة؟'
              : 'Un formulaire de métadonnées ou d’archivage est ouvert et non envoyé. Voulez-vous l’abandonner ?')
          : (isArabic
              ? 'اخترت ملفاً أو أدخلت بيانات وثيقة لم تُرفع بعد. هل تريد تجاهلها والمتابعة؟'
              : 'Un fichier sélectionné ou une description n’a pas encore été téléversé. Voulez-vous l’abandonner ?')
      }
      confirmLabel={isArabic ? 'تجاهل والمتابعة' : 'Abandonner et continuer'}
      cancelLabel={isArabic ? 'البقاء في النموذج' : 'Rester sur le formulaire'}
      onConfirm={() => {
        if (uploadRequest.current || actionRequest.current) return;
        const next = pendingAction;
        setPendingAction(null);
        resetUploadDraft();
        setLifecycleTarget(null);
        setLifecycleReason('');
        setActionError(null);
        if (next?.kind === 'close') {
          onClose?.();
        } else if (next?.kind === 'subView') {
          setSubView(next.target);
        }
      }}
      onCancel={() => setPendingAction(null)}
    />
  );

  const reviewConfirmDialog = (
    <ConfirmDialog open={reviewChoice !== null} title={isArabic ? 'تأكيد تصنيف الوثيقة' : 'Confirmer la classification'}
      message={reviewChoice?.isIdentity
        ? (isArabic ? 'سيبقى الملف مقيّدًا ويصبح قابلاً للربط كوثيقة هوية زبون.' : 'Le fichier restera restreint et pourra être lié comme pièce d’identité client.')
        : (isArabic ? 'تأكد من محتوى الملف: تصنيفه كوثيقة عامة قد يتيح لمزيد من المستخدمين الاطلاع عليه. لا يمكن التراجع عبر هذه الشاشة.' : 'Vérifiez le contenu : le classer comme général peut donner accès à davantage d’utilisateurs. Cette action ne peut pas être annulée ici.')}
      confirmLabel={isArabic ? 'تأكيد التصنيف' : 'Confirmer la classification'}
      cancelLabel={isArabic ? 'إلغاء' : 'Annuler'} savingConfirm={reviewing}
      onConfirm={() => void handleReview()} onCancel={() => { if (!reviewing) setReviewChoice(null); }} />
  );

  if (mode === 'embedded') {
    return (
      <>
        <div className="bg-white border border-slate-200 rounded-lg overflow-hidden" dir={isArabic ? 'rtl' : 'ltr'}>
          {documentsBody}
        </div>
        {discardConfirmDialog}
        {reviewConfirmDialog}
      </>
    );
  }

  return (
    <>
      <Modal
        open
        titleId="project-documents-title"
        onClose={requestClose}
        closeDisabled={submitting || downloadingId !== null || reviewing}
        dir={isArabic ? 'rtl' : 'ltr'}
        overlayClassName="fixed inset-0 z-[70] flex items-center justify-center bg-slate-950/50 p-3 sm:p-5"
        panelClassName="flex max-h-[92vh] w-full max-w-4xl flex-col overflow-hidden rounded-lg border border-slate-200 bg-white shadow-xl outline-none"
      >
          <div className="flex items-start justify-between gap-4 border-b border-slate-200 px-5 py-4">
            <div className="min-w-0">
              <div className="flex items-center gap-2 text-teal-800">
                <FileText className="h-5 w-5 shrink-0" aria-hidden="true" />
                <h2 id="project-documents-title" className="text-base font-bold text-slate-900">{title}</h2>
              </div>
              <p className="mt-1 truncate text-xs text-slate-500">
                <span className="font-data">{project.code}</span> · {isArabic ? project.nameAr : project.nameFr}
              </p>
            </div>
            <button
              type="button"
              onClick={requestClose}
              aria-label={closeLabel}
              className="rounded p-1.5 text-slate-500 hover:bg-slate-100"
            >
              <X className="h-4 w-4" aria-hidden="true" />
            </button>
          </div>

          {documentsBody}

          <div className="flex justify-end border-t border-slate-200 px-5 py-3">
            <button
              type="button"
              onClick={requestClose}
              className="rounded border border-slate-200 px-4 py-2 text-xs font-semibold text-slate-700 hover:bg-slate-50"
            >
              {isArabic ? 'إغلاق' : 'Fermer'}
            </button>
          </div>
      </Modal>
      {discardConfirmDialog}
      {reviewConfirmDialog}
    </>
  );
}
