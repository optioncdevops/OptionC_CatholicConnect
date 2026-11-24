import { useMemo, useState } from 'react'
import { ArrowLeft, Eye } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Grid, PageHeader, Row, Show, StatCard, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Skeleton } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useCircularItem } from '../hooks/useCircular'
import { useCircularAcknowledgmentReport } from '../hooks/useCircularAcknowledgmentReport'
import type { CircularAcknowledgmentRow } from '../types/Circular.types'
import { CIRCULARS_PATH, acknowledgmentStatusName, acknowledgmentStatusTone, circularIdFromState, circularIssueText, toAcknowledgmentQuery } from '../utils/circularUtils'
import { CIRCULAR_ACKNOWLEDGMENT_STATUS_OPTIONS } from '../validators/Circular.validator'

const PAGE_TITLE = 'Circulars'

/** The report page reads the circular id from the navigation state; without it the list opens instead. */
export default function CircularAcknowledgmentReportPage() {
  const { state } = useLocation()
  const id = circularIdFromState(state)
  if (id === undefined) return <Navigate to={CIRCULARS_PATH} replace />
  return <CircularAcknowledgmentReport key={id} circularId={id} />
}

/**
 * The acknowledgment report of one circular (`/circular-acknowledgments`, the id in `location.state`; Diocese portal, manager only): the summary tiles (Total,
 * Acknowledged, Pending, Overdue) and one row per target parish (Parish, Status, Acknowledged By, Acknowledged At, Late), paged, searched (parish name prefix), sorted
 * (`parishName` by default, `acknowledgedAt`) and filtered by status on the server.
 */
function CircularAcknowledgmentReport({ circularId }: { circularId: number }) {
  //#region Hooks
  const navigate = useNavigate()
  const circular = useCircularItem(circularId)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState('')
  const { data, isLoading, isFetching, error } = useCircularAcknowledgmentReport(toAcknowledgmentQuery(circularId, status, state))
  //#endregion

  //#region Handlers
  const changeStatus = (value: string | null) => {
    setStatus(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CircularAcknowledgmentRow>[]>(() => [
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => acknowledgmentStatusName(row.status),
      cell: ({ row }) => <Badge tone={acknowledgmentStatusTone(row.original.status)} dot>{acknowledgmentStatusName(row.original.status)}</Badge>,
      enableSorting: false,
    },
    { id: 'acknowledgedBy', header: 'Acknowledged By', accessorFn: (row) => row.acknowledgedByName ?? '-', enableSorting: false },
    { id: 'acknowledgedAt', header: 'Acknowledged At', accessorFn: (row) => (row.acknowledgedAt ? formatDateTime(row.acknowledgedAt) : '-') },
    {
      id: 'late',
      header: 'Late',
      accessorFn: (row) => (row.isLate ? 'Yes' : 'No'),
      cell: ({ row }) => (row.original.isLate ? <Badge tone="warning">Late</Badge> : <Text as="span" tone="muted">-</Text>),
      enableSorting: false,
    },
  ], [])
  //#endregion

  //#region Render
  const summary = data?.summary
  const loadError = error ?? circular.error
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnViewCircular" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate('/view-circular', { state: { id: circularId } }) }}>View Circular</Button>
            <Button id="btnBackToCirculars" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(CIRCULARS_PATH) }}>Back</Button>
          </Row>
        }
      />
      <Show when={circular.isLoading}>
        <Skeleton height="sm" />
      </Show>
      <Show when={circular.data}>
        <Stack gap={1}>
          <Text id="txtCircularReportTitle" size="md" weight="semibold">{circular.data?.item.title ?? ''}</Text>
          <Text id="txtCircularReportIssue" tone="muted">{circular.data ? circularIssueText(circular.data.item.circularNumber, circular.data.item.issueDate) : ''}</Text>
        </Stack>
      </Show>
      <Show when={loadError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(loadError)}</Alert>
      </Show>
      <Show when={!loadError}>
        <Show
          when={summary}
          fallback={(
            <Grid cols="kpi">
              <Skeleton height="md" />
              <Skeleton height="md" />
              <Skeleton height="md" />
              <Skeleton height="md" />
            </Grid>
          )}
        >
          <Grid cols="kpi">
            <StatCard id="txtCircularReportTotal" label="Total" value={intToText(summary?.total)} />
            <StatCard id="txtCircularReportAcknowledged" label="Acknowledged" value={intToText(summary?.acknowledged)} tone="primary" />
            <StatCard id="txtCircularReportPending" label="Pending" value={intToText(summary?.pending)} tone="warning" />
            <StatCard id="txtCircularReportOverdue" label="Overdue" value={intToText(summary?.overdue)} tone="danger" />
          </Grid>
        </Show>
      </Show>
      <FilterBar>
        <Select id="filterCircularAcknowledgmentStatus" label="Status" placeholder="All" value={status} onChange={changeStatus} options={CIRCULAR_ACKNOWLEDGMENT_STATUS_OPTIONS} searchable={false} />
      </FilterBar>
      <DataTable
        id="tblCircularAcknowledgments"
        columns={columns}
        data={data?.page.items ?? []}
        getRowId={(row) => String(row.parishId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by parish name"
        exportFileName="circular-acknowledgments"
        emptyTitle="No Parishes Found"
        emptyDescription="Try a different search or filter."
        server={{ total: data?.page.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
