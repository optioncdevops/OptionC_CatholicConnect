import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { reportService } from '../services/reportService'
import type { ApplicantReportQuery, InterviewReportQuery, JobReportQuery, ReportJobQuery } from '../types/Report.types'

/** Query keys of the reports; each key carries the account id (a later sign-in never shows the earlier account's rows) and the whole query. */
export const reportKeys = {
  all: ['reports'] as const,
  jobs: (accountId: string, query: ReportJobQuery) => ['reports', 'jobs', accountId, query] as const,
  job: (accountId: string, query: JobReportQuery) => ['reports', 'job', accountId, query] as const,
  applicant: (accountId: string, query: ApplicantReportQuery) => ['reports', 'applicant', accountId, query] as const,
  interview: (accountId: string, query: InterviewReportQuery) => ['reports', 'interview', accountId, query] as const,
}

/** The account id of the session. */
const useAccountId = () => useSession((state) => state.user?.id ?? '')

/** The unit's jobs for the job picker. */
export const useReportJobs = (query: ReportJobQuery) => {
  const accountId = useAccountId()
  return useQuery({ queryKey: reportKeys.jobs(accountId, query), queryFn: () => reportService.jobs(query), select: (result) => result.data.items, placeholderData: keepPreviousData })
}

/** One page of the Job Report; idle unless `enabled` (the filters are valid). */
export const useJobReport = (query: JobReportQuery, enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: reportKeys.job(accountId, query),
    queryFn: () => reportService.jobReport(query),
    select: (result) => result.data,
    enabled,
    placeholderData: keepPreviousData,
    refetchOnMount: 'always',
  })
}

/** One page of the Applicant Report; idle unless `enabled`; no retry of a 404 (a job outside the unit). */
export const useApplicantReport = (query: ApplicantReportQuery, enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: reportKeys.applicant(accountId, query),
    queryFn: () => reportService.applicantReport(query),
    select: (result) => result.data,
    enabled,
    retry: false,
    placeholderData: keepPreviousData,
    refetchOnMount: 'always',
  })
}

/** One page of the Interview Report; idle unless `enabled` (both dates set and in range); no retry of a 404. */
export const useInterviewReport = (query: InterviewReportQuery, enabled: boolean) => {
  const accountId = useAccountId()
  return useQuery({
    queryKey: reportKeys.interview(accountId, query),
    queryFn: () => reportService.interviewReport(query),
    select: (result) => result.data,
    enabled,
    retry: false,
    placeholderData: keepPreviousData,
    refetchOnMount: 'always',
  })
}

/** Exports the Job Report of the given filter: the file comes back as a `Blob` for the page to save. */
export const useExportJobReport = () => useMutation({ mutationFn: (query: JobReportQuery): Promise<Blob> => reportService.exportJobReport(query) })

/** Exports the Applicant Report of the given filter. */
export const useExportApplicantReport = () => useMutation({ mutationFn: (query: ApplicantReportQuery): Promise<Blob> => reportService.exportApplicantReport(query) })

/** Exports the Interview Report of the given filter. */
export const useExportInterviewReport = () => useMutation({ mutationFn: (query: InterviewReportQuery): Promise<Blob> => reportService.exportInterviewReport(query) })
