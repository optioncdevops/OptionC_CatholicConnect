import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import type { AuditAction, AuditEntry, AuditFilters } from '../types/AuditLog.types'

export const ACTION_OPTIONS: FieldOption[] = (['Create', 'Edit', 'Release', 'Sensitive View', 'Refused Request', 'Sign In'] satisfies AuditAction[]).map((action) => ({ value: action, label: action }))

export const ACTION_TONE: Record<AuditAction, BadgeTone> = {
  Create: 'success', Edit: 'info', Release: 'primary', 'Sensitive View': 'gold', 'Refused Request': 'danger', 'Sign In': 'neutral',
}

export const EMPTY_AUDIT_FILTERS: AuditFilters = { from: '', to: '', user: null, action: null }

/** The users who appear in the log, for the User filter. */
export const userOptions = (rows: readonly AuditEntry[]): FieldOption[] =>
  [...new Set(rows.map((row) => row.user))].sort().map((user) => ({ value: user, label: user }))

/** The rows inside the date range, of the user and of the kind of action chosen. */
export const filterAudit = (rows: readonly AuditEntry[], filters: AuditFilters): AuditEntry[] =>
  rows.filter((row) => {
    const day = isoDatePart(row.at)
    return (!filters.from || day >= filters.from) && (!filters.to || day <= filters.to) && (!filters.user || row.user === filters.user) && (!filters.action || row.action === filters.action)
  })
