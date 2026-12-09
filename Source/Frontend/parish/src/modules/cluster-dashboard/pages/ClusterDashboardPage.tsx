import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, PagePanel, Show, Stack } from '@app/components/layout'
import { FileText, LayoutDashboard, Network } from '@app/components/icons/fontAwesome'
import { Alert, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { PageToolbar } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useClusterDashboard, useSwitchParish } from '../hooks/useClusterDashboard'
import type { ClusterDashboardFilterValues, ClusterDashboardTab, ClusterReportKey } from '../types/ClusterDashboard.types'
import { CLUSTER_DASHBOARD_PATHS, CLUSTER_DASHBOARD_TABS, defaultClusterFilters, toClusterQuery, workingInLine } from '../utils/clusterDashboardUtils'
import { ClusterFilterForm } from './partials/ClusterFilterForm'
import { ClusterOverviewTab } from './partials/ClusterOverviewTab'
import { ClusterReportsTab } from './partials/ClusterReportsTab'
import { ClusterSwitchForm } from './partials/ClusterSwitchForm'

const PAGE_TITLE = 'Cluster Dashboard'

/** The page tabs with their icons. */
const TAB_ITEMS = CLUSTER_DASHBOARD_TABS.map((item) => ({ ...item, icon: <Icon as={item.key === 'dashboard' ? LayoutDashboard : FileText} /> }))

/**
 * Cluster Dashboard (menu feature 129, script 856; owner request 2026-12-08): for a parish that belongs to a cluster, the cumulative figures of every parish of the
 * cluster (or one of them, chosen in the filter) for a period: the register counts, the sacraments, the requests, the upcoming events and the open approvals, then the
 * Consolidated Reports with Print. Working In switches to another parish of the cluster (a new session from the API; every cached answer is dropped and the
 * dashboard of the chosen parish opens); only a role with Read/Write on the page may switch, Read Only only looks. Under the page title everything sits in one main
 * panel: the filter and the switch side by side (stacked below a wide screen), the tabs, and the open tab's cards. The menu item, the page and the switch exist only while the user's own parish is in a cluster (decided by the API).
 */
export default function ClusterDashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const navigate = useNavigate()
  const switchParish = useSwitchParish()
  const access = useFeatureAccess(CLUSTER_DASHBOARD_PATHS.dashboard)
  //#endregion

  //#region States
  const [filters, setFilters] = useState<ClusterDashboardFilterValues>(defaultClusterFilters)
  const [tab, setTab] = useState<ClusterDashboardTab>('dashboard')
  const [report, setReport] = useState<ClusterReportKey>('statistical')
  const dashboard = useClusterDashboard(toClusterQuery(filters))
  //#endregion

  //#region Handlers
  const openParish = useCallback((parishId: number) => {
    switchParish.mutate(parishId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        void navigate(CLUSTER_DASHBOARD_PATHS.home)
      },
      onError: (error) => { notify.failure(PAGE_TITLE, error) },
    })
  }, [switchParish, navigate])
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  if (!dashboard.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>

  const data = dashboard.data
  return (
    <Stack gap={5}>
      <PageToolbar
        id="txtPageTitle"
        icon={<Icon as={Network} />}
        caption={data.cluster ? `Main Parish: ${data.cluster.mainParishName}` : undefined}
        title={data.cluster ? `${data.cluster.name} - ${PAGE_TITLE}` : PAGE_TITLE}
        description={workingInLine(data.parishes)}
      />
      <Show when={dashboard.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>
      </Show>
      <PagePanel>
        <Grid cols={access.canWrite ? '2-1' : 1}>
          <ClusterFilterForm pageTitle={PAGE_TITLE} defaultValues={filters} parishes={data.parishes} loading={dashboard.isFetching} onApply={setFilters} />
          <Show when={access.canWrite}>
            <ClusterSwitchForm pageTitle={PAGE_TITLE} parishes={data.parishes} loading={switchParish.isPending} onSwitch={openParish} />
          </Show>
        </Grid>
        <Tabs id="tabsClusterDashboard" items={TAB_ITEMS} value={tab} onChange={setTab} />
        <Show when={tab === 'dashboard'}>
          <ClusterOverviewTab dashboard={data} loading={dashboard.isFetching} switching={switchParish.isPending} canSwitch={access.canWrite} onOpenParish={openParish} />
        </Show>
        <Show when={tab === 'reports'}>
          <ClusterReportsTab dashboard={data} filters={filters} report={report} onReportChange={setReport} />
        </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
