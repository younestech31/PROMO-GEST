export type AppLanguage = 'ar' | 'fr';

export interface ApiErrorResponse {
  code: string;
  message: string;
  validationErrors?: Record<string, string[]>;
}

export interface SetupStatusResponse {
  isInitialized: boolean;
  organizationLegalName: string | null;
  defaultLanguage: AppLanguage | null;
  requiresBootstrapToken?: boolean;
}

export interface AdministrativeWilayaDto {
  code: string;
  nameAr: string;
  nameFr: string;
  canonicalDisplayName: string;
}

export interface AdministrativeUnitsReferenceDto {
  version: string;
  effectiveDate: string;
  legalSource: string;
  communeDatasetStatus: string;
  communeLegalBaselineCount: number;
  communesCount: number;
  wilayas: AdministrativeWilayaDto[];
}

export interface StagedAdministrativeSnapshotSummaryDto {
  snapshotId: string; claimedCaptureAtUtc: string; publicationStatus: 'StagedNotActivated';
  declaredWilayaCount: number; declaredCommuneCount: number; declaredAliasCount: number;
}

export interface StagedAdministrativeSnapshotPageDto {
  page: number; pageSize: number; totalCount: number; totalPages: number;
  items: StagedAdministrativeSnapshotSummaryDto[];
}

export interface StagedAdministrativeWilayaDto {
  id: string; code: string; nameAr: string; nameFr: string; nameArSource: string;
  declaredCommuneCount: number; storedCommuneCount: number; declaredDairaCount: number;
}

export interface StagedAdministrativeSnapshotDto {
  snapshotId: string; canonicalContentSha256: string; manifestSha256: string;
  sourceSpreadsheetId: string; claimedCaptureAtUtc: string; publicationStatus: 'StagedNotActivated';
  declaredWilayaCount: number; declaredCommuneCount: number; declaredAliasCount: number;
  declaredDairaCount: number; recordedObservedDairaCount: number;
  storedWilayaCount: number; storedCommuneCount: number; storedAliasCount: number; storedObservedDairaCount: number;
  countsMatchMetadata: boolean; wilayas: StagedAdministrativeWilayaDto[];
}

export interface StagedAdministrativeCommuneDto {
  id: string; code: string; wilayaId: string; wilayaCode: string;
  nameAr: string; nameFr: string; dairaNameAr: string; dairaNameFr: string;
  isDairaSeat: boolean | null; parentEffectiveFrom: string | null; parentEffectiveTo: string | null;
  parentDateEvidence: string | null;
  alias: { referenceNameAr: string; referenceNameFr: string; aliasNameFr: string; repositoryNameAr: string; evidence: string } | null;
}

export interface StagedAdministrativeCommunePageDto {
  snapshotId: string; page: number; pageSize: number; totalCount: number; totalPages: number;
  items: StagedAdministrativeCommuneDto[];
}

export interface InitializeInstallationRequest {
  legalName: string;
  tradeName?: string;
  legalForm: string;
  nif?: string;
  nis?: string;
  tradeRegisterNumber?: string;
  taxArticleNumber?: string;
  shareCapitalDzd?: number | null;
  wilayaCode: string;
  wilayaName: string;
  address: string;
  organizationPhone?: string;
  organizationEmail?: string;
  defaultLanguage: AppLanguage;
  adminUsername: string;
  adminFullName: string;
  adminEmail: string;
  adminPhone?: string;
  adminPassword: string;
}

