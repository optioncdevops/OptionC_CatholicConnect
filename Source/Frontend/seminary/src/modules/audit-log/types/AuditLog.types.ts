export type { AuditAction, AuditEntry } from '@prototype'

/** The filters of the Audit Log: the date range (`yyyy-MM-dd`), the user and the kind of action. */
export interface AuditFilters {
  from: string
  to: string
  user: string | null
  action: string | null
}
