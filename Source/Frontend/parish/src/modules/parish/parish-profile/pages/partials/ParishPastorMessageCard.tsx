import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Pencil, Quote } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, Button, EmptyState, Icon, Modal, PrimaryCard, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import type { ParishPastorMessage } from '../../types/ParishProfile.types'
import { pastorMessagePreview } from '../../utils/parishProfileUtils'
import { PARISH_PASTOR_MESSAGE_PREVIEW_LENGTH } from '../../validators/ParishProfile.validator'
import { CardHeading } from './CardHeading'

/** The route of the Pastor Message page (feature 91), where the message is written. */
const PASTOR_MESSAGE_PATH = '/pastor-message'

interface ParishPastorMessageCardProps {
  /** The pastor message from `GetParishProfile` (script 868); null or absent when none is saved. */
  message: ParishPastorMessage | null | undefined
  /** The parish priest's name from the profile; null when the parish has none. */
  pastorName: string | null
}

/**
 * The Message From The Pastor card of the Parish page, for every reader of the page (the message comes with `GetParishProfile`, script 868): the parish priest's
 * name, the date the message was last saved, and the message as rich text (sanitised by the API before it was stored): whole when it fits, else its start as
 * plain text and Read More for the whole message in a dialog. A writer of the Pastor Message page gets an
 * Edit Message button; when no message is saved the card shows only to that writer, with an empty line, and is hidden from everyone else.
 */
export function ParishPastorMessageCard({ message, pastorName }: ParishPastorMessageCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PASTOR_MESSAGE_PATH)
  //#endregion

  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Handlers
  const openPastorMessage = () => { void navigate(PASTOR_MESSAGE_PATH) }
  //#endregion

  //#region Render
  const text = message?.message ?? ''
  const hasMessage = text.trim() !== ''
  if (!hasMessage && !access.canWrite) return null

  const { preview, hasMore } = pastorMessagePreview(text, PARISH_PASTOR_MESSAGE_PREVIEW_LENGTH)
  const changed = message?.changedAt ? formatDate(message.changedAt) : ''
  const author = pastorName ? `${pastorName}, Parish Priest` : 'Parish Priest'

  return (
    <PrimaryCard
      id="cardParishPastorMessage"
      title={<CardHeading icon={Quote}>Message From The Pastor</CardHeading>}
      actions={access.canWrite ? <Button id="btnEditPastorMessage" size="sm" variant="outline" startIcon={<Icon as={Pencil} />} onClick={openPastorMessage}>Edit Message</Button> : undefined}
    >
      {hasMessage ? (
        <Row gap={3} align="start">
          <Avatar name={pastorName ?? 'Parish Priest'} size="md" />
          <Stack gap={1}>
            <Text id="txtParishPastorMessageAuthor" weight="semibold">{author}</Text>
            {hasMore
              ? <Text id="txtParishPastorMessagePreview">{preview}</Text>
              : <RichTextView id="txtParishPastorMessage" value={text} />}
            <Row gap={3} wrap>
              <Show when={hasMore}>
                <Button id="btnParishPastorMessageReadMore" variant="secondary" size="xs" onClick={() => { setOpen(true) }}>Read More</Button>
              </Show>
              <Show when={changed !== ''}>
                <Text id="txtParishPastorMessageDate" tone="subtle" size="xs">{`Updated ${changed}`}</Text>
              </Show>
            </Row>
          </Stack>
        </Row>
      ) : (
        <EmptyState compact title="No Message From The Pastor Yet." icon={<Icon as={Quote} size="md" />} />
      )}
      <Modal
        id="dlgParishPastorMessage"
        open={open}
        onClose={() => { setOpen(false) }}
        title="Message From The Pastor"
        size="lg"
        footer={<Button id="btnParishPastorMessageClose" variant="outline" onClick={() => { setOpen(false) }}>Close</Button>}
      >
        <Stack gap={3}>
          <Text weight="semibold">{author}</Text>
          <RichTextView id="txtParishPastorMessageFull" value={text} />
        </Stack>
      </Modal>
    </PrimaryCard>
  )
  //#endregion
}
