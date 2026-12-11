import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The status of a knowledge version: 1 Draft, 2 Published, 3 Archived, 4 Discarded. */
export type AIKnowledgeStatus = 1 | 2 | 3 | 4

/** The query of the version list: the shared paging fields and the optional filters (omitted = no filter). The search matches the start of the build label. */
export interface AIKnowledgeVersionQuery extends PageQuery {
  portalCode?: string
  status?: number
  versionId?: number
}

/** A row of the version list (`AIKnowledge/GetAIKnowledgeVersionList`). Dates are UTC times without `Z`. */
export interface AIKnowledgeVersion {
  id: number
  portalCode: string
  versionNumber: number
  status: AIKnowledgeStatus
  buildLabel: string | null
  pageCount: number | null
  termCount: number | null
  createdBy: number | null
  createdAt: string
  publishedBy: number | null
  publishedAt: string | null
  closedAt: string | null
}

/** The query of the page list of one version; `parentId` limits it to the children of one module. */
export interface AIKnowledgePageQuery extends PageQuery {
  versionId: number
  parentId?: number
}

/** A row of the page list (`AIKnowledge/GetAIKnowledgePageList`): kind 0 is a module, 1 a page. */
export interface AIKnowledgePageRow {
  id: number
  parentId: number | null
  code: string
  kind: number
  routePath: string | null
  titleEn: string
  titleEs: string
  sourceFeatureId: number | null
  sortOrder: number
  packTokenEstimate: number | null
}

/** One page with its texts and the pack text the chat reads (`page` of `GetAIKnowledgePageById`). */
export interface AIKnowledgePageDetail extends AIKnowledgePageRow {
  versionId: number
  portalCode: string
  versionStatus: AIKnowledgeStatus
  parentCode: string | null
  purposeEn: string | null
  purposeEs: string | null
  packText: string | null
  updatedAt: string
}

/** A field of a page; `sensitivity` is 0 None, 1 Personal, 2 Sensitive, 3 Restricted. */
export interface AIKnowledgeField {
  code: string
  labelEn: string
  labelEs: string | null
  dataType: string
  isRequired: boolean
  maxLength: number | null
  patternText: string | null
  sensitivity: number
  sortOrder: number
}

/** An action of a page with the endpoint behind it. */
export interface AIKnowledgeAction {
  code: string
  titleEn: string
  titleEs: string | null
  descriptionEn: string | null
  verb: string
  requiredRight: number
  riskLevel: number
  requiresConfirmation: boolean
  isDestructive: boolean
  endpointCode: string | null
  httpMethod: string | null
  endpointRoute: string | null
  endpointSummary: string | null
  procedureName: string | null
  procedureActionId: number | null
  sortOrder: number
}

/** A file rule of a page. */
export interface AIKnowledgeFileRule {
  code: string
  actionCode: string | null
  fileKind: string
  allowedExtensions: string
  maxSizeMb: number
  isRequired: boolean
  maxCount: number
}

/** A page related to the shown page. */
export interface AIKnowledgeRelatedPage {
  relatedPageCode: string
  routePath: string | null
  titleEn: string | null
}

/** The whole answer of `GetAIKnowledgePageById`. */
export interface AIKnowledgePageFull {
  page: AIKnowledgePageDetail
  fields: AIKnowledgeField[]
  actions: AIKnowledgeAction[]
  fileRules: AIKnowledgeFileRule[]
  relatedPages: AIKnowledgeRelatedPage[]
}

/** The key of one page of one version. */
export interface AIKnowledgePageKey {
  versionId: number
  pageCode: string
}

/** The query of the diff of one version against the Published one. */
export interface AIKnowledgeDiffQuery extends PageQuery {
  versionId: number
}

/** The counts of the diff. */
export interface AIKnowledgeDiffSummary {
  pagesAdded: number
  pagesChanged: number
  pagesRemoved: number
  pagesUnchanged: number
  termsAdded: number
  termsChanged: number
  termsRemoved: number
  publishedVersionId: number | null
}

/** A page that differs from the Published version; `change` is Added, Changed or Removed. */
export interface AIKnowledgeDiffItem {
  pageCode: string
  change: string
  routePath: string | null
  titleEn: string | null
}

