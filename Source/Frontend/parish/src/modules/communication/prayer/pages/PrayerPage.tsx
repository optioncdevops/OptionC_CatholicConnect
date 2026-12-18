import { useMemo, useState } from 'react'
import { BookMarked, BookOpen, CalendarCheck, CalendarDays, HandHeart, Ring, Video } from '@app/components/icons/fontAwesome'
import { PageHeader, Row, Stack } from '@app/components/layout'
import { PanelBody, PortalTabs } from '@app/components/portal'
import { Button, Icon, TabPanel, type TabItem } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { liturgicalSeasonOf } from '@app/utilities/liturgicalCalendar'
import { BibleReadingsSection } from '@modules/communication/readings/pages/partials/BibleReadingsSection'
import { LivestreamSection } from '@modules/communication/livestream/pages/partials/LivestreamSection'
import { NovenasSection } from '@modules/communication/novenas/pages/partials/NovenasSection'
import { ResourcesSection } from '@modules/communication/resources/pages/partials/ResourcesSection'
import { useToday } from '@modules/communication/today/hooks/useToday'
import { TodaySection, type TodayTarget } from '@modules/communication/today/pages/partials/TodaySection'
import { RosarySection } from '@modules/communication/rosary/pages/partials/RosarySection'
import { PrayerRequestsWallSection } from '@modules/communication/prayer-wall/pages/partials/PrayerRequestsWallSection'
import { RequestPrayerModal } from '@modules/communication/prayer-wall/pages/partials/RequestPrayerModal'


const MEMBER_PAGE_TITLE = 'Prayer & Faith Life'

type MemberTab = 'today' | 'wall' | 'rosary' | 'novenas' | 'readings' | 'livestream' | 'resources'

/**
 * Parishioner Prayer & Faith Life (`/prayer`): 7 destinations (Today, Prayer Requests & Wall, Rosary, Novenas, Bible Readings, Livestream & Videos, Catholic Resources)
 * with visible desktop navigation and a labeled section picker on mobile. The administration of the prayer content has its own menus (Worship & Scheduling) and the
 * Prayer Requests moderation is a tab of New Registrations.
 */
export default function PrayerPage() {
  //#region Hooks
  const member = useFeatureAccess('/prayer')
  const today = useToday()
  //#endregion

  //#region States
  const [memberSelected, setMemberSelected] = useState<MemberTab>('today')
  const [focusedNovenaId, setFocusedNovenaId] = useState<number>()
  const [requestModalOpen, setRequestModalOpen] = useState(false)
  //#endregion

  //#region Navigation Items
  const memberItems = useMemo<TabItem<MemberTab>[]>(() => (member.canRead
    ? [
        { key: 'today', label: 'Today', icon: <Icon as={CalendarDays} /> },
        { key: 'wall', label: 'Prayer Requests & Wall', icon: <Icon as={HandHeart} /> },
        { key: 'rosary', label: 'Rosary', icon: <Icon as={Ring} /> },
        { key: 'novenas', label: 'Novenas', icon: <Icon as={CalendarCheck} /> },
        { key: 'readings', label: 'Bible Readings', icon: <Icon as={BookOpen} /> },
        { key: 'livestream', label: 'Livestream & Videos', icon: <Icon as={Video} /> },
        { key: 'resources', label: 'Catholic Resources', icon: <Icon as={BookMarked} /> },
      ]
    : []), [member.canRead])

  const activeMemberTab = memberItems.some((item) => item.key === memberSelected)
    ? memberSelected
    : (memberItems[0]?.key ?? 'today')
  //#endregion

  //#region Handlers
  const openMemberRequestForm = () => {
    setRequestModalOpen(true)
  }

  const continueNovena = (novenaId: number) => {
    setFocusedNovenaId(novenaId)
    setMemberSelected('novenas')
  }

  //#endregion

  //#region Render
  const season = liturgicalSeasonOf(new Date())
  const feast = today.data?.liturgicalDay?.shortName ?? ''
  const headerDescription = [formatLongDate(todayIsoDate()), feast, season.name].filter((part) => part !== '').join(' · ')
  const headerActions = (
    <Row gap={2} wrap align="center">
        <Button id="btnHeaderWatchMass" size="sm" variant="outline" startIcon={<Icon as={Video} />} onClick={() => { setMemberSelected('livestream') }}>
          Watch Mass
        </Button>
        {member.canWrite ? (
          <Button id="btnHeaderRequestPrayer" size="sm" variant="primary" startIcon={<Icon as={HandHeart} />} onClick={openMemberRequestForm}>
            Request Prayer
          </Button>
        ) : null}
    </Row>
  )

  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={MEMBER_PAGE_TITLE}
        meta={headerDescription}
        actions={headerActions}
      />
      {member.canRead ? (
        <SectionPanel>
          <PanelBody>
          <Stack gap={4}>
          <PortalTabs id="tabsPrayer" items={memberItems} value={activeMemberTab} onChange={setMemberSelected} mobilePickerLabel="Prayer Section" />
          <TabPanel tabsId="tabsPrayer" tabKey={activeMemberTab}>
            {activeMemberTab === 'today' ? (
              <TodaySection
                pageTitle={MEMBER_PAGE_TITLE}
                canWrite={member.canWrite}
                onNavigate={(target: TodayTarget) => { setMemberSelected(target) }}
                onContinueNovena={continueNovena}
              />
            ) : null}
            {activeMemberTab === 'wall' ? (
              <PrayerRequestsWallSection
                pageTitle={MEMBER_PAGE_TITLE}
                canWrite={member.canWrite}
              />
            ) : null}
            {activeMemberTab === 'rosary' ? <RosarySection pageTitle={MEMBER_PAGE_TITLE} /> : null}
            {activeMemberTab === 'novenas' ? <NovenasSection pageTitle={MEMBER_PAGE_TITLE} canWrite={member.canWrite} focusedNovenaId={focusedNovenaId} /> : null}
            {activeMemberTab === 'readings' ? <BibleReadingsSection pageTitle={MEMBER_PAGE_TITLE} canWrite={member.canWrite} /> : null}
            {activeMemberTab === 'livestream' ? <LivestreamSection pageTitle={MEMBER_PAGE_TITLE} canWrite={member.canWrite} /> : null}
            {activeMemberTab === 'resources' ? <ResourcesSection pageTitle={MEMBER_PAGE_TITLE} /> : null}
          </TabPanel>
          {requestModalOpen ? <RequestPrayerModal pageTitle={MEMBER_PAGE_TITLE} onClose={() => { setRequestModalOpen(false) }} /> : null}
                  </Stack>
          </PanelBody>
        </SectionPanel>
      ) : null}
    </Stack>
  )
  //#endregion
}
