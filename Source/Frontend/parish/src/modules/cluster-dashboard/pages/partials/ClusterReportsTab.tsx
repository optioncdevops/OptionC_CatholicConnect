import { ChartColumn, ClipboardList, Columns3, Droplet, FileText, Inbox, LayoutDashboard } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Stack } from '@app/components/layout'
import { Icon, PrintableTable, SecondaryCard, Tabs, TertiaryCard } from '@app/components/ui'
import type { ClusterDashboard, ClusterDashboardFilterValues, ClusterReportKey } from '../../types/ClusterDashboard.types'
import {
  APPROVAL_REPORT_COLUMNS,
  CLUSTER_REPORTS,
  approvalRowId,
  clusterLetterhead,
  clusterReportDescription,
  clusterReportTitle,
  comparativeColumns,
  parishScopeLine,
  periodLine,
  printedLine,
  reportFigures,
  reportHighlights,
  statisticalColumns,
} from '../../utils/clusterDashboardUtils'
import { ClusterCardTitle } from './ClusterCardTitle'
import { ClusterMetrics } from './ClusterMetrics'

/** The icon of each report. */
const REPORT_ICONS: Readonly<Record<ClusterReportKey, AppIconComponent>> = { statistical: LayoutDashboard, comparative: Columns3, sacramental: Droplet, requests: ClipboardList, approvals: Inbox }

/** The report tabs with their icons. */
const REPORT_TABS = CLUSTER_REPORTS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={REPORT_ICONS[item.key]} /> }))

export interface ClusterReportsTabProps {
  dashboard: ClusterDashboard
  /** The applied filter (its lines head every report). */
  filters: ClusterDashboardFilterValues
  report: ClusterReportKey
  onReportChange: (report: ClusterReportKey) => void
}

/**
 * The Consolidated Reports tab, one card inside the page's main panel: the report tabs at its top, then the chosen report's highlights (its counts as tiles, in a
 * card of their own) and the printable sheet with the cluster letterhead, the filter lines, the table and Print. The reports are the statistics, the parish-wise
 * comparison, the sacraments, the sacrament requests and the pending approvals of the parishes of the cluster.
 */
export function ClusterReportsTab({ dashboard, filters, report, onReportChange }: ClusterReportsTabProps) {
  //#region Render
  const title = clusterReportTitle(report)
  const letterhead = clusterLetterhead(dashboard)
  const subtitle = [parishScopeLine(filters, dashboard.parishes), periodLine(filters)]
  return (
    <SecondaryCard id="cardClusterReports" title={<ClusterCardTitle icon={FileText} title="Consolidated Reports" />} description={clusterReportDescription(report)}>
      <Stack gap={4}>
        <Tabs id="tabsClusterReports" variant="underline" wrap items={REPORT_TABS} value={report} onChange={onReportChange} />
        <TertiaryCard id="cardClusterReportHighlights" title={<ClusterCardTitle icon={ChartColumn} title="Report Highlights" />} description={report === 'approvals' ? subtitle[0] : subtitle.join(' - ')}>
          <ClusterMetrics id="lstClusterReportHighlights" items={reportHighlights(report, dashboard)} />
        </TertiaryCard>
        {report === 'approvals' ? (
          <PrintableTable
            id="docClusterApprovals"
            printButtonId="btnPrintClusterReport"
            title={title}
            letterhead={letterhead}
            subtitle={[parishScopeLine(filters, dashboard.parishes)]}
            columns={APPROVAL_REPORT_COLUMNS}
            rows={dashboard.approvals}
            getRowKey={approvalRowId}
            footer={printedLine()}
            emptyText="No Pending Approvals."
          />
        ) : (
          <PrintableTable
            id={`docCluster${report}`}
            printButtonId="btnPrintClusterReport"
            title={title}
            letterhead={letterhead}
            subtitle={subtitle}
            columns={report === 'statistical' ? statisticalColumns(dashboard.totals) : comparativeColumns(dashboard)}
            rows={reportFigures(report)}
            getRowKey={(row) => row.key}
            footer={printedLine()}
          />
        )}
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
