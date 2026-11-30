import { useMemo, useState } from 'react'
import { Check, Flag, RefreshCw, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { useUpdateEventStatus } from '../hooks/useEvents'
import type { EventStatusOption } from '../types/Event.types'
import { eventHasEnded, statusIdOfName, statusMoveLabel, statusMovesOf } from '../utils/eventUtils'

export interface EventStatusModalProps {
  /** The event whose status is changed (a row of the list), or null while the dialog is closed. */
  event: { id: number; name: string; statusName: string; endDate?: string; endTime?: string } | null
  /** The statuses of the parish (`Event/GetEventOptions`). */
  statuses: EventStatusOption[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/**
 * The status dialog of the event list: the current status of the picked event, marked as current, and the manual moves it offers (Complete, Cancel Event, Ongoing, Reopen, parish statuses),
 * the same rules as the status menu of the view page (`statusMovesOf`). One choice is picked and Update saves it; the API enforces the rules and its message comes back as a toast.
 * Shown to a writer only.
 */
export function EventStatusModal({ event, statuses, pageTitle, onClose }: EventStatusModalProps) {
  //#region Hooks
  const update = useUpdateEventStatus()
  //#endregion

  //#region States
  const [picked, setPicked] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const currentId = event ? statusIdOfName(statuses, event.statusName) : undefined
  const ended = event?.endDate !== undefined && event.endTime !== undefined && eventHasEnded({ endDate: event.endDate, endTime: event.endTime })
  const moves = useMemo(() => statusMovesOf(statuses, currentId, ended), [statuses, currentId, ended])
  const current = String(currentId ?? 0)
  const chosen = picked ?? current
  const options = [
    { value: current, label: `${event?.statusName ?? ''} (Current)`},
    ...moves.map((status) => ({ value: String(status.id), label: statusMoveLabel(status)})),
  ]
  const close = () => { setPicked(null); onClose() }
  //#endregion

  //#region Handlers
  const save = () => {
    if (!event || chosen === current) return
    update.mutate({ id: event.id, statusId: Number(chosen) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); close() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgEventStatusList"
      open={event !== null}
      onClose={close}
      title="Change Status"
      icon={<Icon as={RefreshCw} />}
      size="sm"
    >
      <Stack gap={3}>
        <Show when={moves.length === 0}>
          <Text id="txtEventNoStatusMoves" tone="muted">No Status Change Is Available.</Text>
        </Show>
        <Stack gap={2}>
          {options.map((option) => (
            <Button
              key={option.value}
              id={`btnEventListStatus${option.value}`}
              variant={option.value === chosen ? 'success' : 'outline'}
              size="lg"
              fullWidth
              startIcon={option.value === chosen ? <Icon as={Check} /> : <Icon as={Flag} />}
              onClick={() => { setPicked(option.value) }}
            >
              {option.label}
            </Button>
          ))}
        </Stack>
        <Row gap={2} justify="center">
          <Button id="btnCancelEventStatusList" variant="outline" startIcon={<Icon as={X} />} onClick={close}>Cancel</Button>
          <Button id="btnUpdateEventStatusList" startIcon={<Icon as={Check} />} loading={update.isPending} disabled={moves.length === 0 || chosen === current} onClick={save}>Update</Button>
        </Row>
      </Stack>
    </Modal>
  )
  //#endregion
}
