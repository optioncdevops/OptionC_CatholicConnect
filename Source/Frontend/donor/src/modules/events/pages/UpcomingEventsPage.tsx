import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, LinkButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import { useUpcomingEvents } from '../hooks/useDonorEvents'
import type { UpcomingEvent } from '../types/DonorEvent.types'
import { DONOR_EVENT_PATHS } from '../utils/donorEventUtils'
import { toPageQuery } from '../utils/eventUtils'

const PAGE_TITLE = 'Upcoming Events'

/**
 * Upcoming Events (`/upcoming-events`, Admin; legacy `upcoming-events`, reached from the dashboard, no menu row): the fund-raising events of the
 * organisation that start after today and are Planning or Active, with Goal and Raised, paged, sorted (`start`, the default, soonest first;
 * `name`) and searched on the server. The event name opens the event details (read only).
 */
export default function UpcomingEventsPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useUpcomingEvents(toPageQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<UpcomingEvent>[]>(() => [
    {
      id: 'name',
      header: 'Event Name',
      accessorKey: 'eventName',
      cell: ({ row }) => <LinkButton id={`lnkUpcomingEvent${row.id}`} onClick={() => { void navigate(DONOR_EVENT_PATHS.details, { state: { eventId: row.original.eventId } }) }}>{row.original.eventName}</LinkButton>,
    },
    { id: 'goal', header: 'Goal', accessorFn: (row) => formatMoney(row.goalAmount), enableSorting: false, meta: { align: 'right' } },
    { id: 'raised', header: 'Raised', accessorFn: (row) => formatMoney(row.raisedAmount), enableSorting: false, meta: { align: 'right' } },
    { id: 'start', header: 'Event Date', accessorFn: (row) => formatDate(row.startDate) },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblUpcomingEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.eventId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by event name..."
        emptyTitle="No Upcoming Events"
        emptyDescription="Fund-raising events that start after today appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
