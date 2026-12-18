import { Megaphone, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Badge, Button, EmptyState, Icon } from '@app/components/ui'
import { Card, CardActions, CardCell, DateList } from '@app/components/workspace'
import { ANNOUNCEMENT_PATHS } from '@modules/communication/announcements/utils/announcementUtils'
import type { DashboardDateRow } from '../../types/Dashboard.types'

export interface DashboardAnnouncementsProps {
  rows: DashboardDateRow[]
  /** The role may write announcements (shows Create Announcement). */
  canCreate: boolean
}

/** Latest Announcements: the announcements the user may see with their period and audience, and Create Announcement for a writer. */
export function DashboardAnnouncements({ rows, canCreate }: DashboardAnnouncementsProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const create = canCreate ? <Button id="btnCreateAnnouncement" variant="outline" startIcon={<Icon as={Plus} size="sm" />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.add) }}>Create Announcement</Button> : null
  return (
    <CardCell span="4" stretch>
      <Card id="crdDashboardAnnouncements" scrollable title="Latest announcements" icon={<Icon as={Megaphone} size="md" />} actions={<Badge tone="neutral">{String(rows.length)}</Badge>} footer={create ? <CardActions secondary={create} /> : undefined}>
        {rows.length === 0 ? <EmptyState compact icon={<Icon as={Megaphone} size="md" />} title="No announcements at this time." /> : <DateList items={rows} />}
      </Card>
    </CardCell>
  )
  //#endregion
}