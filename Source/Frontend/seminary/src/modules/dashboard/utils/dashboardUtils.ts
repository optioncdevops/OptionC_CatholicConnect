import type { BadgeTone } from '@app/components/ui'
import type { TaskType } from '../types/Dashboard.types'

/** The colour of each kind of task on My Tasks. */
export const TASK_TONE: Record<TaskType, BadgeTone> = {
  'Draft To Write': 'neutral',
  Vote: 'info',
  Signature: 'primary',
  Approval: 'warning',
  Review: 'info',
  'Grade Entry': 'gold',
}
