import { Badge, type BadgeTone } from '@app/components/ui'
import type { ParishStatus } from '@app/types/parish'

const TONE: Record<ParishStatus, BadgeTone> = { Active: 'success', Pending: 'warning', Inactive: 'neutral' }

export function ParishStatusBadge({ status }: { status: ParishStatus }) {
  return <Badge tone={TONE[status]} dot>{status}</Badge>
}
