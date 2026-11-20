import { useMemo, useState } from 'react'
import { Row, Show, Text } from '@app/components/layout'
import { notify } from '@app/components/feedback'
import { Flag } from 'lucide-react'
import { Badge, Button, ConfirmDialog, PrimaryCard, Icon } from '@app/components/ui'
import { useUpdateEventStatus } from '../hooks/useEvents'
import type { EventStatusOption } from '../types/Event.types'
import { EVENT_STATUS_KEYS, orderStatuses } from '../utils/eventUtils'

export interface EventStatusCardProps {
  eventId: number
  currentStatusId: number
  /** The status as the lists show it: Planned, Ongoing or Completed by the dates, or the manual status. */
  currentStatusName: string
  /** The statuses of the parish (`Event/GetEventOptions`). */
  statuses: EventStatusOption[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The Status card of an event: the current status as a badge, then the manual moves. Planned, Ongoing and Completed follow the dates of the event on their own, so the card offers only what a person decides: Complete
 * (it locks the event), Cancel (danger style), any status the parish added, and Reopen (back to Planned) for an event that is Completed or Cancelled. The API enforces the rules (an event cannot be completed before it
 * starts, and a Completed event is reopened only here). Shown to a writer only.
 */
export function EventStatusCard({ eventId, currentStatusId, currentStatusName, statuses, pageTitle }: EventStatusCardProps) {
  //#region Hooks
  const update = useUpdateEventStatus()
  //#endregion

  //#region Functions
  const ordered = useMemo(() => orderStatuses(statuses), [statuses])
  const stored = ordered.find((status) => status.id === currentStatusId)
  const isAutomatic = stored?.systemKey === EVENT_STATUS_KEYS.planned || stored?.systemKey === EVENT_STATUS_KEYS.ongoing
  const isCancelled = (status: EventStatusOption) => status.systemKey === EVENT_STATUS_KEYS.cancelled
  // Ongoing never is a choice; Planned is only the way back (Reopen) from Completed or Cancelled.
  const moves = ordered.filter((status) => status.id !== currentStatusId && status.systemKey !== EVENT_STATUS_KEYS.ongoing && (status.systemKey !== EVENT_STATUS_KEYS.planned || !isAutomatic))
  const label = (status: EventStatusOption) => (status.systemKey === EVENT_STATUS_KEYS.planned ? 'Reopen' : status.systemKey === EVENT_STATUS_KEYS.completed ? 'Complete' : isCancelled(status) ? 'Cancel Event' : status.name)
  //#endregion

  //#region States
  const [pending, setPending] = useState<EventStatusOption | null>(null)
  //#endregion

  //#region Handlers
  const confirm = () => {
    if (!pending) return
    update.mutate({ id: eventId, statusId: pending.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setPending(null) },
      onError: (e) => { notify.failure(pageTitle, e); setPending(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Status" description="The status follows the dates: Planned before the start, Ongoing while it runs, Completed after the end. Complete locks a finished event; Cancel and Reopen are your decision.">
      <Row gap={2} wrap>
        <Text id="txtEventCurrentStatusLabel" tone="muted">Current Status:</Text>
        <Badge tone="primary" dot>{currentStatusName === '' ? (stored?.name ?? 'Unknown') : currentStatusName}</Badge>
      </Row>
      <Row gap={2} wrap>
        <Show when={statuses.length === 0}>
          <Text id="txtNoStatuses" tone="muted">No Statuses Yet.</Text>
        </Show>
        {moves.map((status) => (
          <Button
            key={status.id}
            id={`btnEventStatus${String(status.id)}`}
            variant={isCancelled(status) ? 'danger' : 'outline'}
            startIcon={<Icon as={Flag} />}
            loading={update.isPending && update.variables.statusId === status.id}
            disabled={update.isPending}
            onClick={() => { setPending(status) }}
          >
            {label(status)}
          </Button>
        ))}
      </Row>
      <ConfirmDialog
        id="dlgEventStatus"
        open={pending !== null}
        title="Change Status"
        message={`Move this event to ${pending?.name ?? ''}?`}
        confirmLabel="Change Status"
        loading={update.isPending}
        onConfirm={confirm}
        onCancel={() => { setPending(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
