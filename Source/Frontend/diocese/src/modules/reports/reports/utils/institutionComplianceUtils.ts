import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { InstitutionComplianceFilter, InstitutionComplianceQuery } from '../types/InstitutionCompliance.types'

/** The page title and toast title of the Safe Environment Compliance report (opened from the Institution Report, same right). */
export const INSTITUTION_COMPLIANCE_TITLE = 'Safe Environment Compliance'

/** The route of the report (rule F-22); it has no menu entry of its own and keeps the Institution Report link highlighted. */
export const INSTITUTION_COMPLIANCE_PATH = '/reports/institution-compliance'

/** The filter row with nothing chosen. */
export const EMPTY_INSTITUTION_COMPLIANCE_FILTER: InstitutionComplianceFilter = Object.freeze({ sponsorKind: '', institutionTypeId: '', complianceStatus: '' })

/** The Compliance filter (`ComplianceStatus` of the API): every current person compliant, at least one due soon, at least one expired or not cleared. */
export const INSTITUTION_COMPLIANCE_STATUS_OPTIONS: Option[] = [
  { value: '1', label: 'All Compliant' },
  { value: '2', label: 'Some Due Soon' },
  { value: '3', label: 'Some Expired Or Not Cleared' },
]

/** The query of the report from the table state and the filter row. */
export const toInstitutionComplianceQuery = (state: TableState, filter: InstitutionComplianceFilter): InstitutionComplianceQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  sponsorKind: toPositiveInt(filter.sponsorKind),
  institutionTypeId: toPositiveInt(filter.institutionTypeId),
  complianceStatus: toPositiveInt(filter.complianceStatus),
})
