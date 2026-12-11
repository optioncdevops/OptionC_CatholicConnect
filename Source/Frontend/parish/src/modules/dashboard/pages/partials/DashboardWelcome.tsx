import { Stack, Text } from '@app/components/layout'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { welcomeLine } from '../../utils/dashboardUtils'

interface DashboardWelcomeProps {
  parishName: string
  /** The signed-in user's full name from the session; the welcome stays neutral when blank. */
  userName?: string | null
}

/**
 * The welcome at the top of the Home Dashboard: today's date, the parish name as the page title in the application's sans-serif (24 px) and one personal, spiritual welcome line, all from the session and
 * the parish header. It is neutral on purpose (no time-of-day greeting) while the Parish API sends no parish time zone to the browser. No band, no banner.
 */
export function DashboardWelcome({ parishName, userName }: DashboardWelcomeProps) {
  //#region Render
  return (
    <Stack as="header" gap={0}>
      <Text id="txtDashboardDate" size="xs" tone="muted" weight="semibold">{formatLongDate(todayIsoDate())}</Text>
      <Text as="h1" id="txtPageTitle" size="2xl" weight="bold">{parishName}</Text>
      <Text id="txtDashboardWelcome" tone="muted" size="md">{welcomeLine(userName)}</Text>
    </Stack>
  )
  //#endregion
}
