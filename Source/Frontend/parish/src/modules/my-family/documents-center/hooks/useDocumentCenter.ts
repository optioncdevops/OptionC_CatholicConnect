import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { documentCenterService } from '../services/documentCenterService'
import type { CenterDocumentQuery, CenterFileRequest } from '../types/DocumentCenter.types'

/** Query keys of the Documents Center module; the list key holds the whole query. */
export const documentCenterKeys = {
  all: ['documents-center'] as const,
  summary: ['documents-center', 'summary'] as const,
  documents: (query: CenterDocumentQuery) => ['documents-center', 'documents', query] as const,
  preview: (request: CenterFileRequest) => ['documents-center', 'preview', request] as const,
}

/** The categories with counts and the featured documents. */
export const useDocumentCenterSummary = () =>
  useQuery({ queryKey: documentCenterKeys.summary, queryFn: () => documentCenterService.summary(), select: (result) => result.data })

export const useCenterDocuments = (query: CenterDocumentQuery) =>
  useQuery({ queryKey: documentCenterKeys.documents(query), queryFn: () => documentCenterService.documents(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The file of a document as a `Blob`, read while its preview is open (read again every time, never kept after the dialog closes). */
export const useCenterDocumentPreview = (request: CenterFileRequest | undefined) =>
  useQuery({
    queryKey: documentCenterKeys.preview(request ?? { documentId: 0 }),
    queryFn: () => documentCenterService.preview(request ?? { documentId: 0 }),
    enabled: request !== undefined,
    gcTime: 0,
    staleTime: 0,
  })

/** Reads the file to save; the page saves the `Blob`. */
export function useCenterDocumentDownload() {
  return useMutation({ mutationFn: (request: CenterFileRequest): Promise<Blob> => documentCenterService.download(request) })
}
