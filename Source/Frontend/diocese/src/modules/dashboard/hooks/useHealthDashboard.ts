import type { PageQuery } from '@app/api/unwrapEnvelope'
import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { healthDashboardService } from '../services/healthDashboardService'
import type { ExportFormat, HealthPeriod, LeadershipQuery, MinistriesQuery, PastorHistoryQuery } from '../types/HealthDashboard.types'

/** Query keys of the health dashboard: one place; every key holds the whole period so a change of the date filter refetches. */
export const healthKeys = {
  all: ['health-dashboard'] as const,
  overview: (period: HealthPeriod) => ['health-dashboard', 'overview', period] as const,
  leadership: (query: LeadershipQuery) => ['health-dashboard', 'leadership', query] as const,
  pastorHistory: (query: PastorHistoryQuery) => ['health-dashboard', 'pastor-history', query] as const,
  congregations: (query: PageQuery) => ['health-dashboard', 'congregations', query] as const,
  congregationHistory: (congregationId: number, pageNumber: number, pageSize: number) => ['health-dashboard', 'congregation-history', congregationId, pageNumber, pageSize] as const,
  institutions: ['health-dashboard', 'institutions'] as const,
  institutionDirectory: (query: PageQuery) => ['health-dashboard', 'institution-directory', query] as const,
  institutionHistory: (institutionId: number, pageNumber: number, pageSize: number) => ['health-dashboard', 'institution-history', institutionId, pageNumber, pageSize] as const,
  parishAnalytics: (period: HealthPeriod) => ['health-dashboard', 'parish-analytics', period] as const,
  parishDrilldown: (parishId: number, period: HealthPeriod) => ['health-dashboard', 'parish-drilldown', parishId, period] as const,
  parishDirectory: (query: PageQuery) => ['health-dashboard', 'parish-directory', query] as const,
  clergyOptions: ['health-dashboard', 'clergy-options'] as const,
  clergyCongregations: (period: HealthPeriod) => ['health-dashboard', 'clergy-congregations', period] as const,
  clergyPeople: (period: HealthPeriod) => ['health-dashboard', 'clergy-people', period] as const,
  clergyAssignments: (personId: number, period: HealthPeriod) => ['health-dashboard', 'clergy-assignments', personId, period] as const,
  ministriesActivities: (query: MinistriesQuery) => ['health-dashboard', 'ministries-activities', query] as const,
  governance: (period: HealthPeriod) => ['health-dashboard', 'governance', period] as const,
}

export const useHealthOverview = (period: HealthPeriod) =>
  useQuery({ queryKey: healthKeys.overview(period), queryFn: () => healthDashboardService.overview(period), select: (result) => result.data, placeholderData: keepPreviousData })

/** The three tab reads below are asked for only while their tab is open (`enabled`), so the landing page makes one call. */
export const useHealthLeadership = (query: LeadershipQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.leadership(query), queryFn: () => healthDashboardService.leadership(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthPastorHistory = (query: PastorHistoryQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.pastorHistory(query), queryFn: () => healthDashboardService.pastorHistory(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthParishAnalytics = (period: HealthPeriod, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.parishAnalytics(period), queryFn: () => healthDashboardService.parishAnalytics(period), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthParishDrilldown = (parishId: number | undefined, period: HealthPeriod) =>
  useQuery({ queryKey: healthKeys.parishDrilldown(parishId ?? 0, period), queryFn: () => healthDashboardService.parishDrilldown(parishId ?? 0, period), select: (result) => result.data, enabled: parishId !== undefined })

export const useHealthParishDirectory = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.parishDirectory(query), queryFn: () => healthDashboardService.parishDirectory(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthCongregations = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.congregations(query), queryFn: () => healthDashboardService.congregations(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthCongregationHistory = (congregationId: number | undefined, pageNumber: number, pageSize: number) =>
  useQuery({ queryKey: healthKeys.congregationHistory(congregationId ?? 0, pageNumber, pageSize), queryFn: () => healthDashboardService.congregationHistory(congregationId ?? 0, pageNumber, pageSize), select: (result) => result.data, placeholderData: keepPreviousData, enabled: congregationId !== undefined })

export const useHealthInstitutions = (enabled: boolean) =>
  useQuery({ queryKey: healthKeys.institutions, queryFn: () => healthDashboardService.institutions(), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthInstitutionDirectory = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.institutionDirectory(query), queryFn: () => healthDashboardService.institutionDirectory(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthInstitutionHistory = (institutionId: number | undefined, pageNumber: number, pageSize: number) =>
  useQuery({ queryKey: healthKeys.institutionHistory(institutionId ?? 0, pageNumber, pageSize), queryFn: () => healthDashboardService.institutionHistory(institutionId ?? 0, pageNumber, pageSize), select: (result) => result.data, placeholderData: keepPreviousData, enabled: institutionId !== undefined })

export const useHealthClergyOptions = (enabled: boolean) =>
  useQuery({ queryKey: healthKeys.clergyOptions, queryFn: () => healthDashboardService.clergyOptions(), select: (result) => result.data, enabled })

export const useHealthClergyCongregations = (period: HealthPeriod, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.clergyCongregations(period), queryFn: () => healthDashboardService.clergyCongregations(period), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthClergyPeople = (period: HealthPeriod, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.clergyPeople(period), queryFn: () => healthDashboardService.clergyPeople(period), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthClergyAssignments = (personId: number | undefined, period: HealthPeriod) =>
  useQuery({ queryKey: healthKeys.clergyAssignments(personId ?? 0, period), queryFn: () => healthDashboardService.clergyAssignments(personId ?? 0, period), select: (result) => result.data, enabled: personId !== undefined })

export const useHealthMinistriesActivities = (query: MinistriesQuery, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.ministriesActivities(query), queryFn: () => healthDashboardService.ministriesActivities(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

export const useHealthGovernance = (period: HealthPeriod, enabled: boolean) =>
  useQuery({ queryKey: healthKeys.governance(period), queryFn: () => healthDashboardService.governance(period), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** Export (prototype: answers with the notice only; the real action will return the file). */
export const useExportHealthReport = () =>
  useMutation({ mutationFn: (input: { report: string; format: ExportFormat; period: HealthPeriod }) => healthDashboardService.exportReport(input.report) })
