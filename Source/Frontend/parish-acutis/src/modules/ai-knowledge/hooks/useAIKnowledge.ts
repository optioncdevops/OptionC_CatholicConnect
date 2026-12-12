import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { aiKnowledgeService } from '../services/aiKnowledgeService'
import type {
  AIKnowledgeDiffQuery, AIKnowledgeDraftInput, AIKnowledgeDraftResult, AIKnowledgeFieldSensitivityInput, AIKnowledgeFreshnessQuery, AIKnowledgeGlossaryQuery, AIKnowledgePageKey, AIKnowledgePageQuery,
  AIKnowledgePageUpdateInput, AIKnowledgePublishResult, AIKnowledgeTermInput, AIKnowledgeVersionIdInput, AIKnowledgeVersionQuery,
} from '../types/AIKnowledge.types'

/** Query keys of the AI knowledge module: one place, so a mutation invalidates exactly what it changed. */
export const aiKnowledgeKeys = {
  all: ['ai-knowledge'] as const,
  versions: (query: AIKnowledgeVersionQuery) => ['ai-knowledge', 'versions', query] as const,
  pages: (query: AIKnowledgePageQuery) => ['ai-knowledge', 'pages', query] as const,
  page: (key: AIKnowledgePageKey) => ['ai-knowledge', 'page', key] as const,
  diff: (query: AIKnowledgeDiffQuery) => ['ai-knowledge', 'diff', query] as const,
  lines: (key: AIKnowledgePageKey) => ['ai-knowledge', 'lines', key] as const,
  glossary: (query: AIKnowledgeGlossaryQuery) => ['ai-knowledge', 'glossary', query] as const,
  freshness: ['ai-knowledge', 'freshness'] as const,
  freshnessList: (query: AIKnowledgeFreshnessQuery) => ['ai-knowledge', 'freshness-list', query] as const,
}

/** One page of the versions (paged, sorted and filtered on the server); the previous page stays while the next loads. */
export const useAIKnowledgeVersionList = (query: AIKnowledgeVersionQuery) =>
  useQuery({ queryKey: aiKnowledgeKeys.versions(query), queryFn: () => aiKnowledgeService.versions(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One version (the list filtered by its id); it runs only when a version is chosen. */
export const useAIKnowledgeVersion = (versionId: number | undefined) => {
  const query: AIKnowledgeVersionQuery = { versionId, pageNumber: 1, pageSize: 1 }
  return useQuery({ queryKey: aiKnowledgeKeys.versions(query), queryFn: () => aiKnowledgeService.versions(query), select: (result) => result.data.items[0], enabled: versionId !== undefined })
}

/** One page of the pages of a version (paged, sorted and searched on the server). */
export const useAIKnowledgePageList = (query: AIKnowledgePageQuery) =>
  useQuery({ queryKey: aiKnowledgeKeys.pages(query), queryFn: () => aiKnowledgeService.pages(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page with its fields, actions, file rules and related pages; it runs only when a page is chosen. */
export const useAIKnowledgePage = (key: AIKnowledgePageKey | undefined) =>
  useQuery({ queryKey: aiKnowledgeKeys.page(key ?? { versionId: 0, pageCode: '' }), queryFn: () => aiKnowledgeService.page(key ?? { versionId: 0, pageCode: '' }), select: (result) => result.data, enabled: key !== undefined })

/** The diff of a draft against the Published version (paged on the server); it runs only when `enabled`. */
export const useAIKnowledgeDiff = (query: AIKnowledgeDiffQuery, enabled: boolean) =>
  useQuery({ queryKey: aiKnowledgeKeys.diff(query), queryFn: () => aiKnowledgeService.diff(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The changed pack lines of a page; it runs only when a page is chosen. */
export const useAIKnowledgeChangedLines = (key: AIKnowledgePageKey | undefined) =>
  useQuery({ queryKey: aiKnowledgeKeys.lines(key ?? { versionId: 0, pageCode: '' }), queryFn: () => aiKnowledgeService.changedLines(key ?? { versionId: 0, pageCode: '' }), select: (result) => result.data, enabled: key !== undefined })

/** One page of the glossary of a version (paged and searched on the server). */
export const useAIKnowledgeGlossary = (query: AIKnowledgeGlossaryQuery) =>
  useQuery({ queryKey: aiKnowledgeKeys.glossary(query), queryFn: () => aiKnowledgeService.glossary(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The freshness summary of every active portal (the strip of the list page); a publish refetches it. */
export const useAIKnowledgeFreshness = () =>
  useQuery({ queryKey: aiKnowledgeKeys.freshness, queryFn: () => aiKnowledgeService.freshness(), select: (result) => result.data })

/** One page of the out of date pages (paged, sorted and filtered on the server). */
export const useAIKnowledgeFreshnessList = (query: AIKnowledgeFreshnessQuery) =>
  useQuery({ queryKey: aiKnowledgeKeys.freshnessList(query), queryFn: () => aiKnowledgeService.freshnessList(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Every change of a version also changes what the other lists show, so each mutation refetches every knowledge query. */
const useInvalidateKnowledge = () => {
  const client = useQueryClient()
  return async () => { await client.invalidateQueries({ queryKey: aiKnowledgeKeys.all }) }
}

/** A new draft answers with the `ApiResult` (and the new id) for the page's toast; a draft that is already open answers with its id and the 409 message. */
export function useCreateAIKnowledgeDraft() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgeDraftInput): Promise<ApiResult<AIKnowledgeDraftResult>> => aiKnowledgeService.createDraft(input), onSuccess: invalidate })
}

/** A term save answers with the `ApiResult` for the page's toast. */
export function useSaveAIKnowledgeTerm() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgeTermInput): Promise<ApiResult<null>> => aiKnowledgeService.saveTerm(input), onSuccess: invalidate })
}

/** A publish answers with the `ApiResult`; a draft with problems answers with the problem list and the 400 message. The queries refetch either way. */
export function usePublishAIKnowledgeVersion() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgeVersionIdInput): Promise<ApiResult<AIKnowledgePublishResult>> => aiKnowledgeService.publish(input), onSettled: invalidate })
}

/** A discard answers with the `ApiResult` for the page's toast. */
export function useDiscardAIKnowledgeDraft() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgeVersionIdInput): Promise<ApiResult<null>> => aiKnowledgeService.discard(input), onSuccess: invalidate })
}

/** A page text update answers with the `ApiResult` for the page's toast. */
export function useUpdateAIKnowledgePage() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgePageUpdateInput): Promise<ApiResult<null>> => aiKnowledgeService.updatePage(input), onSuccess: invalidate })
}

/** A sensitivity change answers with the `ApiResult` for the page's toast. */
export function useUpdateAIKnowledgeFieldSensitivity() {
  const invalidate = useInvalidateKnowledge()
  return useMutation({ mutationFn: (input: AIKnowledgeFieldSensitivityInput): Promise<ApiResult<null>> => aiKnowledgeService.updateFieldSensitivity(input), onSuccess: invalidate })
}
