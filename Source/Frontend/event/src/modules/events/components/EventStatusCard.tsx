import { Row, Show, Text } from '@app/components/layout'
import { notify } from '@app/components/feedback'
import { Flag } from 'lucide-react'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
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

  //#region Handlers
  const change = (statusId: number) => {
    update.mutate({ id: eventId, statusId }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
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
            onClick={() => { change(status.id) }}
          >
            {status.name}
          </Button>
        ))}
      </Row>
    </PrimaryCard>
  )
  //#endregion
}
