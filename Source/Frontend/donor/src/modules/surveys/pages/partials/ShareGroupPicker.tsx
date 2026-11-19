import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Checkbox } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { useShareGroups } from '../../hooks/useSurveys'
import type { ShareGroup } from '../../types/Survey.types'
import { toPickerQuery, toggleId } from '../../utils/surveyUtils'

interface ShareGroupPickerProps {
  surveyId: number
  pageTitle: string
  selected: number[]
  onChange: (ids: number[]) => void
}

/** The Groups picker of Send Survey: the organisation's groups not yet sent the survey, paged and searched on the server; the ticks survive a page change. */
export function ShareGroupPicker({ surveyId, pageTitle, selected, onChange }: ShareGroupPickerProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useShareGroups(toPickerQuery(surveyId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ShareGroup>[]>(() => [
    {
      id: 'name',
      header: 'Group Name',
      enableSorting: false,
      accessorKey: 'groupName',
      cell: ({ row }) => (
        <Checkbox
          id={`chkShareGroup${idToText(row.original.groupId)}`}
          label={row.original.groupName}
          checked={selected.includes(row.original.groupId)}
          onChange={(e) => { onChange(toggleId(selected, row.original.groupId, e.target.checked)) }}
        />
      ),
    },
    {
      id: 'type',
      header: 'Type',
      enableSorting: false,
      accessorFn: (row) => (row.isFamilyGroup ? 'Family' : 'Group'),
      cell: ({ row }) => <Badge tone={row.original.isFamilyGroup ? 'info' : 'neutral'}>{row.original.isFamilyGroup ? 'Family' : 'Group'}</Badge>,
    },
  ], [selected, onChange])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblShareGroups"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.groupId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by group name..."
        columnMenu={false}
        emptyTitle="No Groups Found"
        emptyDescription="Every group of the organization has this survey already."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
