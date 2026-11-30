import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { schoolReportService } from '../services/schoolReportService'
import type { AdHocResultsQuery, AdHocType, SaveAdHocReportInput } from '../types/AdHocReport.types'
import { adHocTypeId, toAdHocDefinition, toAdHocReports, toAdHocResultTable } from '../utils/adHocReportUtils'
import { toReportCatalogue } from '../utils/schoolReportUtils'
import { schoolReportKeys } from './useSchoolReports'

/** Every category of the catalogue. */
const ALL_CATEGORIES = -1

/** The saved ad hoc reports the caller may see (from the catalogue of every category; a few dozen per diocese, so the list comes whole). */
export const useAdHocReportList = () =>
  useQuery({
    queryKey: schoolReportKeys.catalogue(ALL_CATEGORIES),
    queryFn: () => schoolReportService.catalogue(ALL_CATEGORIES),
    select: (result) => toAdHocReports(toReportCatalogue(result.data).reports),
  })

/** The builder of a type: the saved report (`reportId` > 0) or a new one, with the option lists of the type. */
export const useAdHocDefinition = (type: AdHocType, reportId: number | undefined) =>
  useQuery({
    queryKey: schoolReportKeys.adHocPage(reportId ?? 0, adHocTypeId(type)),
    queryFn: () => schoolReportService.adHocPage(reportId ?? 0, adHocTypeId(type)),
    select: (result) => toAdHocDefinition(result.data),
  })

/**
 * The rows of an ad hoc run. Nothing is asked until the report is run (`query` undefined); `run` counts the runs, so running again asks
 * the legacy API again. The legacy API cannot page: the whole result comes at once and pages in the browser.
 */
export const useAdHocResults = (type: AdHocType, query: AdHocResultsQuery | undefined, run: number) =>
  useQuery({
    queryKey: schoolReportKeys.adHocResults(adHocTypeId(type), query, run),
    queryFn: () => schoolReportService.adHocResults(type, query ?? {}),
    select: (result) => toAdHocResultTable(result.data),
    enabled: query !== undefined,
    retry: false,
  })

/** Adds or updates an ad hoc report; answers the `ApiResult` (the id) for the page's toast. */
export function useSaveAdHocReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SaveAdHocReportInput) => schoolReportService.saveAdHocReport(input),
    onSuccess: () => client.invalidateQueries({ queryKey: schoolReportKeys.all }),
  })
}

/** Deletes an ad hoc report; answers the `ApiResult` for the page's toast. */
export function useDeleteAdHocReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => schoolReportService.deleteAdHocReport(id),
    onSuccess: () => client.invalidateQueries({ queryKey: schoolReportKeys.all }),
  })
}
