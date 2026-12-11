import { Badge } from '@app/components/ui'
import type { AIKnowledgeStatus } from '../types/AIKnowledge.types'
import { AI_KNOWLEDGE_STATUS_TONES, aiKnowledgeStatusLabel } from '../utils/aiKnowledgeUtils'

export interface AIKnowledgeStatusBadgeProps {
  status: AIKnowledgeStatus
}

/** The status of a knowledge version as a badge: Draft, Published (green), Archived or Discarded. */
export function AIKnowledgeStatusBadge({ status }: AIKnowledgeStatusBadgeProps) {
  //#region Render
  return <Badge tone={AI_KNOWLEDGE_STATUS_TONES[status]} dot>{aiKnowledgeStatusLabel(status)}</Badge>
  //#endregion
}
