import { currentSeminaryId, currentStaff, hasGroup } from '../access'
import { db } from '../db'
import type { AuditEntry } from '../model'
import { ok, refuse } from '../respond'

export const auditApi = {
  /** Every row of the seminary, newest first (read only; the Administration group only). */
  list: () => (hasGroup(currentStaff(), 'Administration')
    ? ok<AuditEntry[]>(db.audit.filter((row) => row.seminaryId === currentSeminaryId()).sort((a, b) => b.at.localeCompare(a.at)))
    : refuse(403, 'You Need The Administration Group To Read The Audit Log.')),
}
