import { Text } from '@app/components/layout'
import { PageGreeting } from '@app/components/portal'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { firstNameOf, welcomeLine } from '../../utils/dashboardUtils'

interface DashboardWelcomeProps {
  parishName: string
  /** The signed-in user's full name from the session; the greeting stays neutral when blank. */
  userName?: string | null
}

/**
 * The personalized welcome, set straight on the page background with no panel and no badge: today's date, the greeting with the member's first name (`Good to see you, Nelson`), the parish name and one spiritual welcome line.
 * The greeting is neutral on purpose (no time-of-day wording) while the Parish API sends no parish time zone to the browser; the liturgical day is the Liturgical Overview below.
 */
export function DashboardWelcome({ parishName, userName }: DashboardWelcomeProps) {
  //#region Render
  const first = firstNameOf(userName)
  return (
    <PageGreeting titleId="txtPageTitle" eyebrow={formatLongDate(todayIsoDate())} title={first === '' ? 'Good to see you' : `Good to see you, ${first}`}>
      <Text id="txtDashboardParish" size="lg" weight="semibold" tone="primary">{parishName}</Text>
      <Text id="txtDashboardWelcome" tone="muted" size="md">{welcomeLine(userName)}</Text>
    </PageGreeting>
  )
  //#endregion
}
