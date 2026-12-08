import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { documentService } from '../services/documentService'
import type { InstitutionDocumentQuery, InstitutionDocumentUpdateInput, InstitutionDocumentUploadInput } from '../types/Document.types'

/** Query keys of the Documents module; the list key holds the whole query. */
export const documentKeys = {
  all: ['documents'] as const,
  list: (query: InstitutionDocumentQuery) => ['documents', 'list', query] as const,
  row: (id: number) => ['documents', 'row', id] as const,
  types: ['documents', 'types'] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the documents; the previous rows stay on screen while the next page loads. */
export const useDocumentList = (query: InstitutionDocumentQuery) =>
  useQuery({ queryKey: documentKeys.list(query), queryFn: () => documentService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The document of the Edit Document page, read every time the page opens. */
export const useDocumentRow = (id: number | undefined) =>
  useQuery({ queryKey: documentKeys.row(id ?? 0), queryFn: () => documentService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), gcTime: 0 })

/** The document types (six fixed rows), read once and kept. */
export const useDocumentTypes = () =>
  useQuery({ queryKey: documentKeys.types, queryFn: () => documentService.types(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** Downloads one file; the page saves the blob under the client's file name. */
export const useDownloadDocument = () =>
  useMutation({ mutationFn: (id: number): Promise<Blob> => documentService.download(id) })

/** An upload answers with the `ApiResult` for the toast; the list refetches. */
export function useUploadDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionDocumentUploadInput): Promise<ApiResult<number>> => documentService.upload(input),
    onSuccess: () => client.invalidateQueries({ queryKey: documentKeys.all }),
  })
}

/** An edit answers with the `ApiResult` for the toast; the list refetches. */
export function useUpdateDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionDocumentUpdateInput): Promise<ApiResult<null>> => documentService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: documentKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the toast; the list refetches. */
export function useDeleteDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => documentService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: documentKeys.all }),
  })
}
