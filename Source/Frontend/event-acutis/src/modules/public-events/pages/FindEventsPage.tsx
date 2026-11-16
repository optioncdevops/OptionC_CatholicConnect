import { useMemo, useState } from 'react'
import { ArrowRight } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { usePublicEventList } from '../hooks/usePublicEvents'
import type { PublicEventCard } from '../types/PublicEvent.types'
import { eventDatesText, eventPlaceText, landingPath, toPublicEventQuery } from '../utils/publicEventUtils'

const PAGE_TITLE = 'Find Events'

/**
 * Find Events: the public events that have not ended, by start date. The list is paged and searched (start of the event name) on the server;
 * the rows are not sortable because the API orders them by start. Register opens the landing page of the event.
 */
export default function FindEventsPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = usePublicEventList(toPublicEventQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PublicEventCard>[]>(() => [
    { id: 'name', header: 'Event Name', accessorKey: 'name', enableSorting: false },
    { id: 'dates', header: 'Dates', accessorFn: (row) => eventDatesText(row), enableSorting: false },
    { id: 'location', header: 'Location', accessorFn: (row) => eventPlaceText(row), enableSorting: false },
    {
      id: 'register',
      header: 'Action',
      enableSorting: false,
      enableHiding: false,
      meta: { align: 'right', system: true },
      cell: ({ row }) => (
        <Button id={`btnViewEvent${String(row.original.id)}`} size="sm" endIcon={<Icon as={ArrowRight} />} onClick={() => { void navigate(landingPath(row.original.id)) }}>
          View And Register
        </Button>
      ),
    },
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
        id="tblPublicEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Event Name"
        emptyTitle="No Events Found"
        emptyDescription="Try a different search, or come back later."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
