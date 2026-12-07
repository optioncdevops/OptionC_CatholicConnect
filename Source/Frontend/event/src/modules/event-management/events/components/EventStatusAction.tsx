import { useMemo, useState } from 'react'
import { Flag } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Text } from '@app/components/layout'
import { Badge, ConfirmDialog, Icon, IconButton, MenuDropdown, type MenuItemDef } from '@app/components/ui'
import { useUpdateEventStatus } from '../hooks/useEvents'
import type { EventStatusOption } from '../types/Event.types'
import { EVENT_STATUS_KEYS, statusIdOfName, statusMoveLabel, statusMovesOf } from '../utils/eventUtils'

export interface EventStatusActionProps {
  eventId: number
  currentStatusId: number
  /** The status as the lists show it: Planned, Ongoing or Completed by the dates, or the manual status. */
  currentStatusName: string
  /** True when the end of the event has passed: Reopen is not offered, the dates keep the event Completed. */
  ended?: boolean
  /** The statuses of the parish (`Event/GetEventOptions`). */
  statuses: EventStatusOption[]
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The status action of an event, an icon button in the actions of the view page: its menu shows the current status and the manual moves. Planned, Ongoing and Completed follow the dates of the event on their own, so the menu
 * offers only what a person decides: Complete (it locks the event), Cancel Event (danger), any status the parish added, and Reopen (back to Planned) for an event that is Completed or Cancelled. Every move asks first.
 * The API enforces the rules (an event cannot be completed before it starts, and a Completed event is reopened only here). Nothing is drawn when there is no move to offer. Shown to a writer only.
 */
export function EventStatusAction({ eventId, currentStatusId, currentStatusName, ended = false, statuses, pageTitle }: EventStatusActionProps) {
  //#region Hooks
  const update = useUpdateEventStatus()
  //#endregion

  //#region States
  const [pending, setPending] = useState<EventStatusOption | null>(null)
  //#endregion

  //#region Functions
  const effectiveStatusId = statusIdOfName(statuses, currentStatusName) ?? currentStatusId
  const moves = useMemo(() => statusMovesOf(statuses, effectiveStatusId, ended), [statuses, effectiveStatusId, ended])
  const stored = statuses.find((status) => status.id === currentStatusId)
  const items: MenuItemDef[] = moves.map((status) => ({ key: String(status.id), id: `menuItemEventStatus${String(status.id)}`, label: statusMoveLabel(status), icon: <Icon as={Flag} />, tone: status.systemKey === EVENT_STATUS_KEYS.cancelled ? 'danger' : 'neutral', disabled: update.isPending, onSelect: () => { setPending(status) } }))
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
  if (items.length === 0) return null
  return (
    <>
      <MenuDropdown
        id="menuEventStatus"
        items={items}
        header={
          <Row gap={2}>
            <Text id="txtEventCurrentStatusLabel" tone="muted">Current Status:</Text>
            <Badge tone="primary" dot>{currentStatusName === '' ? (stored?.name ?? 'Unknown') : currentStatusName}</Badge>
          </Row>
        }
        render={(props) => <IconButton id="ibtnEventStatus" label="Change Status" tone="primary" icon={<Icon as={Flag} />} {...props} />}
      />
      <ConfirmDialog
        id="dlgEventStatus"
        open={pending !== null}
        title="Change Status"
        message="Are you sure to move this Event to the status below?"
        recordName={pending?.name}
        confirmLabel="Change Status"
        loading={update.isPending}
        onConfirm={confirm}
        onCancel={() => { setPending(null) }}
      />
    </>
  )
  //#endregion
}
