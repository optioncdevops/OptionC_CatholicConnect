/** The values the API accepts for the filters (`ComplianceRenewalQueryDTOValidator`: window 1, 30, 60 or 90; item kind 1 to 4); the API validator is authoritative. */
export const COMPLIANCE_FILTER_VALUES = Object.freeze({ windows: ['1', '30', '60', '90'], itemKinds: ['1', '2', '3', '4'] } as const)

/** A filter value the API accepts, or `null` (all) for anything else. */
export const acceptedComplianceFilter = (allowed: readonly string[], value: string | null): string | null => (value !== null && allowed.includes(value) ? value : null)
