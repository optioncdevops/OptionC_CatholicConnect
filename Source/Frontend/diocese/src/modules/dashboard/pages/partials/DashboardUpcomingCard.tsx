import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Award, Cake, Megaphone, Plus } from 'lucide-react'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, EmptyState, Icon, PrimaryCard, TabPanel, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ANNOUNCEMENT_PATHS } from '@modules/announcements/utils/announcementUtils'
import { formatDate } from '@app/utilities/dateFormat'
import type { DashboardAnnouncement, DashboardBirthday, DashboardJubilee } from '../../types/Dashboard.types'
import { announcementPeriod, birthdayDetail, jubileeBadge, jubileeDetail } from '../../utils/dashboardUtils'

export interface DashboardUpcomingCardProps {
  birthdays: DashboardBirthday[]
  jubilees: DashboardJubilee[]
  announcements: DashboardAnnouncement[]
  /** The role may see people: only then do the Birthdays and Jubilees tabs exist. */
  canSeePeople: boolean
}

type UpcomingTab = 'announcements' | 'birthdays' | 'jubilees'

/** Announcements, birthdays and ordination jubilees in one tabbed card, so three mostly empty boxes become one useful one. */
export function DashboardUpcomingCard({ birthdays, jubilees, announcements, canSeePeople }: DashboardUpcomingCardProps) {
  //#region States
  const [tab, setTab] = useState<UpcomingTab>('announcements')
  //#endregion

  //#region Hooks
  const navigate = useNavigate()
  const announcementAccess = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  //#endregion

  //#region Render
  const countBadge = (count: number, tone: 'primary' | 'gold') => (count > 0 ? <Badge tone={tone}>{count}</Badge> : undefined)
  const items = [
    { key: 'announcements' as const, id: 'tabUpcomingAnnouncements', label: 'Notices', badge: countBadge(announcements.length, 'primary') },
    ...(canSeePeople ? [
      { key: 'birthdays' as const, id: 'tabUpcomingBirthdays', label: 'Birthdays', badge: countBadge(birthdays.length, 'primary') },
      { key: 'jubilees' as const, id: 'tabUpcomingJubilees', label: 'Jubilees', badge: countBadge(jubilees.length, 'gold') },
    ] : []),
  ]
  return (
    <PrimaryCard id="cardDashboardUpcoming" title="Coming Up">
      <Stack gap={4}>
        <Tabs id="tabsUpcoming" items={items} value={tab} onChange={setTab} />
        <Show when={tab === 'announcements'}>
          <TabPanel tabsId="tabsUpcoming" tabKey="announcements" tabId="tabUpcomingAnnouncements">
            {announcements.length === 0 ? (
              <EmptyState compact icon={<Icon as={Megaphone} size="lg" />} title="No Announcements" description="There is no announcement for you right now." action={announcementAccess.canWrite ? <Button id="btnCreateAnnouncement" size="sm" variant="outline" startIcon={<Icon as={Plus} size="xs" />} onClick={() => { void navigate(ANNOUNCEMENT_PATHS.add) }}>Create Announcement</Button> : undefined} />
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
          </TabPanel>
        </Show>
        <Show when={tab === 'birthdays'}>
          <TabPanel tabsId="tabsUpcoming" tabKey="birthdays" tabId="tabUpcomingBirthdays">
            {birthdays.length === 0 ? (
              <EmptyState compact icon={<Icon as={Cake} size="lg" />} title="No Upcoming Birthdays" description="No birthday falls in the next 30 days." />
            ) : (
              <Stack gap={3}>
                {birthdays.map((birthday) => (
                  <Row key={`${birthday.name}-${birthday.nextBirthday}`} justify="between" gap={3}>
                    <Stack gap={0}>
                      <Text weight="semibold">{birthday.name}</Text>
                      <Text tone="muted">{birthdayDetail(birthday)}</Text>
                    </Stack>
                    <Badge tone="primary">{formatDate(birthday.nextBirthday)}</Badge>
                  </Row>
                ))}
              </Stack>
            )}
          </TabPanel>
        </Show>
        <Show when={tab === 'jubilees'}>
          <TabPanel tabsId="tabsUpcoming" tabKey="jubilees" tabId="tabUpcomingJubilees">
            {jubilees.length === 0 ? (
              <EmptyState compact icon={<Icon as={Award} size="lg" />} title="No Jubilees This Year" description="No pastor reaches 25, 40 or 50 years of ordination this year." />
            ) : (
              <Stack gap={3}>
                {jubilees.map((jubilee) => (
                  <Row key={`${jubilee.name}-${jubilee.anniversaryDate}`} justify="between" gap={3}>
                    <Stack gap={0}>
                      <Text weight="semibold">{jubilee.name}</Text>
                      <Text tone="muted">{jubileeDetail(jubilee)}</Text>
                    </Stack>
                    <Badge tone="gold">{jubileeBadge(jubilee)}</Badge>
                  </Row>
                ))}
              </Stack>
            )}
          </TabPanel>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
