import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { reportService } from '../services/reportService'
import type {
  DirectoryQuery,
  FamilyStatisticsFilter,
  MailingLabelQuery,
  MassRequestReportQuery,
  MinistryKind,
  MinistryMemberReportQuery,
  MinistryReportQuery,
  ParishMemberReportQuery,
  ReportPrintData,
  ReportRangeQuery,
  ReportRequest,
} from '../types/Report.types'

/** Query keys of the reports: one place; every key holds the whole query, so a filter, page or sort change reads again. */
export const reportKeys = {
  all: ['reports'] as const,
  birthdays: (query: ReportRangeQuery) => ['reports', 'birthdays', query] as const,
  registeredMembers: (query: ReportRangeQuery) => ['reports', 'registered-members', query] as const,
  parishMembers: (query: ParishMemberReportQuery) => ['reports', 'parish-members', query] as const,
  memberNotes: (query: ReportRangeQuery) => ['reports', 'member-notes', query] as const,
  directory: (query: DirectoryQuery) => ['reports', 'directory', query] as const,
  directoryFamily: (id: number) => ['reports', 'directory-family', id] as const,
  familyStatisticsOptions: () => ['reports', 'family-statistics-options'] as const,
  familyStatistics: (filter: FamilyStatisticsFilter) => ['reports', 'family-statistics', filter] as const,
  ministryOptions: (kind: MinistryKind) => ['reports', 'ministry-options', kind] as const,
  ministryMembers: (query: MinistryMemberReportQuery) => ['reports', 'ministry-members', query] as const,
  ministries: (query: MinistryReportQuery) => ['reports', 'ministries', query] as const,
  baptisms: (query: ReportRangeQuery) => ['reports', 'baptisms', query] as const,
  eucharists: (query: ReportRangeQuery) => ['reports', 'eucharists', query] as const,
  confirmations: (query: ReportRangeQuery) => ['reports', 'confirmations', query] as const,
  matrimonies: (query: ReportRangeQuery) => ['reports', 'matrimonies', query] as const,
  funerals: (query: ReportRangeQuery) => ['reports', 'funerals', query] as const,
  print: (request: ReportRequest) => ['reports', 'print', request] as const,
  mailingLabels: (query: MailingLabelQuery) => ['reports', 'mailing-labels', query] as const,
  massRequests: (query: MassRequestReportQuery) => ['reports', 'mass-requests', query] as const,
  certificateTemplates: ['reports', 'certificate-templates'] as const,
}

