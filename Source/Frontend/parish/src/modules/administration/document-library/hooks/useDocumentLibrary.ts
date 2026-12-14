import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { documentLibraryService } from '../services/documentLibraryService'
import type {
  DocumentActivityQuery, DocumentActivityReportQuery, DocumentCategoryInput, DocumentCategoryQuery, DocumentInput, DocumentStatusInput, ExpiringDocumentQuery, LibraryDocumentQuery,
} from '../types/DocumentLibrary.types'

/** Query keys of the Document Library module; a list key holds the whole query. */
export const documentLibraryKeys = {
  all: ['document-library'] as const,
  categories: (query: DocumentCategoryQuery) => ['document-library', 'categories', query] as const,
  category: (id: number) => ['document-library', 'category', id] as const,
  options: ['document-library', 'options'] as const,
  documents: (query: LibraryDocumentQuery) => ['document-library', 'documents', query] as const,
  document: (id: number) => ['document-library', 'document', id] as const,
  file: (documentId: number, fileId: number) => ['document-library', 'file', documentId, fileId] as const,
  activity: (query: DocumentActivityQuery) => ['document-library', 'activity', query] as const,
  portalPages: ['document-library', 'portal-pages'] as const,
  activityReport: (query: DocumentActivityReportQuery) => ['document-library', 'activity-report', query] as const,
  expiring: (query: ExpiringDocumentQuery) => ['document-library', 'expiring', query] as const,
}

export const useDocumentCategories = (query: DocumentCategoryQuery) =>
  useQuery({ queryKey: documentLibraryKeys.categories(query), queryFn: () => documentLibraryService.categories(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One category, read every time the dialog opens. */
export const useDocumentCategory = (id: number | undefined) =>
  useQuery({ queryKey: documentLibraryKeys.category(id ?? 0), queryFn: () => documentLibraryService.category(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useDocumentLibraryOptions = () =>
  useQuery({ queryKey: documentLibraryKeys.options, queryFn: () => documentLibraryService.options(), select: (result) => result.data })

export const useLibraryDocuments = (query: LibraryDocumentQuery) =>
  useQuery({ queryKey: documentLibraryKeys.documents(query), queryFn: () => documentLibraryService.documents(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One document with its files, read every time the form opens. */
export const useLibraryDocument = (id: number | undefined) =>
  useQuery({ queryKey: documentLibraryKeys.document(id ?? 0), queryFn: () => documentLibraryService.document(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One stored file as a `Blob`, read while its preview is open (never cached after the dialog closes). */
export const useLibraryDocumentFile = (documentId: number | undefined, fileId: number | undefined) =>
  useQuery({
    queryKey: documentLibraryKeys.file(documentId ?? 0, fileId ?? 0),
    queryFn: () => documentLibraryService.file(documentId ?? 0, fileId ?? 0),
    enabled: documentId !== undefined && fileId !== undefined,
    gcTime: 0,
    staleTime: 0,
  })

/** The previews and downloads of one document, read while View Activity is open. */
export const useDocumentActivity = (query: DocumentActivityQuery) =>
  useQuery({ queryKey: documentLibraryKeys.activity(query), queryFn: () => documentLibraryService.activity(query), select: (result) => result.data, placeholderData: keepPreviousData, gcTime: 0 })

/** The portal pages a Link document may open (the Portal Page choices). */
export const useDocumentPortalPages = (enabled: boolean) =>
  useQuery({ queryKey: documentLibraryKeys.portalPages, queryFn: () => documentLibraryService.portalPages(), select: (result) => result.data, enabled })

/** The Document Activity report of the applied period. */
export const useDocumentActivityReport = (query: DocumentActivityReportQuery) =>
  useQuery({ queryKey: documentLibraryKeys.activityReport(query), queryFn: () => documentLibraryService.activityReport(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Expiring Soon. */
export const useExpiringDocuments = (query: ExpiringDocumentQuery) =>
  useQuery({ queryKey: documentLibraryKeys.expiring(query), queryFn: () => documentLibraryService.expiringDocuments(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add (no id) or an update of a category answers with the `ApiResult`; everything refetches. */
export function useSaveDocumentCategory() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DocumentCategoryInput): Promise<ApiResult<number | null>> =>
      (input.id === undefined ? documentLibraryService.createCategory(input) : documentLibraryService.updateCategory(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }),
  })
}

export function useDeleteDocumentCategory() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => documentLibraryService.removeCategory(id), onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }) })
}

/** An add (no id) or an update of a document answers with the `ApiResult`; everything refetches. */
export function useSaveDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DocumentInput): Promise<ApiResult<number | null>> => (input.id === undefined ? documentLibraryService.create(input) : documentLibraryService.update(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }),
  })
}

export function useRemoveDocumentFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ documentId, fileId }: { documentId: number; fileId: number }): Promise<ApiResult<null>> => documentLibraryService.removeFile(documentId, fileId),
    onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }),
  })
}

export function useSetDocumentStatus() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: DocumentStatusInput): Promise<ApiResult<null>> => documentLibraryService.setStatus(input), onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }) })
}

export function useDeleteDocument() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => documentLibraryService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: documentLibraryKeys.all }) })
}
