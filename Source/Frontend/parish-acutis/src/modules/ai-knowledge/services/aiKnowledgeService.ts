import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { ApiError, httpClient } from '@app/config/httpClient'
import type {
  AIKnowledgeDiff, AIKnowledgeDiffQuery, AIKnowledgeDraftInput, AIKnowledgeDraftResult, AIKnowledgeFieldSensitivityInput, AIKnowledgeFreshnessItem, AIKnowledgeFreshnessQuery,
  AIKnowledgeFreshnessSummary, AIKnowledgeGlossaryQuery, AIKnowledgeLine, AIKnowledgePageFull,
  AIKnowledgePageKey, AIKnowledgePageQuery, AIKnowledgePageRow, AIKnowledgePageUpdateInput, AIKnowledgePublishResult, AIKnowledgeTerm, AIKnowledgeTermInput, AIKnowledgeVersion,
  AIKnowledgeVersionIdInput, AIKnowledgeVersionQuery,
} from '../types/AIKnowledge.types'

const knowledgeRoute = (action: string) => apiPath('aiAssistant', 'AIKnowledge', action)

/**
 * A call whose refusal still carries data the screen needs (a draft that is already open, the problems that stop a publish): the answer's `resultData` and message are returned with the HTTP
 * status, so the page shows the message and uses the data; any other failure is thrown.
 */
const withRefusalData = async <T>(call: () => Promise<ApiResponse<T>>): Promise<ApiResult<T>> => {
  try {
    return unwrapEnvelope(await call())
  } catch (e) {
    const body = e instanceof ApiError ? (e.body as Partial<ApiResponse<T>> | undefined) : undefined
    if (e instanceof ApiError && body?.resultData && body.statusMessage) return { data: body.resultData, statusCode: e.status, statusMessage: body.statusMessage }
    throw e
  }
}

/**
 * The knowledge catalog of the AI Knowledge screens (AI Assistant API, `AIKnowledgeController`, staff only): the lists are paged, sorted and searched on the server (rule F-14), ids travel in the
 * query string, a change is JSON. Only a Draft can be changed; the API enforces it. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiKnowledgeService = {
  versions: async (query: AIKnowledgeVersionQuery): Promise<ApiResult<PagedResult<AIKnowledgeVersion>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKnowledgeVersion>>>(knowledgeRoute('GetAIKnowledgeVersionList'), { params: query })),

  pages: async (query: AIKnowledgePageQuery): Promise<ApiResult<PagedResult<AIKnowledgePageRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKnowledgePageRow>>>(knowledgeRoute('GetAIKnowledgePageList'), { params: query })),

  page: async (key: AIKnowledgePageKey): Promise<ApiResult<AIKnowledgePageFull>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIKnowledgePageFull>>(knowledgeRoute('GetAIKnowledgePageById'), { params: key })),

  /** The diff of a version against the Published one: the counts and one page of the pages that differ. */
  diff: async (query: AIKnowledgeDiffQuery): Promise<ApiResult<AIKnowledgeDiff>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIKnowledgeDiff>>(knowledgeRoute('GetAIKnowledgeDiff'), { params: query })),

  /** The pack lines of a page that were added or removed against the Published version. */
  changedLines: async (key: AIKnowledgePageKey): Promise<ApiResult<AIKnowledgeLine[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIKnowledgeLine[]>>(knowledgeRoute('GetAIKnowledgePageChangedLines'), { params: key })),

  glossary: async (query: AIKnowledgeGlossaryQuery): Promise<ApiResult<PagedResult<AIKnowledgeTerm>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKnowledgeTerm>>>(knowledgeRoute('GetAIKnowledgeGlossaryList'), { params: query })),

  /** How far the live menu and the FAQ are ahead of the Published catalog, one row per active portal. */
  freshness: async (): Promise<ApiResult<AIKnowledgeFreshnessSummary[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIKnowledgeFreshnessSummary[]>>(knowledgeRoute('GetAIKnowledgeFreshness'))),

  /** The pages that need work in the catalog (not covered, orphaned or thin), paged, sorted and filtered on the server. */
  freshnessList: async (query: AIKnowledgeFreshnessQuery): Promise<ApiResult<PagedResult<AIKnowledgeFreshnessItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKnowledgeFreshnessItem>>>(knowledgeRoute('GetAIKnowledgeFreshnessList'), { params: query })),

  /** Opens a draft. A 409 because a draft is already open still answers with `existingDraftId`, so it is returned with its status; the other 409 (nothing published to copy) is thrown. */
  createDraft: async (input: AIKnowledgeDraftInput): Promise<ApiResult<AIKnowledgeDraftResult>> =>
    withRefusalData(() => httpClient.post<ApiResponse<AIKnowledgeDraftResult>>(knowledgeRoute('CreateAIKnowledgeDraft'), input)),

  /** Adds or updates a glossary term of a draft. */
  saveTerm: async (input: AIKnowledgeTermInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(knowledgeRoute('SaveAIKnowledgeTerm'), input)),

  /** Publishes a draft. A 400 because the draft has problems still answers with the list, so it is returned with its status; the other refusals are thrown. */
  publish: async (input: AIKnowledgeVersionIdInput): Promise<ApiResult<AIKnowledgePublishResult>> =>
    withRefusalData(() => httpClient.post<ApiResponse<AIKnowledgePublishResult>>(knowledgeRoute('PublishAIKnowledgeVersion'), input)),

  discard: async (input: AIKnowledgeVersionIdInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(knowledgeRoute('DiscardAIKnowledgeDraft'), input)),

  updatePage: async (input: AIKnowledgePageUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(knowledgeRoute('UpdateAIKnowledgePage'), input)),

  updateFieldSensitivity: async (input: AIKnowledgeFieldSensitivityInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(knowledgeRoute('UpdateAIKnowledgeFieldSensitivity'), input)),
}
