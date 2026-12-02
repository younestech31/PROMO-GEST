import { useEffect, useMemo, useRef, useState } from 'react';
import { FolderKanban, LoaderCircle, Pin, PinOff, Search, X } from 'lucide-react';
import type { AppLanguage, ProjectDto } from '@/types/erp';
import { apiClient, ApiError } from '@/core/api/apiClient';
import { translateApiError } from '@/core/localization/translations';
import { filterAuthorizedPreferenceIds, type ProjectNavigationPreferences } from '@/shared/utils/navigationPreferences';
import { formatProjectStatus } from '@/shared/components/ProjectIdentityStrip';
import { Modal } from '@/shared/components/Modal';

interface ProjectSwitcherModalProps {
  open: boolean;
  language: AppLanguage;
  currentProjectId: string | null;
  authorizedProjects: ProjectDto[];
  preferences: ProjectNavigationPreferences;
  onSelectProject: (project: ProjectDto) => void;
  onTogglePin: (projectId: string) => void;
  onBrowseDirectory: () => void;
  onClose: () => void;
}

export function ProjectSwitcherModal({
  open,
  language,
  currentProjectId,
  authorizedProjects,
  preferences,
  onSelectProject,
  onTogglePin,
  onBrowseDirectory,
  onClose,
}: ProjectSwitcherModalProps) {
  const isArabic = language === 'ar';
  const inputRef = useRef<HTMLInputElement | null>(null);
  const [query, setQuery] = useState('');
  const [serverProjects, setServerProjects] = useState<ProjectDto[]>(authorizedProjects);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open) return;
    setQuery('');
    setServerProjects(authorizedProjects);
    setError(null);
  }, [open, authorizedProjects]);

  useEffect(() => {
    if (!open) return;
    let cancelled = false;
    const timer = window.setTimeout(async () => {
      setLoading(true);
      setError(null);
      try {
        const rows = await apiClient.listProjects(query.trim() ? { q: query.trim() } : undefined);
        if (!cancelled) {
          setServerProjects(rows);
        }
      } catch (err) {
        if (!cancelled) {
          setError(
            err instanceof ApiError
              ? translateApiError(err.code, err.message, language)
              : (isArabic ? 'تعذر تحديث قائمة المشاريع من الخادم.' : 'Impossible d’actualiser la liste des projets.')
          );
        }
      } finally {
        if (!cancelled) setLoading(false);
      }
    }, 180);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [open, query, language, isArabic]);

  const currentProject = useMemo(
    () => serverProjects.find((p) => p.id === currentProjectId) ?? authorizedProjects.find((p) => p.id === currentProjectId) ?? null,
    [serverProjects, authorizedProjects, currentProjectId]
  );

  const pinnedProjects = useMemo(
    () => filterAuthorizedPreferenceIds(preferences.pinnedProjectIds, serverProjects).filter(
      (project) => project.id !== currentProjectId
    ),
    [preferences.pinnedProjectIds, serverProjects, currentProjectId]
  );

  const recentProjects = useMemo(() => {
    const pinnedSet = new Set(pinnedProjects.map((p) => p.id));
    return filterAuthorizedPreferenceIds(preferences.recentProjectIds, serverProjects).filter(
      (p) => !pinnedSet.has(p.id) && p.id !== currentProjectId
    );
  }, [preferences.recentProjectIds, pinnedProjects, serverProjects, currentProjectId]);

  const remainingProjects = useMemo(() => {
    const alreadyListed = new Set([
      currentProjectId,
      ...pinnedProjects.map((project) => project.id),
      ...recentProjects.map((project) => project.id),
    ].filter((id): id is string => Boolean(id)));
    return serverProjects.filter((project) => !alreadyListed.has(project.id));
  }, [serverProjects, currentProjectId, pinnedProjects, recentProjects]);

  if (!open) return null;

  const renderProjectRow = (project: ProjectDto, badge?: string) => {
    const active = project.id === currentProjectId;
    const primaryName = isArabic ? project.nameAr : project.nameFr;
    const secondaryName = isArabic ? project.nameFr : project.nameAr;
    return (
      <div
        key={`${badge ?? 'all'}-${project.id}`}
        className={`w-full rounded-md border px-3 py-2.5 transition-colors flex items-center gap-3 ${
          active ? 'border-teal-700 bg-teal-50/70' : 'border-slate-200 bg-white hover:border-teal-600 hover:bg-slate-50'
        }`}
      >
        <button type="button" onClick={() => onSelectProject(project)} className="min-w-0 flex-1 text-start space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span dir="ltr" className="font-data text-xs font-bold text-teal-900">{project.code}</span>
            <span className="text-sm font-semibold text-slate-900 truncate">{primaryName}</span>
            {secondaryName && secondaryName !== primaryName && (
              <span className="text-xs text-slate-500 truncate">· {secondaryName}</span>
            )}
            {active && <span className="rounded border border-teal-200 bg-white px-1.5 py-0.5 text-[10px] font-semibold text-teal-800">{isArabic ? 'المشروع الحالي' : 'Actif'}</span>}
          </div>
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-slate-500">
            <span>{project.wilayaCode} {project.wilayaName} — {project.municipality}</span>
            <span className="font-medium text-slate-700">{formatProjectStatus(project.status, language)}</span>
          </div>
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-[11px] text-slate-600">
            <span>{isArabic ? 'العمارات' : 'Bâtiments'}: <b className="font-data">{project.actualBuildingsCount}/{project.plannedBlocksCount}</b></span>
            <span>{isArabic ? 'الوحدات' : 'Unités'}: <b className="font-data">{project.actualUnitsCount}/{project.plannedUnitsCount}</b></span>
          </div>
        </button>
        <button type="button" aria-label={preferences.pinnedProjectIds.includes(project.id) ? (isArabic ? 'إلغاء تثبيت المشروع' : 'Désépingler') : (isArabic ? 'تثبيت المشروع' : 'Épingler')} title={preferences.pinnedProjectIds.includes(project.id) ? (isArabic ? 'إلغاء التثبيت' : 'Désépingler') : (isArabic ? 'تثبيت' : 'Épingler')} onClick={() => onTogglePin(project.id)} className="shrink-0 rounded p-1.5 text-slate-500 hover:bg-slate-100 hover:text-teal-800">
          {preferences.pinnedProjectIds.includes(project.id) ? <PinOff className="h-3.5 w-3.5" aria-hidden="true" /> : <Pin className="h-3.5 w-3.5" aria-hidden="true" />}
        </button>
      </div>
    );
  };

  return (
    <Modal
      open={open}
      titleId="project-switcher-title"
      onClose={onClose}
      dir={isArabic ? 'rtl' : 'ltr'}
      initialFocusRef={inputRef}
      overlayClassName="fixed inset-0 z-[85] flex items-start justify-center bg-slate-950/50 p-4 pt-12 sm:pt-16"
      panelClassName="w-full max-w-2xl rounded-lg border border-slate-200 bg-white shadow-2xl overflow-hidden flex flex-col max-h-[82vh] outline-none"
    >
        <div className="flex items-center justify-between gap-3 border-b border-slate-200 px-4 py-3">
          <div>
            <h2 id="project-switcher-title" className="text-sm font-bold text-slate-900">
              {isArabic ? 'مبدّل المشروع الصريح' : 'Sélecteur explicite de projet'}
            </h2>
            <p className="text-[11px] text-slate-500">
              {isArabic
                ? 'تعرض هذه القائمة المشاريع المصرح لك بها من الخادم فقط.'
                : 'Seuls les projets autorisés par le serveur sont affichés ici.'}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label={isArabic ? 'إغلاق' : 'Fermer'}
            className="rounded p-1.5 text-slate-500 hover:bg-slate-100"
          >
            <X className="h-4 w-4" aria-hidden="true" />
          </button>
        </div>

        <div className="border-b border-slate-200 px-4 py-3 bg-slate-50/70">
          <div className="relative">
            <Search
              className={`h-4 w-4 text-slate-400 absolute top-2.5 ${isArabic ? 'right-3' : 'left-3'}`}
              aria-hidden="true"
            />
            <input
              ref={inputRef}
              type="search"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder={isArabic ? 'ابحث برمز المشروع، الاسم، الولاية أو البلدية...' : 'Rechercher par code, nom, wilaya ou commune...'}
              className={`w-full rounded-md border border-slate-300 bg-white py-2 text-xs text-slate-900 outline-none focus:border-teal-700 focus:ring-1 focus:ring-teal-700 ${
                isArabic ? 'pr-9 pl-3' : 'pl-9 pr-3'
              }`}
            />
          </div>
        </div>

        <div className="flex-1 overflow-y-auto p-4 space-y-4">
          {error && (
            <div role="alert" className="rounded border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-800">
              {error}
            </div>
          )}

          {loading ? (
            <div className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
              <LoaderCircle className="h-4 w-4 animate-spin" aria-hidden="true" />
              <span>{isArabic ? 'جارٍ البحث في الخادم...' : 'Recherche côté serveur...'}</span>
            </div>
          ) : serverProjects.length === 0 ? (
            <div className="rounded-md border border-dashed border-slate-300 p-8 text-center text-xs text-slate-500">
              {isArabic ? 'لا توجد مشاريع مطابقة ضمن نطاق صلاحياتك.' : 'Aucun projet autorisé ne correspond à votre recherche.'}
            </div>
          ) : (
            <>
              {!query.trim() && currentProject && (
                <div className="space-y-1.5">
                  <div className="text-[11px] font-semibold text-slate-500">
                    {isArabic ? 'المشروع المفتوح حالياً' : 'Projet actuellement ouvert'}
                  </div>
                  {renderProjectRow(currentProject, 'current')}
                </div>
              )}

              {!query.trim() && pinnedProjects.length > 0 && (
                <div className="space-y-1.5">
                  <div className="flex items-center gap-1.5 text-[11px] font-semibold text-slate-500">
                    <Pin className="h-3 w-3" aria-hidden="true" />
                    <span>{isArabic ? 'المشاريع المثبتة' : 'Projets épinglés'}</span>
                  </div>
                  <div className="space-y-1.5">{pinnedProjects.map((p) => renderProjectRow(p, 'pinned'))}</div>
                </div>
              )}

              {!query.trim() && recentProjects.length > 0 && (
                <div className="space-y-1.5">
                  <div className="text-[11px] font-semibold text-slate-500">
                    {isArabic ? 'المشاريع المفتوحة مؤخراً' : 'Récemment ouverts'}
                  </div>
                  <div className="space-y-1.5">{recentProjects.map((p) => renderProjectRow(p, 'recent'))}</div>
                </div>
              )}

              {(query.trim() || remainingProjects.length > 0) && (
                <div className="space-y-1.5">
                  <div className="text-[11px] font-semibold text-slate-500">
                    {query.trim()
                      ? (isArabic ? `نتائج البحث (${serverProjects.length})` : `Résultats (${serverProjects.length})`)
                      : (isArabic ? `مشاريع أخرى (${remainingProjects.length})` : `Autres projets (${remainingProjects.length})`)}
                  </div>
                  <div className="space-y-1.5">{(query.trim() ? serverProjects : remainingProjects).map((p) => renderProjectRow(p, 'all'))}</div>
                </div>
              )}
            </>
          )}
        </div>

        <div className="flex items-center justify-between gap-3 border-t border-slate-200 bg-slate-50 px-4 py-3">
          <span className="text-[11px] text-slate-500 font-data">Ctrl+K / Cmd+K</span>
          <button
            type="button"
            onClick={onBrowseDirectory}
            className="inline-flex items-center gap-1.5 rounded border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-800 hover:bg-slate-100"
          >
            <FolderKanban className="h-3.5 w-3.5" aria-hidden="true" />
            <span>{isArabic ? 'تصفح دليل المشاريع' : 'Parcourir l’annuaire'}</span>
          </button>
        </div>
    </Modal>
  );
}
