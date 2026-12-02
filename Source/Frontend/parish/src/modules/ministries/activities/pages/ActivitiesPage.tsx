import { useState } from 'react'
import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { CalendarDays, Church } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ActivitiesTable } from './partials/ActivitiesTable'
import { ActivityCalendar } from './partials/ActivityCalendar'

const PAGE_TITLE = 'Activities'

/** The tabs of the page (legacy Calendar / Grid toggle; the grid holds the church activities). */
type ActivitiesTab = 'calendar' | 'church'

/**
 * Activities (legacy `parish-activities`, feature 98): the calendar of every activity of the parish by month, and the church activities (the parish's own
 * activities, headed by its councils, associations and communities). The activities of a council, association, community, base community or program are
 * managed from the list of that page (decision P44).
 */
export default function ActivitiesPage() {
  //#region Hooks
  const access = useFeatureAccess('/activities')
  //#endregion

  //#region States
  const [tab, setTab] = useState<ActivitiesTab>('calendar')
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <ButtonNavbar<ActivitiesTab>
          id="navActivities"
          ariaLabel="Choose View"
          items={[
            { key: 'calendar', id: 'tabActivityCalendar', label: 'Calendar', icon: <Icon as={CalendarDays} /> },
            { key: 'church', id: 'tabChurchActivities', label: 'Church Activities', icon: <Icon as={Church} /> },
          ]}
          value={tab}
          onChange={setTab}
        />
        {tab === 'calendar' && <ActivityCalendar pageTitle={PAGE_TITLE} />}
        {tab === 'church' && <ActivitiesTable kind="church" canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
