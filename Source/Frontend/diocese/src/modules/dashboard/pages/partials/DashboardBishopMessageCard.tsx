import { MessageSquareText, Quote } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, EmptyState, Icon, RichTextView, TextLink } from '@app/components/ui'
import { Panel } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardBishopMessage } from '../../types/Dashboard.types'

export interface DashboardBishopMessageCardProps {
  message: DashboardBishopMessage | null
  /** The role may write the message (shows Post Message when there is none). */
  canPost: boolean
}

/** Bishop's Message on a warm panel: the whole current message (formatted text the API has reduced to its allow-list of tags) with its date and a link to the page; with none, an empty state centred in the panel and, for a writer, Post Message. */
export function DashboardBishopMessageCard({ message, canPost }: DashboardBishopMessageCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  return (
    <Panel id="pnlDashboardBishopMessage" tone="accent" centered={message === null} footer={message === null ? undefined : <Row gap={3} justify="between" wrap><Text tone="muted">{`Posted On ${formatDate(message.postedOn)}`}</Text><TextLink id="lnkDashboardBishopMessage" to="/bishop-message">Read Full Message</TextLink></Row>} title="Bishop's Message" icon={<Icon as={MessageSquareText} size="md" />}>
      {message === null ? (
        <EmptyState compact icon={<Icon as={MessageSquareText} size="lg" />} title="No Bishop's Message" description="The bishop has not posted a message yet." action={canPost ? <Button id="btnPostBishopMessage" variant="primary" onClick={() => { void navigate('/bishop-message') }}>Post Message</Button> : undefined} />
      ) : (
        <Stack gap={3}>
          <Icon as={Quote} size="lg" />
          <RichTextView id="txtDashboardBishopMessage" value={message.message} />
        </Stack>
      )}
    </Panel>
  )
  //#endregion
}
