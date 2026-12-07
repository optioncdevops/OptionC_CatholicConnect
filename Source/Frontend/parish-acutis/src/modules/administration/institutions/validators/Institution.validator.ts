/*
 * List rules of the institution screens (read only, feature 18): a preview of the API validator `InstitutionQueryDTOValidator` (ParishAcutis) and of the sort
 * whitelist of `ParishAcutis.usp_Institution_Get` (script 735). The server stays authoritative: it answers 400 for a filter out of range and sorts by name for any
 * other sort key.
 */

/** The sort keys script 678 whitelists (the column ids of the list); the head and the staff count are not sortable. */
export const INSTITUTION_SORT_KEYS = Object.freeze(['diocese', 'name', 'code', 'type', 'owner', 'parish', 'establishedOn', 'status'] as const)

/** A sort key the procedure accepts. */
export type InstitutionSortKey = (typeof INSTITUTION_SORT_KEYS)[number]

/** The owner kinds the API accepts: 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic (`InstitutionOwnerKind`); the API validator is authoritative. */
export const INSTITUTION_OWNER_KIND_LIMITS = Object.freeze({ min: 1, max: 4 } as const)

/** Whether the value is a sort key the procedure whitelists. */
export const isInstitutionSortKey = (value: string | undefined): value is InstitutionSortKey => INSTITUTION_SORT_KEYS.some((key) => key === value)

/** The sort key to send, or `undefined` (the default sort, by name) when the table asks for a column the procedure does not sort by. */
export const institutionSortBy = (value: string | undefined): InstitutionSortKey | undefined => (isInstitutionSortKey(value) ? value : undefined)

/** The owner kind filter to send, or `undefined` (all owners) when it is not one of the four kinds. */
export const institutionOwnerKind = (value: number | undefined): number | undefined =>
  value !== undefined && value >= INSTITUTION_OWNER_KIND_LIMITS.min && value <= INSTITUTION_OWNER_KIND_LIMITS.max ? value : undefined
