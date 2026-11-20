import { Award, Cake, HeartHandshake, Megaphone, Plus, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { Columns, Panel } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { ANNOUNCEMENT_PATHS } from '@modules/announcements/utils/announcementUtils'
import type { Dashboard } from '../../types/Dashboard.types'
import { announcementPeriod, birthdayDetail, jubileeBadge, jubileeDetail } from '../../utils/dashboardUtils'

export interface DashboardLifeProps {
  data: Dashboard
  /** The role may write announcements (shows Create Announcement when there is none). */
  canCreateAnnouncement: boolean
}

interface SectionHeadingProps {
  icon: AppIconComponent
  title: string
}

/** The icon and title of one section. */
function SectionHeading({ icon, title }: SectionHeadingProps) {
  return (
    <Row gap={2}>
      <Icon as={icon} size="md" />
      <Text weight="semibold" size="md">{title}</Text>
    </Row>
  )
}

/**
 * Diocese Life: Birthdays, Jubilees This Year and Latest Announcements as three titled sections side by side in one panel, split by thin vertical lines, each with its
 * own list and its own one-line empty message (no tabs, no boxes within boxes). A role that may not see people is told so instead of seeing an empty list.
 */
export function DashboardLife({ data, canCreateAnnouncement }: DashboardLifeProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const peopleNote = (text: string) => (data.canSeePeople ? text : 'Your role does not include people records.')
  return (
    <Panel id="pnlDashboardLife" title="Diocese Life" icon={<Icon as={HeartHandshake} size="md" />}>
      <Columns>
        <Stack gap={3}>
          <SectionHeading icon={Cake} title="Birthdays" />
          {data.birthdays.length === 0 ? (
            <Text tone="muted">{peopleNote('No birthday falls in the next 30 days.')}</Text>
          ) : (
            data.birthdays.map((birthday) => (
              <Row key={`${birthday.name}-${birthday.nextBirthday}`} justify="between" gap={3}>
                <Stack gap={0}>
                  <Text weight="semibold">{birthday.name}</Text>
                  <Text tone="muted">{birthdayDetail(birthday)}</Text>
                </Stack>
                <Badge tone="primary">{formatDate(birthday.nextBirthday)}</Badge>
              </Row>
            ))
          )}
        </Stack>
        <Stack gap={3}>
          <SectionHeading icon={Award} title="Jubilees This Year" />
          {data.jubilees.length === 0 ? (
            <Text tone="muted">{peopleNote('No pastor reaches 25, 40 or 50 years of ordination this year.')}</Text>
          ) : (
            data.jubilees.map((jubilee) => (
              <Row key={`${jubilee.name}-${jubilee.anniversaryDate}`} justify="between" gap={3}>
                <Stack gap={0}>
                  <Text weight="semibold">{jubilee.name}</Text>
                  <Text tone="muted">{jubileeDetail(jubilee)}</Text>
                </Stack>
                <Badge tone="gold">{jubileeBadge(jubilee)}</Badge>
              </Row>
            ))
          )}
        </Stack>
        <Stack gap={3} align="start">
          <SectionHeading icon={Megaphone} title="Latest Announcements" />
          {data.announcements.length === 0 ? (
            <>
              <Text tone="muted">There is no announcement for you right now.</Text>
              {canCreateAnnouncement ? <Button id="btnCreateAnnouncement" variant="outline" startIcon={<Icon as={Plus} size="xs" />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.add) }}>Create Announcement</Button> : null}
            </>
          ) : (
            data.announcements.map((announcement) => (
              <Stack key={announcement.id} gap={1}>
                <Text id={`txtDashboardAnnouncementTitle${String(announcement.id)}`} weight="semibold">{announcement.title}</Text>
                <Text id={`txtDashboardAnnouncement${String(announcement.id)}`}>{announcement.content}</Text>
                <Text tone="muted">{`${announcementPeriod(announcement)}, Posted To ${announcement.postTo}`}</Text>
              </Stack>
            ))
          )}
        </Stack>
      </Columns>
    </Panel>
  )
  //#endregion
}
