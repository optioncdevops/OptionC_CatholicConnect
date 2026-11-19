import { useState } from 'react'
import { Row, Show, Text } from '@app/components/layout'
import { notify } from '@app/components/feedback'
import { Flag } from 'lucide-react'
import { Button, ConfirmDialog, PrimaryCard, Icon } from '@app/components/ui'
import { useUpdateEventStatus } from '../hooks/useEvents'
import type { EventLookup } from '../types/Event.types'

export interface EventStatusCardProps {
  eventId: number
  currentStatusId: number
  /** The statuses of the parish (`Event/GetEventOptions`). */
  statuses: EventLookup[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The Status card of an event: one button per status of the parish, the current one filled. A click moves the event to that status; the API
 * enforces the rules (an event cannot be completed before it starts, and a Completed event is reopened only here). Shown to a writer only.
 */
export function EventStatusCard({ eventId, currentStatusId, statuses, pageTitle }: EventStatusCardProps) {
  //#region Hooks
  const update = useUpdateEventStatus()
  //#endregion

  //#region States
  const [pending, setPending] = useState<EventLookup | null>(null)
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
    <PrimaryCard title="Status" description="Move the event to another status. A completed event is locked until it is moved to another status.">
      <Row gap={2} wrap>
        <Show when={statuses.length === 0}>
          <Text id="txtNoStatuses" tone="muted">No Statuses Yet.</Text>
        </Show>
        {statuses.map((status) => (
          <Button
            key={status.id}
            id={`btnEventStatus${String(status.id)}`}
            variant={status.id === currentStatusId ? 'primary' : 'outline'}
            startIcon={<Icon as={Flag} />}
            loading={update.isPending && update.variables.statusId === status.id}
            disabled={update.isPending || status.id === currentStatusId}
            onClick={() => { setPending(status) }}
          >
            {status.name}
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
