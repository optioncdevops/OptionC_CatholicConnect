import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { TransferRow, TransferSelection, TransferTabKey, TransferTarget } from '../../types/ClergyAssignment.types'
import {
  KEEP_CURRENT_PLACE,
  TRANSFER_PLACEHOLDERS,
  currentParishText,
  personName,
  roleChoices,
  transferTargets,
  withTransferRole,
  withTransferTarget,
  yearsInPostText,
} from '../../utils/clergyAssignmentUtils'

export interface TransferTabProps {
  kind: TransferTabKey
  rows: TransferRow[]
  parishOptions: string[]
  clusterOptions: TransferTarget[]
  roleOptions: string[]
  selection: TransferSelection
  onSelectionChange: (selection: TransferSelection) => void
}

/** The Parish and Cluster tabs: the priests with the parish and role each holds now and, in each row, the parish (or cluster) and role he is to be moved to. */
export function TransferTab({ kind, rows, parishOptions, clusterOptions, roleOptions, selection, onSelectionChange }: TransferTabProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<TransferRow>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorKey: 'lastName' },
    { id: 'parishName', header: 'Current Parish', accessorFn: currentParishText },
    { id: 'roleName', header: 'Current Role', accessorKey: 'roleName' },
    { id: 'yearsInPost', header: 'Years In Post', accessorFn: yearsInPostText },
    {
      id: 'transferTo',
      header: 'Transfer To',
      enableSorting: false,
      meta: { system: true, minWidth: 'lg' },
      cell: ({ row }) => (
        <Select
          id={`ddlTransferTo${String(row.original.id)}`}
          label={`Transfer ${personName(row.original)} To`}
          hideLabel
          compact
          clearable={false}
          placeholder={TRANSFER_PLACEHOLDERS[selection.get(row.original.id)?.kind ?? kind]}
          options={[{ value: '', label: KEEP_CURRENT_PLACE }, ...transferTargets(row.original, kind, parishOptions, clusterOptions)]}
          value={selection.get(row.original.id)?.targetName ?? ''}
          onChange={(next) => { onSelectionChange(withTransferTarget(selection, row.original, kind, next ?? '', clusterOptions)) }}
        />
      ),
    },
    {
      id: 'transferRole',
      header: 'Role',
      enableSorting: false,
      meta: { system: true, minWidth: 'md' },
      cell: ({ row }) => !selection.has(row.original.id) ? <Text tone="subtle">-</Text> : (
        <Select
          id={`ddlTransferRole${String(row.original.id)}`}
          label={`Role Of ${personName(row.original)}`}
          hideLabel
          compact
          clearable={false}
          options={roleChoices(selection, row.original, roleOptions)}
          value={selection.get(row.original.id)?.roleName ?? row.original.roleName}
          onChange={(next) => { onSelectionChange(withTransferRole(selection, row.original, next ?? '')) }}
        />
      ),
    },
  ], [kind, parishOptions, clusterOptions, roleOptions, selection, onSelectionChange])
  //#endregion

  //#region Render
  return (
    <DataTable
      id={`tblClergy${toPascalCase(kind)}`}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.id)}
      exportFileName={`clergy-assignments-${kind}`}
      emptyTitle="No Priests Found"
      emptyDescription="Try a different search."
    />
  )
  //#endregion
}
