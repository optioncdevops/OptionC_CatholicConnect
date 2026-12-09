import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { ArrowRightLeft, CalendarDays, Church, ClipboardList, Droplet, Inbox, Mail, Users } from '@app/components/icons/fontAwesome'
import { Icon, SecondaryCard } from '@app/components/ui'
import { CardCell, CardGrid, KpiCard } from '@app/components/workspace'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { ClusterDashboard, ClusterDashboardApproval, ClusterDashboardEvent, ClusterDashboardParishFigures } from '../../types/ClusterDashboard.types'
import { REGISTER_FIGURES, SACRAMENT_FIGURES, approvalKindLabel, approvalRowId, eventWhen, figureMetrics, pendingApprovals } from '../../utils/clusterDashboardUtils'
import { ClusterCardTitle } from './ClusterCardTitle'
import { ClusterMetrics } from './ClusterMetrics'

export interface ClusterOverviewTabProps {
  dashboard: ClusterDashboard
  /** True while a new filter reads. */
  loading: boolean
  /** True while a parish switch runs. */
  switching: boolean
  /** True when the role may switch parish (Read/Write on the Cluster Dashboard; Read Only only looks). */
  canSwitch: boolean
  /** Opens a parish of the cluster (the parish switch). */
  onOpenParish: (parishId: number) => void
}

/**
 * The Dashboard tab, in groups that fit every screen: four headline cards (parishes, sacrament requests of the period, pending sacrament requests, pending mass
 * requests; one column on a phone, two on a tablet, four on a wide screen), the sacraments of the period and the parish registers as two even cards of six tiles
 * (side by side on a wide screen), the parish-wise overview (each row opens its parish), then the upcoming events and the open approvals side by side on a wide
 * screen. It is drawn inside the page's main panel, so its groups are secondary cards. Wide tables scroll inside their card.
 */
export function ClusterOverviewTab({ dashboard, loading, switching, canSwitch, onOpenParish }: ClusterOverviewTabProps) {
  //#region Columns
  const parishColumns = useMemo<ColumnDef<ClusterDashboardParishFigures>[]>(() => [
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
    { id: 'families', header: 'Families', accessorFn: (row) => intToText(row.families) },
    { id: 'members', header: 'Members', accessorFn: (row) => intToText(row.members) },
    { id: 'sacramentRequests', header: 'Sacrament Requests', accessorFn: (row) => intToText(row.sacramentRequests) },
    { id: 'pendingApprovals', header: 'Pending Approvals', accessorFn: (row) => intToText(pendingApprovals(row)) },
    actionsColumn<ClusterDashboardParishFigures>((row) => (dashboard.parishes.some((parish) => parish.parishId === row.parishId && parish.isCurrent) || switching || !canSwitch ? [] : [
      { key: 'open', id: 'ibtnOpenParish', label: 'Open Parish', icon: <Icon as={ArrowRightLeft} />, onSelect: () => { onOpenParish(row.parishId) } },
    ]), (row) => row.parishName),
  ], [dashboard.parishes, switching, canSwitch, onOpenParish])

  const eventColumns = useMemo<ColumnDef<ClusterDashboardEvent>[]>(() => [
    { id: 'when', header: 'Date', accessorFn: (row) => eventWhen(row) },
    { id: 'title', header: 'Event', accessorKey: 'title' },
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
  ], [])

  const approvalColumns = useMemo<ColumnDef<ClusterDashboardApproval>[]>(() => [
    { id: 'kind', header: 'Request', accessorFn: (row) => approvalKindLabel(row.kind) },
    { id: 'title', header: 'Details', accessorKey: 'title' },
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
    { id: 'requestedByName', header: 'Requested By', accessorKey: 'requestedByName' },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
  ], [])
  //#endregion

  //#region Render
  const { totals } = dashboard
  return (
    <CardGrid>
      <CardCell span="3" stretch>
        <KpiCard id="crdClusterParishes" label="Parishes" description="Parishes in the selection" value={intToText(dashboard.figures.length)} zero={dashboard.figures.length === 0} icon={<Icon as={Church} size="lg" />} />
      </CardCell>
      <CardCell span="3" stretch>
        <KpiCard id="crdClusterSacramentRequests" label="Sacrament Requests" description="Made in the period" value={intToText(totals.sacramentRequests)} zero={totals.sacramentRequests === 0} icon={<Icon as={ClipboardList} size="lg" />} />
      </CardCell>
      <CardCell span="3" stretch>
        <KpiCard id="crdClusterPendingSacramentRequests" label="Pending Sacrament Requests" description="Waiting for a decision" value={intToText(totals.pendingSacramentRequests)} zero={totals.pendingSacramentRequests === 0} icon={<Icon as={Inbox} size="lg" />} />
      </CardCell>
      <CardCell span="3" stretch>
        <KpiCard id="crdClusterPendingMassRequests" label="Pending Mass Requests" description="Waiting for a decision" value={intToText(totals.pendingMassRequests)} zero={totals.pendingMassRequests === 0} icon={<Icon as={Mail} size="lg" />} />
      </CardCell>
      <CardCell span="6" stretch>
        <SecondaryCard id="cardClusterSacraments" title={<ClusterCardTitle icon={Droplet} title="Sacraments In The Period" />} description="Recorded between the dates of the filter">
          <ClusterMetrics id="lstClusterSacraments" items={figureMetrics(totals, SACRAMENT_FIGURES)} />
        </SecondaryCard>
      </CardCell>
      <CardCell span="6" stretch>
        <SecondaryCard id="cardClusterRegisters" title={<ClusterCardTitle icon={Users} title="Parish Registers" />} description="Families, members and parish groups now">
          <ClusterMetrics id="lstClusterRegisters" items={figureMetrics(totals, REGISTER_FIGURES)} />
        </SecondaryCard>
      </CardCell>
      <CardCell span="12">
        <SecondaryCard id="cardClusterParishes" title={<ClusterCardTitle icon={Church} title="Parish-Wise Overview" />} description="Open Parish works in that parish of the cluster">
          <DataTable
            id="tblClusterParishes"
            columns={parishColumns}
            data={dashboard.figures}
            getRowId={(row) => intToText(row.parishId)}
            loading={loading}
            searchable={false}
            embedded
            emptyTitle="No Parishes"
          />
        </SecondaryCard>
      </CardCell>
      <CardCell span="5" stretch>
        <SecondaryCard id="cardClusterEvents" title={<ClusterCardTitle icon={CalendarDays} title="Upcoming Schedule" />} description="Published events of the next 30 days">
          <DataTable
            id="tblClusterEvents"
            columns={eventColumns}
            data={dashboard.events}
            getRowId={(row) => intToText(row.eventId)}
            loading={loading}
            searchable={false}
            embedded
            emptyTitle="No Upcoming Events"
            emptyDescription="No published event of these parishes starts in the next 30 days."
          />
        </SecondaryCard>
      </CardCell>
      <CardCell span="7" stretch>
        <SecondaryCard id="cardClusterApprovals" title={<ClusterCardTitle icon={Inbox} title="Pending Approvals" />} description="Sacrament and mass requests waiting for a decision">
          <DataTable
            id="tblClusterApprovals"
            columns={approvalColumns}
            data={dashboard.approvals}
            getRowId={approvalRowId}
            loading={loading}
            searchable={false}
            embedded
            emptyTitle="No Pending Approvals"
            emptyDescription="No sacrament or mass request of these parishes is waiting for a decision."
          />
        </SecondaryCard>
      </CardCell>
    </CardGrid>
  )
  //#endregion
}
