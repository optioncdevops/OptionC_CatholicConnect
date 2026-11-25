import { Row, Show } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { circularStatusName, circularStatusTone, isWithdrawnCircular } from '../utils/circularUtils'

export interface CircularStatusBadgesProps {
  status: number
  isSuperseded: boolean
  /** The Draft / Published badge is shown too (a reader who cannot edit the circular sees only Withdrawn and Superseded). */
  showStatus: boolean
}

/** The state of a circular in the list and on the view: its status (a Withdrawn circular always shows it) and "Superseded" when a later circular replaces it. */
export function CircularStatusBadges({ status, isSuperseded, showStatus }: CircularStatusBadgesProps) {
  //#region Render
  return (
    <Row gap={2} wrap>
      <Show when={showStatus || isWithdrawnCircular(status)}>
        <Badge tone={circularStatusTone(status)} dot>{circularStatusName(status)}</Badge>
      </Show>
      <Show when={isSuperseded}><Badge tone="neutral">Superseded</Badge></Show>
    </Row>
  )
  //#endregion
}
