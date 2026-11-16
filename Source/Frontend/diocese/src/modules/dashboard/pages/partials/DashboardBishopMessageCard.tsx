import { MessageSquareText } from 'lucide-react'
import { Fact, Stack } from '@app/components/layout'
import { Card, EmptyState, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardBishopMessage } from '../../types/Dashboard.types'

export interface DashboardBishopMessageCardProps {
  message: DashboardBishopMessage | null
}

/** The diocese's current Bishop's Message. It is plain text and is shown as text with its line breaks kept, never as HTML. */
export function DashboardBishopMessageCard({ message }: DashboardBishopMessageCardProps) {
  //#region Render
  return (
    <Card title="Bishop's Message">
      {message === null ? (
        <EmptyState icon={<Icon as={MessageSquareText} size="lg" />} title="No Bishop Message" />
      ) : (
        <Stack gap={3}>
          <Fact id="txtDashboardBishopMessage" label="Message" value={message.message} multiline />
          <Fact id="txtDashboardBishopMessageDate" label="Posted On" value={formatDate(message.postedOn)} />
        </Stack>
      )}
    </Card>
  )
  //#endregion
}
