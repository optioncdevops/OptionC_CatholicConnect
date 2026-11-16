import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, type TableState } from '@app/components/dataTable'
import { joinFilled } from '@app/utilities/valueConvert'
import type { FamilyImportMemberRow } from '../../types/FamilyImport.types'
import { ImportErrorList } from './ImportErrorList'

interface MemberRowsTableProps {
  withErrors: boolean
  /** Show the Member Id column (the parish types its codes). */
  showCode: boolean
  rows: FamilyImportMemberRow[]
  total: number
  loading: boolean
  state: TableState
  onStateChange: (state: TableState) => void
}

/** One page of the pending member rows as typed in the file (bound on the server), with each message for the rows with an error. */
export function MemberRowsTable({ withErrors, showCode, rows, total, loading, state, onStateChange }: MemberRowsTableProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<FamilyImportMemberRow>[]>(() => [
    { id: 'rowNo', header: 'Row', accessorKey: 'rowNo' },
    { id: 'familyRef', header: 'Family Ref', accessorFn: (row) => row.familyRef ?? '-', enableSorting: false },
    ...(showCode ? [{ id: 'code', header: 'Member Id', accessorFn: (row: FamilyImportMemberRow) => row.code ?? '-', enableSorting: false }] : []),
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) || '-', enableSorting: false },
    { id: 'isHead', header: 'Head Of The Family', accessorFn: (row) => row.isHead ?? '-', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => row.dateOfBirth ?? '-', enableSorting: false },
    { id: 'relationship', header: 'Relationship', accessorFn: (row) => row.relationship ?? '-', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '-', enableSorting: false },
    { id: 'signIn', header: 'Sign-In Email', accessorFn: (row) => row.loginEmail ?? '-', enableSorting: false },
    ...(withErrors
      ? [{ id: 'errors', header: 'Errors', enableSorting: false, accessorFn: (row: FamilyImportMemberRow) => row.errors.join(' '), cell: ({ row }: { row: { original: FamilyImportMemberRow } }) => <ImportErrorList errors={row.original.errors} /> }]
      : []),
  ], [withErrors, showCode])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id={withErrors ? 'tblFamilyImportMemberErrors' : 'tblFamilyImportMembers'}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.rowNo)}
      loading={loading}
      searchPlaceholder="Search by name or family ref"
      emptyTitle={withErrors ? 'No Members With Errors' : 'No Members To Import'}
      server={{ total, state, onStateChange }}
    />
  )
  //#endregion
}
