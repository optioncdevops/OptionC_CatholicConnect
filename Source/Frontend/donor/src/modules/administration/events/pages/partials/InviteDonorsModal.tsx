import { Stack, Text } from '@app/components/layout'
import { Modal } from '@app/components/ui'
import { ShareEmailForm } from '../../components/ShareEmailForm'
import type { EventSummary } from '../../types/Event.types'

interface InviteDonorsModalProps {
  /** The event of the row, or null while the dialog is closed. */
  event: EventSummary | null
  pageTitle: string
  onClose: () => void
}

/**
 * Invite Donors (legacy `event-share`, a prototype whose Invite did nothing): an Admin action of an event row. The addresses get a share link of
 * the event with the Admin as the sharer; opening it joins the organisation. Mail is off, so the API's message says no e-mail was sent.
 */
export function InviteDonorsModal({ event, pageTitle, onClose }: InviteDonorsModalProps) {
  //#region Render
  return (
    <Modal id="dlgInviteDonors" open={event !== null} onClose={onClose} title="Invite Donors" size="md">
      {event && (
        <Stack gap={4}>
          <Text id="txtInviteEventName" weight="semibold">{event.eventName}</Text>
          <ShareEmailForm eventId={event.eventId} pageTitle={pageTitle} idPart="Invite" onClose={onClose} />
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
