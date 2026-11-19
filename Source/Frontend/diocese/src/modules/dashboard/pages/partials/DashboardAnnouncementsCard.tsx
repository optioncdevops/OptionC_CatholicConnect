import { Megaphone } from 'lucide-react'
import { Stack, Text } from '@app/components/layout'
import { PrimaryCard, EmptyState, Icon } from '@app/components/ui'
import type { DashboardAnnouncement } from '../../types/Dashboard.types'
import { announcementPeriod } from '../../utils/dashboardUtils'

export interface DashboardAnnouncementsCardProps {
  announcements: DashboardAnnouncement[]
}

/** The latest announcements the signed-in user may see, newest first. The texts are plain text and are shown as text with their line breaks kept, never as HTML. */
export function DashboardAnnouncementsCard({ announcements }: DashboardAnnouncementsCardProps) {
  //#region Render
  return (
    <PrimaryCard title="Latest Announcements">
      {announcements.length === 0 ? (
        <EmptyState compact icon={<Icon as={Megaphone} size="lg" />} title="No Announcements" description="There is no announcement for you right now." />
      ) : (
        <Stack gap={5}>
          {announcements.map((announcement) => (
            <Stack key={announcement.id} gap={1}>
              <Text id={`txtDashboardAnnouncementTitle${String(announcement.id)}`} weight="semibold">{announcement.title}</Text>
              <Text id={`txtDashboardAnnouncement${String(announcement.id)}`}>{announcement.content}</Text>
              <Text tone="muted">{announcementPeriod(announcement)}, Posted To {announcement.postTo}</Text>
            </Stack>
          ))}
        </Stack>
      )}
    </PrimaryCard>
  )
  //#endregion
}
