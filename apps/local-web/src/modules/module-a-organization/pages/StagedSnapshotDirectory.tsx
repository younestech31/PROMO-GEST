import { useEffect, useState } from 'react';
import { apiClient, ApiError } from '@/core/api/apiClient';
import type { AppLanguage, StagedAdministrativeSnapshotPageDto } from '@/types/erp';
import { ErrorBanner, LoadingSkeleton } from '@/shared/components/StateViews';

const buttonClass = 'rounded border border-slate-300 px-3 py-2 text-sm disabled:opacity-50';

// Inspection discovery only: no default selection, activation or business-form values.
export function StagedSnapshotDirectory({ language, onInspect, onDenied }: {
  language: AppLanguage; onInspect: (snapshotId: string) => void; onDenied: () => void;
}) {
  const ar = language === 'ar';
  const [page, setPage] = useState(1);
  const [retry, setRetry] = useState(0);
  const [result, setResult] = useState<{ page: number; value: StagedAdministrativeSnapshotPageDto } | null>(null);
  const [failed, setFailed] = useState(false);
  // biome-ignore lint/correctness/useExhaustiveDependencies: retry is an explicit operator refresh token.
  useEffect(() => {
    const controller = new AbortController();
    setResult(null); setFailed(false);
    apiClient.getStagedAdministrativeSnapshots(page, controller.signal).then(value => {
      if (!controller.signal.aborted) setResult({ page, value });
    }).catch((error: unknown) => {
      if (controller.signal.aborted) return;
      if (error instanceof ApiError && (error.status === 401 || error.status === 403)) onDenied();
      else setFailed(true);
    });
    return () => controller.abort();
  }, [page, retry, onDenied]);
  const current = result?.page === page ? result.value : null;
  return <section className="space-y-3 rounded border border-slate-200 p-3" aria-label={ar ? 'النسخ المرحلية المتاحة للفحص' : 'Versions préparées disponibles pour inspection'}>
    <h3 className="font-semibold">{ar ? 'النسخ المرحلية المتاحة للفحص' : 'Versions préparées disponibles pour inspection'}</h3>
    <p className="text-sm text-amber-900">{ar
      ? 'الأعداد أدناه مصرّح بها فقط؛ افتح الفحص لمقارنتها بالصفوف المخزنة. الترتيب حسب وقت الالتقاط المصرّح به (UTC)، وليس تاريخ الاستيراد أو الاعتماد. لا تُختار أو تُفعّل أي نسخة تلقائيًا.'
      : 'Les comptes ci-dessous sont déclarés uniquement ; ouvrez l’inspection pour les comparer aux lignes stockées. Tri par capture déclarée (UTC), pas par date d’import ni de validation. Aucune version n’est sélectionnée ou activée automatiquement.'}</p>
    <button type="button" className={buttonClass} onClick={() => { setResult(null); setRetry(n => n + 1); }}>
      {ar ? 'تحديث قائمة النسخ' : 'Actualiser la liste des versions'}
    </button>
    {failed ? <ErrorBanner message={ar ? 'تعذر تحميل قائمة النسخ. لم تُغيّر أي بيانات.' : 'Impossible de charger la liste des versions. Aucune donnée modifiée.'}
      actionLabel={ar ? 'إعادة المحاولة' : 'Réessayer'} onAction={() => setRetry(n => n + 1)} /> : !current ? <LoadingSkeleton rows={3} /> : <>
      <p role="status">{ar ? 'النسخ' : 'Versions'}: {current.totalCount} — {ar ? 'الصفحة' : 'Page'} {current.page} / {Math.max(1, current.totalPages)}</p>
      {current.items.length === 0 && <p>{current.totalCount === 0
        ? (ar ? 'لا توجد نسخ مرحلية مستوردة.' : 'Aucune version préparée importée.')
        : (ar ? 'لا توجد نسخ في هذه الصفحة؛ ارجع إلى الصفحة السابقة أو حدّث القائمة.' : 'Aucune version sur cette page ; revenez à la page précédente ou actualisez la liste.')}</p>}
      <ul className="space-y-3">{current.items.map(item => <li key={item.snapshotId} className="space-y-2 rounded border border-slate-200 p-3 text-sm">
        <div className="break-all font-mono" dir="ltr">{item.snapshotId}</div>
        <div>{ar ? 'وقت الالتقاط المصرّح به (UTC)' : 'Capture déclarée (UTC)'}: <span dir="ltr">{item.claimedCaptureAtUtc}</span></div>
        <div>{ar ? 'أعداد مصرّح بها — ولايات / بلديات / أسماء بديلة' : 'Comptes déclarés — wilayas / communes / alias'}: <span dir="ltr">{item.declaredWilayaCount} / {item.declaredCommuneCount} / {item.declaredAliasCount}</span></div>
        <p className="text-amber-900">{ar ? 'مرحلية — غير مفعّلة' : 'Préparée — non activée'}</p>
        <button type="button" className={buttonClass} onClick={() => onInspect(item.snapshotId)}>
          {ar ? 'فحص هذه النسخة' : 'Inspecter cette version'}<span className="sr-only" dir="ltr"> {item.snapshotId}</span>
        </button>
      </li>)}</ul>
      <nav className="flex gap-3" aria-label={ar ? 'صفحات النسخ المرحلية' : 'Pagination des versions préparées'}>
        <button type="button" className={buttonClass} disabled={current.page <= 1} onClick={() => setPage(p => p - 1)}>{ar ? 'نسخ سابقة' : 'Versions précédentes'}</button>
        <button type="button" className={buttonClass} disabled={current.page >= current.totalPages} onClick={() => setPage(p => p + 1)}>{ar ? 'نسخ تالية' : 'Versions suivantes'}</button>
      </nav>
    </>}
  </section>;
}