export interface InitializeInstallationResponse {
  organizationId: string;
  organizationLegalName: string;
  systemAdminUserId: string;
  systemAdminUsername: string;
  initializedAtUtc: string;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface AuthenticatedUser {
  id: string;
  username: string;
  fullName: string;
  email: string;
  phone: string | null;
  isSystemAdministrator: boolean;
  isActive: boolean;
  preferredLanguage: AppLanguage;
  concurrencyStamp: string;
  roles: string[];
  permissions: string[];
  lastLoginAtUtc: string | null;
  mustChangePasswordAtNextLogin: boolean;
  passwordChangeRequiredUntilUtc: string | null;
}

export interface OrganizationSummary {
  id: string;
  legalName: string;
  tradeName: string | null;
  legalForm: string;
  nif: string | null;
  nis: string | null;
  tradeRegisterNumber: string | null;
  taxArticleNumber: string | null;
  shareCapitalDzd: number | null;
  wilayaCode: string;
  wilayaName: string;
  address: string;
  phone: string | null;
  email: string | null;
  defaultLanguage: AppLanguage;
  currencyCode: 'DZD';
  concurrencyStamp?: string;
}

export interface UpdateOrganizationProfileRequest {
  legalName: string;
  tradeName: string | null;
  legalForm: string;
  nif: string | null;
  nis: string | null;
  tradeRegisterNumber: string | null;
  taxArticleNumber: string | null;
  shareCapitalDzd: number | null;
  wilayaCode: string;
  wilayaName: string;
  address: string;
  phone: string | null;
  email: string | null;
  defaultLanguage: AppLanguage;
  expectedConcurrencyStamp: string;
}

export interface UserSessionDto {
  id: string;
  createdAtUtc: string;
  lastSeenAtUtc: string;
  expiresAtUtc: string;
  ipAddress: string | null;
  userAgent: string | null;
  isCurrentSession: boolean;
}

export interface SessionResponse {
  user: AuthenticatedUser;
  organization: OrganizationSummary;
}

export interface RoleDto {
  id: string;
  code: string;
  nameAr: string;
  nameFr: string;
  descriptionAr: string;
  descriptionFr: string;
  isSystemRole: boolean;
}

export interface UserDto {
  id: string;
  username: string;
  fullName: string;
  email: string;
  phone: string | null;
  isSystemAdministrator: boolean;
  isActive: boolean;
  preferredLanguage: AppLanguage;
  failedLoginAttempts: number;
  lockoutEndUtc: string | null;
  lastLoginAtUtc: string | null;
  createdAtUtc: string;
  roleCodes: string[];
  mustChangePasswordAtNextLogin: boolean;
  passwordChangeRequiredUntilUtc: string | null;
}

export interface CreateEmployeeRequest {
  username: string;
  fullName: string;
  email: string;
  phone?: string;
  password: string;
  preferredLanguage: AppLanguage;
  roleCodes: string[];
}

export interface UpdateEmployeeRequest {
  fullName: string;
  email: string;
  phone?: string;
  preferredLanguage: AppLanguage;
  roleCodes: string[];
}

export interface ProjectMemberDto {
  id: string;
  userId: string;
  username: string;
  fullName: string;
  roleInProject: string;
  canViewFinancials: boolean;
  canManageSales: boolean;
  canManageConstruction: boolean;
  canManageDocuments: boolean;
  assignedAtUtc: string;
}

export interface ProjectDto {
  id: string;
  code: string;
  nameAr: string;
  nameFr: string;
  wilayaCode: string;
  wilayaName: string;
  municipality: string;
  address: string | null;
  landTitleReference: string | null;
  buildingPermitNumber: string | null;
  buildingPermitDate: string | null;
  status: string;
  estimatedBudgetDzd: number | null;
  plannedBlocksCount: number;
  plannedUnitsCount: number;
  actualBuildingsCount: number;
  actualUnitsCount: number;
  createdAtUtc: string;
  concurrencyStamp: string;
  members: ProjectMemberDto[];
}

export interface ProjectDirectoryPageDto {
  items: ProjectDto[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ProjectDocumentDto {
  id: string;
  originalFileName: string;
  category: string;
  description: string | null;
  contentType: string;
  sizeBytes: number;
  sha256Checksum: string;
  uploadedByUserId: string;
  uploadedByFullName: string;
  createdAtUtc: string;
  isCustomerIdentitySensitive: boolean;
  requiresSensitivityReview: boolean;
  concurrencyStamp: string;
}

export interface ProjectCustomerListItemDto {
  id: string;
  partyId?: string;
  customerType: string;
  displayName: string;
  contactPerson: string | null;
  phone: string;
  email: string | null;
  status: string;
  source: string;
  updatedAtUtc: string;
  interactionCount: number;
  hasIdentityDocument: boolean;
  concurrencyStamp: string;
}

export interface CustomerIdentityDocumentDto {
  id: string;
  originalFileName: string;
  category: string;
  sizeBytes: number;
}

export interface CustomerInteractionDto {
  id: string;
  type: string;
  subject: string;
  summary: string;
  occurredAtUtc: string;
  nextFollowUpAtUtc: string | null;
  createdByFullName: string;
}

export interface ProjectCustomerDto {
  id: string;
  partyId?: string;
  partyConcurrencyStamp: string;
  projectId: string;
  customerType: string;
  displayName: string;
  contactPerson: string | null;
  phone: string;
  email: string | null;
  address: string | null;
  preferredLanguage: AppLanguage;
  source: string;
  status: string;
  identityDocument: CustomerIdentityDocumentDto | null;
  interactions: CustomerInteractionDto[];
  createdAtUtc: string;
  updatedAtUtc: string;
  concurrencyStamp: string;
}

export interface CreateProjectCustomerRequest {
  partyId?: string | null;
  customerType: string;
  displayName: string;
  contactPerson?: string | null;
  phone: string;
  email?: string | null;
  address?: string | null;
  preferredLanguage: AppLanguage;
  source: string;
  identityDocumentStoredFileId?: string | null;
}

export interface PartyDirectoryItemDto {
  id: string;
  kind: 'Person' | 'LegalEntity' | string;
  displayName: string;
  concurrencyStamp: string;
}

export interface UpdatePartyIdentityRequest {
  kind: 'Person' | 'LegalEntity' | string;
  displayName: string;
  concurrencyStamp: string;
}

export interface UpdateProjectCustomerRequest extends CreateProjectCustomerRequest {
  status: string;
  concurrencyStamp: string;
  partyConcurrencyStamp: string;
}

export interface AddCustomerInteractionRequest {
  type: string;
  subject: string;
  summary: string;
  occurredAtUtc?: string | null;
  nextFollowUpAtUtc?: string | null;
}

export interface ProjectSalesReservationDto {
  id: string;
  projectId: string;
  propertyUnitId: string;
  unitNumber: string;
  projectCustomerId: string;
  customerName: string;
  reservationNumber: string;
  status: 'Active' | 'Cancelled' | 'Expired' | string;
  reservedAtUtc: string;
  expiresAtUtc: string;
  closedAtUtc: string | null;
  closedByUserId: string | null;
  closeReason: string | null;
  createdByUserId: string;
  createdAtUtc: string;
  concurrencyStamp: string;
  reviewRequiredAtUtc: string | null;
  reviewCompletedAtUtc: string | null;
  isAwaitingReview: boolean;
}

export interface CreateProjectSalesReservationRequest {
  propertyUnitId: string;
  projectCustomerId: string;
  expiresAtUtc: string;
}

export interface CancelProjectSalesReservationRequest {
  reason: string;
  expectedConcurrencyStamp: string;
}

export interface ReviewProjectSalesReservationRequest {
  expectedConcurrencyStamp: string;
}

export interface CreateProjectRequest {
  code: string;
  nameAr: string;
  nameFr: string;
  wilayaCode: string;
  wilayaName: string;
  municipality: string;
  address?: string;
  landTitleReference?: string;
  buildingPermitNumber?: string;
  buildingPermitDate?: string | null;
  status: string;
  estimatedBudgetDzd: number;
  plannedBlocksCount: number;
  plannedUnitsCount: number;
}

export type UpdateProjectRequest = Omit<CreateProjectRequest, 'code' | 'estimatedBudgetDzd'> & {
  estimatedBudgetDzd: number | null;
  expectedConcurrencyStamp: string;
};

export interface PropertyUnitDto {
  id: string;
  floorId: string;
  unitNumber: string;
  unitType: string;
  status: string;
  grossAreaSquareMeters: number | null;
  netAreaSquareMeters: number | null;
  roomsCount: number | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  concurrencyStamp: string;
}

export interface BuildingFloorDto {
  id: string;
  buildingId: string;
  floorNumber: number;
  nameAr: string;
  nameFr: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  concurrencyStamp: string;
  units: PropertyUnitDto[];
}

export interface BuildingStructureDto {
  id: string;
  projectId: string;
  code: string;
  nameAr: string;
  nameFr: string;
  status: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  concurrencyStamp: string;
  floors: BuildingFloorDto[];
}

export interface ProjectStructureDto {
  projectId: string;
  buildings: BuildingStructureDto[];
}

export interface CreateBuildingRequest {
  code: string;
  nameAr: string;
  nameFr: string;
  status: string;
}

export interface CreateBuildingFloorRequest {
  floorNumber: number;
  nameAr: string;
  nameFr: string;
}

export interface CreatePropertyUnitRequest {
  unitNumber: string;
  unitType: string;
  status: string;
  grossAreaSquareMeters?: number | null;
  netAreaSquareMeters?: number | null;
  roomsCount?: number | null;
}

export interface UpdateBuildingRequest extends CreateBuildingRequest {
  expectedConcurrencyStamp: string;
}

export interface UpdateBuildingFloorRequest extends CreateBuildingFloorRequest {
  expectedConcurrencyStamp: string;
}

export interface UpdatePropertyUnitRequest {
  unitNumber: string;
  unitType: string;
  grossAreaSquareMeters: number | null;
  netAreaSquareMeters: number | null;
  roomsCount: number | null;
  expectedConcurrencyStamp: string;
}

export interface ChangePropertyUnitStatusRequest {
  status: string;
  expectedConcurrencyStamp: string;
}

export interface AssignProjectMemberRequest {
  userId: string;
  roleInProject: string;
  canViewFinancials: boolean;
  canManageSales: boolean;
  canManageConstruction: boolean;
  canManageDocuments: boolean;
}

export interface AuditLogDto {
  id: string;
  occurredAtUtc: string;
  actorUserId: string | null;
  actorUsername: string | null;
  eventType: string;
  severity: string;
  targetEntityType: string | null;
  targetEntityId: string | null;
  summary: string;
  ipAddress: string | null;
}

export interface HealthStatusResponse {
  status: string;
  databaseConnected: boolean;
  isInitialized: boolean;
  timestampUtc: string;
  environmentMode: string | null;
  previewMode?: boolean;
}