/** One page of the Birthday Report; the previous rows stay on screen while the next page loads. */
export const useBirthdays = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.birthdays(query), queryFn: () => reportService.birthdays(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Member Statistics report. */
export const useRegisteredMembers = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.registeredMembers(query), queryFn: () => reportService.registeredMembers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Parish Member report. */
export const useParishMembers = (query: ParishMemberReportQuery) =>
  useQuery({ queryKey: reportKeys.parishMembers(query), queryFn: () => reportService.parishMembers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Member Notes report. */
export const useMemberNotes = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.memberNotes(query), queryFn: () => reportService.memberNotes(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of a member directory type. */
export const useDirectory = (query: DirectoryQuery) =>
  useQuery({ queryKey: reportKeys.directory(query), queryFn: () => reportService.directory(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A family of the directory with its members; not read without an id. */
export const useDirectoryFamily = (id: number | undefined) =>
  useQuery({ queryKey: reportKeys.directoryFamily(id ?? 0), queryFn: () => reportService.directoryFamily(id ?? 0), select: (result) => result.data, enabled: id !== undefined })

/** The years and churches of the family statistics filters. */
export const useFamilyStatisticsOptions = () =>
  useQuery({ queryKey: reportKeys.familyStatisticsOptions(), queryFn: () => reportService.familyStatisticsOptions(), select: (result) => result.data })

/** The year of a family statistics query not yet chosen (the query is disabled then, so it is never sent). */
const NO_STATISTICS: FamilyStatisticsFilter = { year: 0 }

/** The family statistics of a year; not read before a year is known. */
export const useFamilyStatistics = (filter: FamilyStatisticsFilter | undefined) =>
  useQuery({ queryKey: reportKeys.familyStatistics(filter ?? NO_STATISTICS), queryFn: () => reportService.familyStatistics(filter ?? NO_STATISTICS), select: (result) => result.data, enabled: filter !== undefined, placeholderData: keepPreviousData })

/** The ministries of a kind (the Ministry select of the ministry members report). */
export const useMinistryOptions = (kind: MinistryKind) =>
  useQuery({ queryKey: reportKeys.ministryOptions(kind), queryFn: () => reportService.ministryOptions(kind), select: (result) => result.data })

/** One page of the ministry members report. */
export const useMinistryMembers = (query: MinistryMemberReportQuery) =>
  useQuery({ queryKey: reportKeys.ministryMembers(query), queryFn: () => reportService.ministryMembers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the parish ministries report. */
export const useMinistries = (query: MinistryReportQuery) =>
  useQuery({ queryKey: reportKeys.ministries(query), queryFn: () => reportService.ministries(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Baptism Report. */
export const useBaptismReport = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.baptisms(query), queryFn: () => reportService.baptisms(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Holy Eucharist Report. */
export const useEucharistReport = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.eucharists(query), queryFn: () => reportService.eucharists(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Confirmation Report. */
export const useConfirmationReport = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.confirmations(query), queryFn: () => reportService.confirmations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Matrimony Report. */
export const useMatrimonyReport = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.matrimonies(query), queryFn: () => reportService.matrimonies(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Bereavement And Funeral Report. */
export const useFuneralReport = (query: ReportRangeQuery) =>
  useQuery({ queryKey: reportKeys.funerals(query), queryFn: () => reportService.funerals(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the Mass Request Report. */
export const useMassRequestReport = (query: MassRequestReportQuery) =>
  useQuery({ queryKey: reportKeys.massRequests(query), queryFn: () => reportService.massRequests(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The query of mailing labels not generated yet (the query is disabled then, so it is never sent). */
const NO_LABELS: MailingLabelQuery = { target: 1, format: 1 }

/** The mailing labels of a target in a format; not read before Generate Labels, never served from the cache (labels follow the live families). A refusal (too many labels) is the query's error. */
export const useMailingLabels = (query: MailingLabelQuery | undefined) =>
  useQuery({ queryKey: reportKeys.mailingLabels(query ?? NO_LABELS), queryFn: () => reportService.mailingLabels(query ?? NO_LABELS), select: (result) => result.data, enabled: query !== undefined, retry: false, staleTime: 0, gcTime: 0 })

/** Reads the print of a report and tags it with its report, so the print page picks the matching columns. */
const readPrint = async (request: ReportRequest): Promise<ReportPrintData> => {
  switch (request.kind) {
    case 'birthdays':
      return { kind: request.kind, print: (await reportService.printBirthdays(request.filter)).data }
    case 'registeredMembers':
      return { kind: request.kind, print: (await reportService.printRegisteredMembers(request.filter)).data }
    case 'parishMembers':
      return { kind: request.kind, print: (await reportService.printParishMembers(request.filter)).data }
    case 'memberNotes':
      return { kind: request.kind, print: (await reportService.printMemberNotes(request.filter)).data }
    case 'directory':
      return { kind: request.kind, type: request.filter.type, print: (await reportService.printDirectory(request.filter)).data }
    case 'familyStatistics':
      return { kind: request.kind, print: (await reportService.printFamilyStatistics(request.filter)).data }
    case 'ministryMembers':
      return { kind: request.kind, print: (await reportService.printMinistryMembers(request.filter)).data }
    case 'ministries':
      return { kind: request.kind, print: (await reportService.printMinistries(request.filter)).data }
    case 'baptisms':
      return { kind: request.kind, print: (await reportService.printBaptismReport(request.filter)).data }
    case 'eucharists':
      return { kind: request.kind, print: (await reportService.printEucharistReport(request.filter)).data }
    case 'confirmations':
      return { kind: request.kind, print: (await reportService.printConfirmationReport(request.filter)).data }
    case 'matrimonies':
      return { kind: request.kind, print: (await reportService.printMatrimonyReport(request.filter)).data }
    case 'funerals':
      return { kind: request.kind, print: (await reportService.printFuneralReport(request.filter)).data }
    case 'massRequests':
      return { kind: request.kind, print: (await reportService.printMassRequests(request.filter)).data }
  }
}

/** The request of a print page opened without a report (the query is disabled then, so it is never sent). */
const NO_REQUEST: ReportRequest = { kind: 'directory', filter: { type: 1 } }

/** The print of a report (every row, at most 2,000, with the letterhead); not read without a request. A refusal (too many rows) is the query's error. */
export const useReportPrint = (request: ReportRequest | undefined) =>
  useQuery({ queryKey: reportKeys.print(request ?? NO_REQUEST), queryFn: () => readPrint(request ?? NO_REQUEST), enabled: request !== undefined, retry: false })

/** The Excel file of a report (at most 20,000 rows); the page saves it under the report's name. */
export function useReportExport() {
  return useMutation({
    mutationFn: async (request: ReportRequest): Promise<Blob> => {
      switch (request.kind) {
        case 'birthdays':
          return await reportService.exportBirthdays(request.filter)
        case 'registeredMembers':
          return await reportService.exportRegisteredMembers(request.filter)
        case 'parishMembers':
          return await reportService.exportParishMembers(request.filter)
        case 'memberNotes':
          return await reportService.exportMemberNotes(request.filter)
        case 'directory':
          return await reportService.exportDirectory(request.filter)
        case 'familyStatistics':
          return await reportService.exportFamilyStatistics(request.filter)
        case 'ministryMembers':
          return await reportService.exportMinistryMembers(request.filter)
        case 'ministries':
          return await reportService.exportMinistries(request.filter)
        case 'baptisms':
          return await reportService.exportBaptismReport(request.filter)
        case 'eucharists':
          return await reportService.exportEucharistReport(request.filter)
        case 'confirmations':
          return await reportService.exportConfirmationReport(request.filter)
        case 'matrimonies':
          return await reportService.exportMatrimonyReport(request.filter)
        case 'funerals':
          return await reportService.exportFuneralReport(request.filter)
        case 'massRequests':
          return await reportService.exportMassRequests(request.filter)
      }
    },
  })
}

/**
 * The templates each certificate can be printed with and the parish's default (Report Settings). Read fresh each time a certificate page opens (`staleTime: 0`), so a
 * template designed or chosen on Report Settings applies at once; no retry, the page then opens the standard layout.
 */
export const useCertificateTemplateOptions = () =>
  useQuery({ queryKey: reportKeys.certificateTemplates, queryFn: () => reportService.certificateTemplateOptions(), select: (result) => result.data, staleTime: 0, retry: false })
