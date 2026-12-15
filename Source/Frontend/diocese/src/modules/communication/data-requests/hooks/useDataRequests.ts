import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { dataRequestService } from '../services/dataRequestService'
import type { CategoryInput, DataRequestInput, DispositionInput } from '../types/DataRequest.types'
import { toCategories, toDataRequests, toFormOptions, toSchoolStatuses, toSubmissionsPage } from '../utils/dataRequestUtils'

/** Query keys of the Data Request pages: one place, so a mutation invalidates every list it may have changed. */
export const dataRequestKeys = {
  all: ['data-requests'] as const,
  requests: () => ['data-requests', 'requests'] as const,
  categories: () => ['data-requests', 'categories'] as const,
  schools: () => ['data-requests', 'schools'] as const,
  archive: () => ['data-requests', 'archive'] as const,
  formOptions: () => ['data-requests', 'form-options'] as const,
  submissions: (requestId: number) => ['data-requests', 'submissions', requestId] as const,
}

/** The active requests. The legacy API cannot page, so every list of these pages comes whole (client-mode tables). */
export const useDataRequestList = () =>
  useQuery({ queryKey: dataRequestKeys.requests(), queryFn: () => dataRequestService.requests(), select: (result) => toDataRequests(result.data) })

/** The categories with their active requests. */
export const useDataRequestCategories = () =>
  useQuery({ queryKey: dataRequestKeys.categories(), queryFn: () => dataRequestService.categories(), select: (result) => toCategories(result.data) })

/** The submission status per school (asked for when its tab opens: the tab is rendered only while active). */
export const useSchoolStatus = () =>
  useQuery({ queryKey: dataRequestKeys.schools(), queryFn: () => dataRequestService.schoolStatus(), select: (result) => toSchoolStatuses(result.data) })

/** The archived requests (asked for when its tab opens). The archive grows without bound in the legacy system. */
export const useArchivedRequests = () =>
  useQuery({ queryKey: dataRequestKeys.archive(), queryFn: () => dataRequestService.archive(), select: (result) => toDataRequests(result.data) })

/** The options of the request form. */
export const useDataRequestFormOptions = () =>
  useQuery({ queryKey: dataRequestKeys.formOptions(), queryFn: () => dataRequestService.formOptions(), select: (result) => toFormOptions(result.data) })

/** One request and the latest submission of each school (`undefined` data when the request is not found). */
export const useSubmissions = (requestId: number | undefined) =>
  useQuery({ queryKey: dataRequestKeys.submissions(requestId ?? 0), queryFn: () => dataRequestService.submissions(requestId ?? 0), select: (result) => toSubmissionsPage(result.data), enabled: Boolean(requestId) })

/** Downloads one submission's file; the page saves it with `downloadBlob`. */
export const useDownloadSubmissionFile = () =>
  useMutation({ mutationFn: (submissionId: number): Promise<Blob> => dataRequestService.downloadSubmissionFile(submissionId) })

/** A mutation of the data requests that refreshes every list of the feature once it succeeds. */
const useDataRequestMutation = <TInput>(call: (input: TInput) => ReturnType<typeof dataRequestService.saveRequest>) => {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: () => client.invalidateQueries({ queryKey: dataRequestKeys.all }) })
}

/** Adds a category. */
export const useInsertCategory = () => useDataRequestMutation((input: CategoryInput) => dataRequestService.insertCategory(input))

/**
 * Adds a category from the + of the request form: only the category lists are read again (not the requests, which the open form was filled from, so its unsaved
 * edits stay), and the call returns once they are loaded.
 */
export const useInsertCategoryForForm = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CategoryInput) => dataRequestService.insertCategory(input),
    onSuccess: () => Promise.all([client.invalidateQueries({ queryKey: dataRequestKeys.categories() }), client.invalidateQueries({ queryKey: dataRequestKeys.formOptions() })]),
  })
}

/** Deletes a category. */
export const useDeleteCategory = () => useDataRequestMutation((categoryId: number) => dataRequestService.deleteCategory(categoryId))

/** Adds or updates a request. */
export const useSaveDataRequest = () => useDataRequestMutation((input: DataRequestInput) => dataRequestService.saveRequest(input))

/** Cancels a request. */
export const useCancelDataRequest = () => useDataRequestMutation((requestId: number) => dataRequestService.cancelRequest(requestId))

/** Completes and archives a request (`isComplete` true) or reverses the archive. */
export const useCompleteDataRequest = () =>
  useDataRequestMutation(({ requestId, isComplete }: { requestId: number; isComplete: boolean }) => dataRequestService.completeRequest(requestId, isComplete))

/** Accepts, rejects or resets one submission. */
export const useSaveDisposition = () => useDataRequestMutation((input: DispositionInput) => dataRequestService.saveDisposition(input))
