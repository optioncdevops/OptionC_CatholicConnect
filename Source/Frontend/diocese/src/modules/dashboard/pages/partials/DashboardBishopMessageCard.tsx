import { MessageSquareText } from 'lucide-react'
import { Fact, Stack, Text } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon, RichTextView } from '@app/components/ui'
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
        <EmptyState icon={<Icon as={MessageSquareText} size="lg" />} title="No Bishop Message" />
      ) : (
        <Stack gap={3}>
          <Stack gap={1}>
            <Text tone="muted">Message</Text>
            <RichTextView id="txtDashboardBishopMessage" value={message.message} />
          </Stack>
          <Fact id="txtDashboardBishopMessageDate" label="Posted On" value={formatDate(message.postedOn)} />
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
