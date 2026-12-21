import { Quote } from '@app/components/icons/fontAwesome'
import { Divider, Row, Show, Stack, Text } from '@app/components/layout'
import { Avatar, EmptyState, Icon, RichTextView } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'

interface PastorLetterProps {
  /** The message as rich text (sanitised by the API before it was stored); blank shows the empty state. */
  message: string
  /** When the message was last saved; null when none was. */
  changedAt: string | null | undefined
  /** The parish name from the session, shown under the signature. */
  parishName: string | null | undefined
  /** The line shown when there is no text yet. */
  emptyDescription: string
}

/**
 * The message as a letter: the text first, then a signature line (the parish priest, the parish and when it was last changed) under a hairline. The reader view and the
 * live preview beside the editor draw the same letter, so the writer sees what members will read.
 */
export function PastorLetter({ message, changedAt, parishName, emptyDescription }: PastorLetterProps) {
  //#region Render
  if (message.trim() === '') {
    return <EmptyState icon={<Icon as={Quote} size="lg" />} title="No Message Yet" description={emptyDescription} />
  }
  const details = [parishName ?? '', changedAt ? `Last changed ${formatDateTime(changedAt)}` : ''].filter((part) => part !== '').join(' · ')
  return (
    <Stack gap={4}>
      <RichTextView id="txtPastorMessageBody" value={message} />
      <Divider />
      <Row gap={3} align="center">
        <Avatar name="Parish Priest" size="md" />
        <Stack gap={0}>
          <Text id="txtPastorMessageSignature" weight="semibold">Parish Priest</Text>
          <Show when={details !== ''}>
            <Text id="txtPastorMessageDetails" size="sm" tone="muted">{details}</Text>
          </Show>
        </Stack>
      </Row>
    </Stack>
  )
  //#endregion
}