/** The answer of `GetAIKnowledgeDiff`. */
export interface AIKnowledgeDiff {
  summary: AIKnowledgeDiffSummary
  changes: PagedResult<AIKnowledgeDiffItem>
}

/** A changed line of the pack text of a page; `change` is Added or Removed. */
export interface AIKnowledgeLine {
  change: string
  line: string
}

/** The query of the glossary of one version. The search matches the start of a term. */
export interface AIKnowledgeGlossaryQuery extends PageQuery {
  versionId: number
}

/** A glossary term. */
export interface AIKnowledgeTerm {
  termEn: string
  termEs: string
  meaningEn: string | null
  meaningEs: string | null
  synonyms: string | null
}

/** The body of a new draft (`CreateAIKnowledgeDraft`). */
export interface AIKnowledgeDraftInput {
  portalCode: string
  buildLabel: string | null
  copyPublished: boolean
}

/** The answer of a new draft; on a 409 `existingDraftId` is the draft that is already open. */
export interface AIKnowledgeDraftResult {
  id: number
  versionNumber: number | null
  existingDraftId: number | null
}

/** A problem that stops a publish. */
export interface AIKnowledgeProblem {
  pageCode: string
  problem: string
}

/** The answer of a publish; on a 400 `problems` lists what must be fixed first. */
export interface AIKnowledgePublishResult {
  id: number
  versionNumber: number | null
  previousVersionId: number | null
  pageCount: number | null
  termCount: number | null
  problems: AIKnowledgeProblem[]
}

/** The body of a publish or a discard. */
export interface AIKnowledgeVersionIdInput {
  versionId: number
}

/** The body of a glossary term save (an existing English term is updated). */
export interface AIKnowledgeTermInput {
  versionId: number
  termEn: string
  termEs: string
  meaningEn: string | null
  meaningEs: string | null
  synonyms: string | null
}

/** The body of the page text update. */
export interface AIKnowledgePageUpdateInput extends AIKnowledgePageKey {
  titleEs: string
  purposeEn: string | null
  purposeEs: string | null
}

/** The body of the field sensitivity update. */
export interface AIKnowledgeFieldSensitivityInput extends AIKnowledgePageKey {
  fieldCode: string
  sensitivity: number
}

/** The values of the new draft form. */
export interface AIKnowledgeDraftFormValues {
  buildLabel: string
  copyPublished: string
}

/** The values of the page text form. */
export interface AIKnowledgePageFormValues {
  titleEs: string
  purposeEn: string
  purposeEs: string
}

/** The values of the field sensitivity form. */
export interface AIKnowledgeSensitivityFormValues {
  sensitivity: string
}

/** The values of the glossary term form. */
export interface AIKnowledgeTermFormValues {
  termEn: string
  termEs: string
  meaningEn: string
  meaningEs: string
  synonyms: string
}

/** The query of the out of date pages list: the shared paging fields and the optional portal and kind filters (omitted = no filter). */
export interface AIKnowledgeFreshnessQuery extends PageQuery {
  portalCode?: string
  kind?: number
}

/** One portal of the freshness summary (`AIKnowledge/GetAIKnowledgeFreshness`): how far the live menu and the FAQ are ahead of the Published catalog. Dates are UTC times without `Z`. */
export interface AIKnowledgeFreshnessSummary {
  portalCode: string
  portalName: string
  menuAvailable: boolean
  menuPageCount: number
  publishedVersionId: number | null
  publishedVersionNumber: number | null
  publishedAt: string | null
  publishedPageCount: number
  hasOpenDraft: boolean
  draftVersionId: number | null
  draftCreatedAt: string | null
  draftAgeDays: number | null
  uncoveredCount: number
  orphanedCount: number
  thinCount: number
  faqNeedsReviewCount: number
  isUpToDate: boolean
}

/** A row of the out of date pages list (`AIKnowledge/GetAIKnowledgeFreshnessList`): kind 1 uncovered, 2 orphaned, 3 thin. */
export interface AIKnowledgeFreshnessItem {
  rowKey: string
  portalCode: string
  portalName: string
  kind: number
  kindName: string
  pageTitle: string
  routePath: string | null
  reason: string
  sourceFeatureId: number | null
}
