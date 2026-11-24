import { Church, Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, MenuDropdown, PageSpinner, type MenuItemDef } from '@app/components/ui'
import { PageToolbar } from '@app/components/workspace'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useSession } from '@app/stores/sessionStore'
import { useDashboard } from '../hooks/useDashboard'
import { useDashboardActions } from '../hooks/useDashboardActions'
import { DASHBOARD_TITLE } from '../utils/dashboardUtils'
import { DashboardContent } from './partials/DashboardContent'
import { DashboardKpis } from './partials/DashboardKpis'

/**
 * The dashboard of the Diocese app: a plain title row (the date, the diocese name, the Add New menu), the four headline tiles, then the setup band, Clergy And
 * Religious, the Bishop's Message, Community And Operations, Diocese Life and Quick Actions. Everything is of the signed-in user's diocese and comes from the
 * dashboard API; the wait shows the shared `PageSpinner` (F-13) and a failed load an alert titled with the page title.
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(DASHBOARD_TITLE)
  const dashboard = useDashboard()
  const navigate = useNavigate()
  const actions = useDashboardActions()
  const dioceseName = useSession((state) => state.user?.dioceseName)
  //#endregion

  //#region Functions
  const addNew: MenuItemDef[] = actions.all.map((action) => ({ key: action.key, id: `menuItem${action.key.charAt(0).toUpperCase()}${action.key.slice(1)}`, label: action.label, icon: <Icon as={action.icon} size="sm" />, onSelect: () => { void navigate(action.to) } }))
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageToolbar
        id="txtPageTitle"
        caption={formatLongDate(todayIsoDate())}
        title={dioceseName ?? DASHBOARD_TITLE}
        icon={<Icon as={Church} size="md" />}
        description="Parishes, pastors, vicariates and institutes at a glance."
        actions={addNew.length > 0 ? <MenuDropdown id="menuAddNew" items={addNew} render={(trigger) => <Button id="btnAddNew" variant="primary" startIcon={<Icon as={Plus} />} {...trigger}>Add New</Button>} /> : undefined}
      />
      {dashboard.data ? <DashboardKpis counts={dashboard.data.counts} actions={actions} /> : null}
      <Show when={dashboard.error}>
        <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(dashboard.error)}</Alert>
      </Show>
      {dashboard.data ? <DashboardContent data={dashboard.data} actions={actions} /> : null}
    </Stack>
  )
  //#endregion
}
