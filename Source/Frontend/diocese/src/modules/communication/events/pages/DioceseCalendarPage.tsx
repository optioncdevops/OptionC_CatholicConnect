import { PageHeader, PagePanel, Stack } from '@app/components/layout'
import { EventMonthView } from '../components/EventMonthView'
import { DIOCESE_CALENDAR_PATH } from '../utils/eventUtils'

const PAGE_TITLE = 'Diocese Calendar'

/**
 * Diocese Calendar (`/diocese-calendar`, menu feature 40; the Google Calendar embed stays postponed): the Month view of the events, read only. The API serves the
 * calendar with a read right on Events or on Diocese Calendar; a click on an occurrence opens `/view-event`, which shows Edit only to an Events writer and whose
 * Back returns here with the month, category and sources that were shown. The calendar sits in the page panel without a card of its own.
 */
export default function DioceseCalendarPage() {
  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <EventMonthView pageTitle={PAGE_TITLE} origin={DIOCESE_CALENDAR_PATH} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
