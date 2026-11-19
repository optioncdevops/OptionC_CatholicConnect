import { MessageSquareText } from 'lucide-react'
import { Fact, Stack } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon, RichTextView, TextLink } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardBishopMessage } from '../../types/Dashboard.types'

export interface DashboardBishopMessageCardProps {
  message: DashboardBishopMessage | null
}

/** The diocese's current Bishop's Message. It is formatted text the API has reduced to its allow-list of tags (a message saved as plain text keeps its line breaks). */
export function DashboardBishopMessageCard({ message }: DashboardBishopMessageCardProps) {
  //#region Render
  return (
    <PrimaryCard title="Bishop's Message">
      {message === null ? (
        <EmptyState compact icon={<Icon as={MessageSquareText} size="lg" />} title="No Bishop's Message" description="The bishop has not posted a message yet." />
      ) : (
        <Stack gap={3}>
          <RichTextView id="txtDashboardBishopMessage" value={message.message} />
          <Fact id="txtDashboardBishopMessageDate" label="Posted On" value={formatDate(message.postedOn)} />
          <TextLink id="lnkDashboardBishopMessage" to="/bishop-message">Read Full Message</TextLink>
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
