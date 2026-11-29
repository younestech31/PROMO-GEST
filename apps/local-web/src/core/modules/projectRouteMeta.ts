import type { AppLanguage } from '../../types/erp';
import type { ModuleCode } from './moduleCodes';
import type { ProjectWorkspaceSection } from './routeTypes';

export interface ProjectRouteMeta {
  section: ProjectWorkspaceSection;
  moduleCode: ModuleCode;
  planned?: boolean;
  label: Record<AppLanguage, string>;
}

/** One source of truth for project navigation labels and module context. */
export const PROJECT_ROUTE_META: readonly ProjectRouteMeta[] = [
  { section: 'overview', moduleCode: 'B', label: { ar: 'ملخص المشروع', fr: 'Synthèse projet' } },
  { section: 'structure', moduleCode: 'C', label: { ar: 'الهيكل العقاري', fr: 'Structure & lots' } },
  { section: 'customers', moduleCode: 'D', label: { ar: 'الزبائن والمهتمون', fr: 'Clients & CRM' } },
  { section: 'reservations', moduleCode: 'E', label: { ar: 'الحجوزات الداخلية', fr: 'Réservations' } },
  { section: 'contracts', moduleCode: 'F', planned: true, label: { ar: 'و. العقود', fr: 'F. Contrats' } },
  { section: 'finance', moduleCode: 'G', planned: true, label: { ar: 'ز. التحصيل', fr: 'G. Finances' } },
  { section: 'construction', moduleCode: 'H', planned: true, label: { ar: 'ح. الأشغال', fr: 'H. Chantier' } },
  { section: 'procurement', moduleCode: 'I', planned: true, label: { ar: 'ط. المشتريات', fr: 'I. Achats' } },
  { section: 'accounting', moduleCode: 'J', planned: true, label: { ar: 'ي. المحاسبة', fr: 'J. Comptabilité' } },
  { section: 'documents', moduleCode: 'K', label: { ar: 'الوثائق (K-Min)', fr: 'Documents' } },
  { section: 'reports', moduleCode: 'L', label: { ar: 'تقارير المشروع', fr: 'Rapports' } },
  { section: 'settings', moduleCode: 'B', label: { ar: 'الإعدادات والفريق', fr: 'Paramètres & équipe' } },
];
