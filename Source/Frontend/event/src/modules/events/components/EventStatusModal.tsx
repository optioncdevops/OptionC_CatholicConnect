import { useMemo, useState } from 'react'
import { Flag } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { useUpdateEventStatus } from '../hooks/useEvents'
import type { EventStatusOption } from '../types/Event.types'
import { EVENT_STATUS_KEYS, statusIdOfName, statusMoveLabel, statusMovesOf } from '../utils/eventUtils'

export interface EventStatusModalProps {
  /** The event whose status is changed (a row of the list), or null while the dialog is closed. */
  event: { id: number; name: string; statusName: string } | null
  /** The statuses of the parish (`Event/GetEventOptions`). */
  statuses: EventStatusOption[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/**
 * The status dialog of the event list: the current status of the picked event and the manual moves it offers (Complete, Cancel Event, parish statuses, Reopen), the same rules as the status
 * menu of the view page (`statusMovesOf`). A move asks for confirmation first; the API enforces the rules. Shown to a writer only.
 */
export function EventStatusModal({ event, statuses, pageTitle, onClose }: EventStatusModalProps) {
  //#region Hooks
  const update = useUpdateEventStatus()
  //#endregion

  //#region States
  const [pending, setPending] = useState<EventStatusOption | null>(null)
  //#endregion

  //#region Functions
  const currentId = event ? statusIdOfName(statuses, event.statusName) : undefined
  const moves = useMemo(() => statusMovesOf(statuses, currentId), [statuses, currentId])
  //#endregion

  //#region Handlers
  const confirm = () => {
    if (!event || !pending) return
    update.mutate({ id: event.id, statusId: pending.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setPending(null); onClose() },
      onError: (e) => { notify.failure(pageTitle, e); setPending(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <>
      <Modal id="dlgEventStatusList" open={event !== null && pending === null} onClose={onClose} title="Change Status" description={event?.name} size="sm" footer={<Button id="btnCancelEventStatusList" variant="outline" onClick={onClose}>Cancel</Button>}>
        <Stack gap={3}>
          <Row gap={2} wrap>
            <Text id="txtEventListCurrentStatusLabel" tone="muted">Current Status:</Text>
            <Badge tone="primary" dot>{event?.statusName ?? ''}</Badge>
          </Row>
          <Show when={moves.length === 0}>
            <Text id="txtEventNoStatusMoves" tone="muted">No Status Change Is Available.</Text>
          </Show>
          <Row gap={2} wrap>
            {moves.map((status) => (
              <Button
                key={status.id}
                id={`btnEventListStatus${String(status.id)}`}
                variant={status.systemKey === EVENT_STATUS_KEYS.cancelled ? 'danger' : 'outline'}
                startIcon={<Icon as={Flag} />}
                onClick={() => { setPending(status) }}
              >
                {statusMoveLabel(status)}
              </Button>
            ))}
          </Row>
        </Stack>
      </Modal>
      <ConfirmDialog
        id="dlgEventStatusListConfirm"
        open={event !== null && pending !== null}
        title="Change Status"
        message={`Move this event to ${pending?.name ?? ''}?`}
        confirmLabel="Change Status"
        loading={update.isPending}
        onConfirm={confirm}
        onCancel={() => { setPending(null) }}
      />
    </>
  )
  //#endregion
}
