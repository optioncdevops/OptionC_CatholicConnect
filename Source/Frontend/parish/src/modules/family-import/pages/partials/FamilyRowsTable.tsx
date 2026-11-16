import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, type TableState } from '@app/components/dataTable'
import { joinFilled } from '@app/utilities/valueConvert'
import type { FamilyImportFamilyRow } from '../../types/FamilyImport.types'
import { ImportErrorList } from './ImportErrorList'

interface FamilyRowsTableProps {
  withErrors: boolean
  /** Show the Family Id column (the parish types its codes). */
  showCode: boolean
  rows: FamilyImportFamilyRow[]
  total: number
  loading: boolean
  state: TableState
  onStateChange: (state: TableState) => void
}

/** One page of the pending family rows as typed in the file (bound on the server), with each message for the rows with an error. */
export function FamilyRowsTable({ withErrors, showCode, rows, total, loading, state, onStateChange }: FamilyRowsTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<FamilyImportFamilyRow>[]>(() => [
    { id: 'rowNo', header: 'Row', accessorKey: 'rowNo' },
    { id: 'familyRef', header: 'Family Ref', accessorFn: (row) => row.familyRef ?? '-', enableSorting: false },
    ...(showCode ? [{ id: 'code', header: 'Family Id', accessorFn: (row: FamilyImportFamilyRow) => row.code ?? '-', enableSorting: false }] : []),
    { id: 'name', header: 'Family Name', accessorFn: (row) => row.name ?? '-', enableSorting: false },
    { id: 'homePhone', header: 'Home Phone', accessorFn: (row) => row.homePhone ?? '-', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-', enableSorting: false },
    { id: 'place', header: 'City And Country', accessorFn: (row) => joinFilled([row.city, row.state, row.country]) || '-', enableSorting: false },
    ...(withErrors
      ? [{ id: 'errors', header: 'Errors', enableSorting: false, accessorFn: (row: FamilyImportFamilyRow) => row.errors.join(' '), cell: ({ row }: { row: { original: FamilyImportFamilyRow } }) => <ImportErrorList errors={row.original.errors} /> }]
      : []),
  ], [withErrors, showCode])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id={withErrors ? 'tblFamilyImportFamilyErrors' : 'tblFamilyImportFamilies'}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.rowNo)}
      loading={loading}
      searchPlaceholder="Search by family name or family ref"
      emptyTitle={withErrors ? 'No Families With Errors' : 'No Families To Import'}
      server={{ total, state, onStateChange }}
    />
  )
  //#endregion
}
