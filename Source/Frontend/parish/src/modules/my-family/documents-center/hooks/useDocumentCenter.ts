import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { documentCenterService } from '../services/documentCenterService'
import type {
  CenterDocumentList, CenterDocumentQuery, CenterDocumentSaveToggle, CenterFileRequest, CenterFormSubmitInput, MyDownloadList, MyFormSubmissionList,
} from '../types/DocumentCenter.types'

/** Query keys of the Documents Center module; a list key holds the whole query. */
export const documentCenterKeys = {
  all: ['documents-center'] as const,
  summary: ['documents-center', 'summary'] as const,
  documentLists: ['documents-center', 'documents'] as const,
  documents: (query: CenterDocumentQuery) => ['documents-center', 'documents', query] as const,
  myDownloadLists: ['documents-center', 'my-downloads'] as const,
  myDownloads: (query: PageQuery) => ['documents-center', 'my-downloads', query] as const,
  preview: (request: CenterFileRequest) => ['documents-center', 'preview', request] as const,
  form: (documentId: number) => ['documents-center', 'form', documentId] as const,
  myFormLists: ['documents-center', 'my-forms'] as const,
  myForms: (query: PageQuery) => ['documents-center', 'my-forms', query] as const,
}

/** The categories with counts, the featured documents, the saved and download counts. */
export const useDocumentCenterSummary = () =>
  useQuery({ queryKey: documentCenterKeys.summary, queryFn: () => documentCenterService.summary(), select: (result) => result.data })

/** A page of the documents with the API's message (the text of an empty list); not read while My Downloads is shown. */
export const useCenterDocuments = (query: CenterDocumentQuery, enabled: boolean) =>
  useQuery({
    queryKey: documentCenterKeys.documents(query),
    queryFn: () => documentCenterService.documents(query),
    select: (result): CenterDocumentList => ({ ...result.data, statusMessage: result.statusMessage }),
    placeholderData: keepPreviousData,
    enabled,
  })

/** The person's own downloads (My Downloads), with the API's message (the text of an empty page). */
export const useMyDownloads = (query: PageQuery) =>
  useQuery({ queryKey: documentCenterKeys.myDownloads(query), queryFn: () => documentCenterService.myDownloads(query), select: (result): MyDownloadList => ({ ...result.data, statusMessage: result.statusMessage }), placeholderData: keepPreviousData })

/** The file of a document as a `Blob`, read while its preview is open (read again every time, never kept after the dialog closes). */
export const useCenterDocumentPreview = (request: CenterFileRequest | undefined) =>
  useQuery({
    queryKey: documentCenterKeys.preview(request ?? { documentId: 0 }),
    queryFn: () => documentCenterService.preview(request ?? { documentId: 0 }),
    enabled: request !== undefined,
    gcTime: 0,
    staleTime: 0,
  })

/** Reads the file to save; the page saves the `Blob`. The download count and My Downloads read again. */
export function useCenterDocumentDownload() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (request: CenterFileRequest): Promise<Blob> => documentCenterService.download(request),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: documentCenterKeys.summary })
      void client.invalidateQueries({ queryKey: documentCenterKeys.myDownloadLists })
    },
  })
}

/** Saves or unsaves a document; the summary (counts, Quick Access) and the lists read again. */
export function useToggleSavedDocument() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ documentId, save }: CenterDocumentSaveToggle): Promise<ApiResult<null>> =>
      (save ? documentCenterService.save({ documentId }) : documentCenterService.unsave(documentId)),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: documentCenterKeys.summary }), client.invalidateQueries({ queryKey: documentCenterKeys.documentLists })])
    },
  })
}

/** An online form to fill, read every time its dialog opens. */
export const useCenterForm = (documentId: number) =>
  useQuery({ queryKey: documentCenterKeys.form(documentId), queryFn: () => documentCenterService.form(documentId), select: (result) => result.data, gcTime: 0, staleTime: 0 })

/** The person's own form submissions (My Forms), with the API's message (the text of an empty page). */
export const useMyFormSubmissions = (query: PageQuery) =>
  useQuery({
    queryKey: documentCenterKeys.myForms(query),
    queryFn: () => documentCenterService.myFormSubmissions(query),
    select: (result): MyFormSubmissionList => ({ ...result.data, statusMessage: result.statusMessage }),
    placeholderData: keepPreviousData,
  })

/** Sends the answers of a form; My Forms reads again. */
export function useSubmitCenterForm() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CenterFormSubmitInput): Promise<ApiResult<number | null>> => documentCenterService.submitForm(input),
    onSuccess: () => client.invalidateQueries({ queryKey: documentCenterKeys.myFormLists }),
  })
}
