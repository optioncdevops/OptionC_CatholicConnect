import { useCallback, useMemo, useState } from 'react'
import { CalendarClock, Eye, ShieldCheck, TriangleAlert } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, Skeleton } from '@app/components/ui'
import { CardCell, CardGrid, KpiCard } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useComplianceRenewalList, useComplianceSummary } from '../hooks/useComplianceRenewals'
import type { ComplianceRenewalRow } from '../types/ComplianceRenewal.types'
import { COMPLIANCE_KIND_OPTIONS, COMPLIANCE_WINDOW_OPTIONS, STAFF_DETAILS_PATH, complianceKindName, complianceStatusOf, toComplianceQuery } from '../utils/complianceRenewalUtils'
import { COMPLIANCE_FILTER_VALUES, acceptedComplianceFilter } from '../validators/ComplianceRenewal.validator'

const PAGE_TITLE = 'Compliance Renewals'

/**
 * Compliance Renewals (feature 6, IN5-8): every safe-environment renewal and every licence or certification expiry of the current staff that is overdue or due within the
 * chosen window (overdue and the next 90 days by default), soonest first, bound on the server (rule F-14), with the counts above. Read only: an item opens Staff Details,
 * where the record is renewed.
 */
export default function ComplianceRenewalListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const summary = useComplianceSummary()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [windowFilter, setWindowFilter] = useState<string | null>(null)
  const [itemKind, setItemKind] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useComplianceRenewalList(toComplianceQuery(state, windowFilter, itemKind))
  const counts = summary.data
  //#endregion

  //#region Handlers
  const handleWindowChange = (value: string | null) => {
    setWindowFilter(acceptedComplianceFilter(COMPLIANCE_FILTER_VALUES.windows, value))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleKindChange = (value: string | null) => {
    setItemKind(acceptedComplianceFilter(COMPLIANCE_FILTER_VALUES.itemKinds, value))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleOpen = useCallback((row: ComplianceRenewalRow) => { void navigate(STAFF_DETAILS_PATH, { state: { id: row.staffId } }) }, [navigate])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ComplianceRenewalRow>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'item', header: 'Item', accessorKey: 'itemName' },
    { id: 'kind', header: 'Kind', accessorFn: (row) => complianceKindName(row.itemKind) },
    { id: 'dueOn', header: 'Due On', accessorFn: (row) => formatDate(row.dueOn) },
    { id: 'daysLeft', header: 'Days Left', accessorFn: (row) => intToText(row.daysLeft), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', enableSorting: false, cell: ({ row }) => <Badge tone={complianceStatusOf(row.original.status).tone}>{complianceStatusOf(row.original.status).label}</Badge> },
    actionsColumn<ComplianceRenewalRow>((row) => [
      { key: 'open', id: 'menuItemOpenStaffDetails', label: 'Staff Details', icon: <Icon as={Eye} />, onSelect: () => { handleOpen(row) } },
    ]),
  ], [handleOpen])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Show when={summary.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
        </Show>
        <Show when={summary.isLoading}>
          <Grid cols="kpi">
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Grid>
        </Show>
        <Show when={counts}>
          <CardGrid>
            <CardCell span="3" stretch>
              <KpiCard id="crdComplianceOverdue" label="Overdue" value={intToText(counts?.overdue ?? 0)} zero={!counts?.overdue} icon={<Icon as={TriangleAlert} size="lg" />} tone="danger" />
            </CardCell>
            <CardCell span="3" stretch>
              <KpiCard id="crdComplianceDue30" label="Due In 30 Days" value={intToText(counts?.dueIn30 ?? 0)} zero={!counts?.dueIn30} icon={<Icon as={CalendarClock} size="lg" />} tone="warning" />
            </CardCell>
            <CardCell span="3" stretch>
              <KpiCard id="crdComplianceDue90" label="Due In 90 Days" value={intToText(counts?.dueIn90 ?? 0)} zero={!counts?.dueIn90} icon={<Icon as={CalendarClock} size="lg" />} tone="info" />
            </CardCell>
            <CardCell span="3" stretch>
              <KpiCard id="crdComplianceSafeEnvironment" label="Safe Environment Not Compliant" value={intToText((counts?.safeEnvironmentExpired ?? 0) + (counts?.safeEnvironmentNotCleared ?? 0))} zero={!counts?.safeEnvironmentExpired && !counts?.safeEnvironmentNotCleared} icon={<Icon as={ShieldCheck} size="lg" />} tone="danger" description={`Of ${intToText(counts?.currentStaff ?? 0)} current staff`} />
            </CardCell>
          </CardGrid>
        </Show>
        <FilterBar fit>
          <Select id="filterComplianceWindow" label="Window" placeholder="Overdue And Next 90 Days" clearable searchable={false} options={COMPLIANCE_WINDOW_OPTIONS} value={windowFilter} onChange={handleWindowChange} />
          <Select id="filterComplianceKind" label="Kind" placeholder="All" clearable searchable={false} options={COMPLIANCE_KIND_OPTIONS} value={itemKind} onChange={handleKindChange} />
        </FilterBar>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblComplianceRenewals"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => `${intToText(row.itemKind)}-${intToText(row.itemId)}`}
          level="secondary"
          loading={isLoading || isFetching}
          exportFileName="compliance-renewals"
          emptyTitle="No Renewals Due"
          emptyDescription="Nothing is overdue or due in the chosen window."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
