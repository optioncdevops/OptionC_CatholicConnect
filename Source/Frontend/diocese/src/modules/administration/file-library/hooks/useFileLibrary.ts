import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { fileLibraryService } from '../services/fileLibraryService'
import type { FileSaveInput } from '../types/FileLibrary.types'
import { toFileAccessLog, toFileLibraryDetails, toLibraryFiles } from '../utils/fileLibraryUtils'

/** Query keys of the File Library screens: one place, so a mutation invalidates exactly what it changed. */
export const fileLibraryKeys = {
  all: ['file-library'] as const,
  list: () => ['file-library', 'list'] as const,
  details: (id: number) => ['file-library', 'details', id] as const,
  accessLog: (id: number) => ['file-library', 'access-log', id] as const,
  preview: (fileName: string) => ['file-library', 'preview', fileName] as const,
}

/** The files of the diocese. The legacy API cannot page, so the list comes whole (at most a few hundred files) and the table works in the browser. */
export const useFileLibraryList = () =>
  useQuery({ queryKey: fileLibraryKeys.list(), queryFn: () => fileLibraryService.list(), select: (result) => toLibraryFiles(result.data) })

/** The file (none for an add, `undefined` id) and the option lists of the add or edit page. */
export const useFileLibraryDetails = (id: number | undefined) =>
  useQuery({ queryKey: fileLibraryKeys.details(id ?? 0), queryFn: () => fileLibraryService.details(id), select: (result) => toFileLibraryDetails(result.data) })

/** The access log of one file; nothing is asked until a file is chosen. */
export const useFileAccessLog = (id: number | undefined) =>
  useQuery({ queryKey: fileLibraryKeys.accessLog(id ?? 0), queryFn: () => fileLibraryService.accessLog(id ?? 0), select: (result) => toFileAccessLog(result.data), enabled: Boolean(id) })

/** An add or an update; answers the `ApiResult` for the page's toast. */
export function useSaveLibraryFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FileSaveInput): Promise<ApiResult<null>> => fileLibraryService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: fileLibraryKeys.all }),
  })
}

export function useDeleteLibraryFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => fileLibraryService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: fileLibraryKeys.all }),
  })
}

/** A stored file for the preview dialog; nothing is asked until a file is chosen, and the bytes are not kept once the dialog closes. */
export const useLibraryFilePreview = (fileName: string | undefined) =>
  useQuery({ queryKey: fileLibraryKeys.preview(fileName ?? ''), queryFn: () => fileLibraryService.preview(fileName ?? ''), enabled: Boolean(fileName), gcTime: 0 })

/** Fetches a stored file for a download; the page saves it with `downloadBlob`. */
export const useDownloadLibraryFile = () =>
  useMutation({ mutationFn: (fileName: string): Promise<Blob> => fileLibraryService.preview(fileName) })
