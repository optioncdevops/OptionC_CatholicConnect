import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { useMinistryGroupActivities } from '../../hooks/useMinistryGroups'
import type { MinistryGroupActivity } from '../../types/MinistryGroup.types'
import { MINISTRY_GROUP_TITLE, activityStatusLabel, toGroupQuery } from '../../utils/ministryGroupUtils'

export interface GroupActivitiesTabProps {
  ministryId: number
}

/** The Activities tab of a group: the activities of the body, paged, sorted and searched on the server. It only reads; they are changed from the body's own screens. */
export function GroupActivitiesTab({ ministryId }: GroupActivitiesTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useMinistryGroupActivities(ministryId, toGroupQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryGroupActivity>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Date And Time', accessorFn: (activity) => formatDateTime(activity.startsAt) },
    { id: 'organizerNames', header: 'Headed By', accessorFn: (activity) => activity.organizerNames ?? '-', enableSorting: false },
    { id: 'sponsoredBy', header: 'Sponsored By', accessorFn: (activity) => activity.sponsoredBy ?? '-', enableSorting: false },
    { id: 'expenses', header: 'Expenses', accessorFn: (activity) => formatAmount(activity.expenses), enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', accessorFn: (activity) => activityStatusLabel(activity.status), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={MINISTRY_GROUP_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblGroupActivities"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(activity) => String(activity.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by title..."
        columnMenu={false}
        emptyTitle="No Activities Found"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
