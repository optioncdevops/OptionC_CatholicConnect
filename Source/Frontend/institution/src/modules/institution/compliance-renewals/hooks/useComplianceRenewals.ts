import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { complianceRenewalService } from '../services/complianceRenewalService'
import type { ComplianceRenewalQuery } from '../types/ComplianceRenewal.types'

/** Query keys of the Compliance Renewals module; the list key holds the whole query. */
export const complianceRenewalKeys = {
  list: (query: ComplianceRenewalQuery) => ['compliance-renewals', 'list', query] as const,
  summary: ['compliance-renewals', 'summary'] as const,
}

/** One page of the items; the previous rows stay on screen while the next page loads. */
export const useComplianceRenewalList = (query: ComplianceRenewalQuery) =>
  useQuery({ queryKey: complianceRenewalKeys.list(query), queryFn: () => complianceRenewalService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The counts above the list. */
export const useComplianceSummary = () =>
  useQuery({ queryKey: complianceRenewalKeys.summary, queryFn: () => complianceRenewalService.summary(), select: (result) => result.data })
