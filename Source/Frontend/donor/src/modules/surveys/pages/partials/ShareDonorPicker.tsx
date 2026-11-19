import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Checkbox } from '@app/components/form'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { useShareDonors } from '../../hooks/useSurveys'
import type { ShareDonor } from '../../types/Survey.types'
import { toPickerQuery, toggleId } from '../../utils/surveyUtils'

interface ShareDonorPickerProps {
  surveyId: number
  pageTitle: string
  selected: number[]
  onChange: (ids: number[]) => void
}

/** The Donors picker of Send Survey: the organisation's donors not yet sent the survey, paged and searched on the server; the ticks survive a page change. */
export function ShareDonorPicker({ surveyId, pageTitle, selected, onChange }: ShareDonorPickerProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useShareDonors(toPickerQuery(surveyId, state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ShareDonor>[]>(() => [
    {
      id: 'name',
      header: 'Donor Name',
      enableSorting: false,
      accessorKey: 'donorName',
      cell: ({ row }) => (
        <Checkbox
          id={`chkShareDonor${idToText(row.original.donorId)}`}
          label={row.original.donorName}
          checked={selected.includes(row.original.donorId)}
          onChange={(e) => { onChange(toggleId(selected, row.original.donorId, e.target.checked)) }}
        />
      ),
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
        id="tblShareDonors"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.donorId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by donor name..."
        columnMenu={false}
        emptyTitle="No Donors Found"
        emptyDescription="Every donor of the organization has this survey already."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
