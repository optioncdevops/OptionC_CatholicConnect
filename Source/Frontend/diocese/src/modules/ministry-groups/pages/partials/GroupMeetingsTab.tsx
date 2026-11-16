import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useMinistryGroupMeetings } from '../../hooks/useMinistryGroups'
import type { MinistryGroupMeeting } from '../../types/MinistryGroup.types'
import { MINISTRY_GROUP_TITLE, toGroupQuery } from '../../utils/ministryGroupUtils'

export interface GroupMeetingsTabProps {
  ministryId: number
}

/** The Minutes Of Meeting tab of a group: the meetings of the body, paged, sorted and searched on the server. It only reads; the minutes are changed from the body's own screens. */
export function GroupMeetingsTab({ ministryId }: GroupMeetingsTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useMinistryGroupMeetings(ministryId, toGroupQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryGroupMeeting>[]>(() => [
    { id: 'name', header: 'Meeting', accessorKey: 'name' },
    { id: 'startsAt', header: 'Start', accessorFn: (meeting) => formatDateTime(meeting.startsAt) },
    { id: 'endsAt', header: 'End', accessorFn: (meeting) => formatDateTime(meeting.endsAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={MINISTRY_GROUP_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupMeetings"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(meeting) => String(meeting.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by meeting..."
        columnMenu={false}
        emptyTitle="No Meetings Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
