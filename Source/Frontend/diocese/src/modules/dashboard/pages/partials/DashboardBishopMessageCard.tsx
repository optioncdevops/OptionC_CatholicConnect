import { History, MessageSquareText, Pencil, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Button, Icon } from '@app/components/ui'
import { Card, CardActions, CardCell, CardLink, EditorialQuote, EditorialText } from '@app/components/workspace'
import { richTextToPlain } from '@app/utilities/richText'
import { isoDateInZone } from '@app/utilities/timeZone'
import type { DashboardBishopMessage } from '../../types/Dashboard.types'
import { formatPostedDate } from '../../utils/dashboardUtils'

export interface DashboardBishopMessageCardProps {
  message: DashboardBishopMessage | null
  /** The role may write the message (shows Post Message when there is none and Edit Message when there is one). */
  canPost: boolean
  /** The time zone of the diocese, or null/undefined while none is known (the posted date then follows the browser). */
  timeZoneId?: string | null
}

/** The longest excerpt shown on the dashboard; the whole message is one click away. */
const EXCERPT_LENGTH = 320

/** The message page: the whole message, its history and the editor live there. */
const BISHOP_MESSAGE_PATH = '/bishop-message'

/**
 * Bishop's message as an editorial card: a neutral message icon, the posted date as "Nov 24, 2026" (the day in the diocese time zone), a short excerpt
 * in the app font on a soft neutral inset with a small quotation mark, and an action row in which Read Full Message is the main action, History a quiet secondary button and, for a role
 * that may write, Edit a compact secondary button (their accessible names are Message History and Edit Message). The excerpt is plain text taken from the saved message, so no markup is drawn here. The card is only as tall as its text. With no message it says
 * so and, for a writer, offers Post Message.
 */
export function DashboardBishopMessageCard({ message, canPost, timeZoneId }: DashboardBishopMessageCardProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const plain = message === null ? '' : richTextToPlain(message.message)
  const cut = plain.slice(0, EXCERPT_LENGTH)
  const excerpt = plain.length > EXCERPT_LENGTH ? `${cut.slice(0, cut.lastIndexOf(' ') > 0 ? cut.lastIndexOf(' ') : cut.length).trimEnd()}...` : plain
  return (
    <CardCell span="5" stretch>
      <Card
        id="crdDashboardBishopMessage"
        title="Bishop's message"
        icon={<Icon as={MessageSquareText} size="md" />}
        description={message === null ? undefined : `Posted ${formatPostedDate(isoDateInZone(message.postedOn, timeZoneId))}`}
        footer={message === null ? (canPost ? (
          // Nothing to read yet: Post Message sits at the bottom right, in the same footer row the message actions use.
          <CardActions
            secondary={<Button id="btnPostBishopMessage" variant="primary" startIcon={<Icon as={Plus} size="sm" />} onClick={() => { void navigate(BISHOP_MESSAGE_PATH) }}>Post Message</Button>}
          />
        ) : undefined) : (
          <CardActions
            primary={<CardLink id="lnkDashboardBishopMessage" to={BISHOP_MESSAGE_PATH} arrow primary>Read Full Message</CardLink>}
            secondary={(
              <>
                <Button id="btnDashboardBishopMessageHistory" variant="ghost" startIcon={<Icon as={History} size="sm" />} aria-label="Message History" onClick={() => { void navigate(BISHOP_MESSAGE_PATH) }}>History</Button>
                {canPost ? <Button id="btnDashboardBishopMessageEdit" variant="outline" startIcon={<Icon as={Pencil} size="sm" />} aria-label="Edit Message" onClick={() => { void navigate(BISHOP_MESSAGE_PATH) }}>Edit</Button> : null}
              </>
            )}
          />
        )}
      >
        {message === null ? (
          <EditorialText>The bishop has not posted a message yet.</EditorialText>
        ) : (
          <EditorialQuote id="txtDashboardBishopMessage">{excerpt}</EditorialQuote>
        )}
      </Card>
    </CardCell>
  )
  //#endregion
}