import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, LinkButton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useGroupSharedEvents } from '../../hooks/useGroups'
import type { GroupSharedEvent } from '../../types/Group.types'
import { GROUP_PATHS, groupTypeLabel, toPageQuery } from '../../utils/groupUtils'

interface SharedEventsTableProps {
  pageTitle: string
}

/**
 * The Shared Events tab of Group Details (legacy `group-list` "Shared Events"): the events shared in the groups the donor has joined, one row per
 * event and group, paged, sorted (`shared`, the default, newest first; `event`; `group`) and searched (event name) on the server. The event name
 * opens the event details.
 */
export function SharedEventsTable({ pageTitle }: SharedEventsTableProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useGroupSharedEvents(toPageQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupSharedEvent>[]>(() => [
    { id: 'group', header: 'Group Name', accessorKey: 'groupName' },
    {
      id: 'type',
      header: 'Group Type',
      enableSorting: false,
      accessorFn: (row) => groupTypeLabel(row.isFamilyGroup),
      cell: ({ row }) => <Badge tone={row.original.isFamilyGroup ? 'info' : 'neutral'}>{groupTypeLabel(row.original.isFamilyGroup)}</Badge>,
    },
    {
      id: 'event',
      header: 'Event Name',
      accessorKey: 'eventName',
      cell: ({ row }) => <LinkButton id={`lnkSharedEvent${row.id}`} onClick={() => { void navigate(GROUP_PATHS.eventDetails, { state: { eventId: row.original.eventId } }) }}>{row.original.eventName}</LinkButton>,
    },
    { id: 'description', header: 'Event Description', accessorFn: (row) => row.description || '-', enableSorting: false },
    { id: 'sharedBy', header: 'Shared By', accessorFn: (row) => row.sharedByName || '-', enableSorting: false },
    { id: 'shared', header: 'Shared On', accessorFn: (row) => formatDate(row.sharedOn) },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSharedEvents"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${idToText(row.groupId)}E${idToText(row.eventId)}`}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by event name..."
        emptyTitle="No Shared Events"
        emptyDescription="Events shared in the groups you have joined appear here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
