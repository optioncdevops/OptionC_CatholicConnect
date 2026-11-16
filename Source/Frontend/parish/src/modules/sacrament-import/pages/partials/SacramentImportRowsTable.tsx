import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, type TableState } from '@app/components/dataTable'
import { Stack, Text } from '@app/components/layout'
import { joinFilled } from '@app/utilities/valueConvert'
import type { ImportRowFilter, SacramentImportRegister, SacramentImportRow } from '../../types/SacramentImport.types'

interface SacramentImportRowsTableProps {
  register: SacramentImportRegister
  filter: ImportRowFilter
  /** Show the code column (the parish types its codes). */
  showCode: boolean
  rows: SacramentImportRow[]
  total: number
  loading: boolean
  state: TableState
  onStateChange: (state: TableState) => void
}

/**
 * One page of the pending rows of a register upload as typed in the file (bound on the server): the row number, the person (the groom and the bride for
 * matrimony), the date, and for the rows with an error each message.
 */
export function SacramentImportRowsTable({ register, filter, showCode, rows, total, loading, state, onStateChange }: SacramentImportRowsTableProps) {
  //#region Columns
  const isMatrimony = register.key === 'matrimony'
  const columns = useMemo<ColumnDef<SacramentImportRow>[]>(() => [
    { id: 'rowNo', header: 'Row', accessorKey: 'rowNo' },
    ...(showCode ? [{ id: 'code', header: register.codeLabel, accessorFn: (row: SacramentImportRow) => row.code ?? '-', enableSorting: false }] : []),
    { id: 'memberCode', header: isMatrimony ? 'Groom Member Id' : 'Member Id', accessorFn: (row) => row.memberCode ?? '-', enableSorting: false },
    { id: 'name', header: isMatrimony ? 'Bridegroom' : 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) || '-', enableSorting: false },
    ...(isMatrimony
      ? [
          { id: 'spouseMemberCode', header: 'Bride Member Id', accessorFn: (row: SacramentImportRow) => row.spouseMemberCode ?? '-', enableSorting: false },
          { id: 'spouseName', header: 'Bride', accessorFn: (row: SacramentImportRow) => joinFilled([row.spouseLastName, row.spouseFirstName]) || '-', enableSorting: false },
        ]
      : []),
    { id: 'sacramentDate', header: 'Date', accessorFn: (row) => row.sacramentDate ?? '-', enableSorting: false },
    { id: 'place', header: 'Place', accessorFn: (row) => row.place ?? '-', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorFn: (row) => row.ministerName ?? '-', enableSorting: false },
    ...(filter === 'errors'
      ? [{
          id: 'errors', header: 'Errors', enableSorting: false, accessorFn: (row: SacramentImportRow) => row.errors.join(' '),
          cell: ({ row }: { row: { original: SacramentImportRow } }) => (
            <Stack gap={1}>
              {row.original.errors.map((message) => <Text key={message} tone="danger">{message}</Text>)}
            </Stack>
          ),
        }]
      : []),
  ], [filter, showCode, register.codeLabel, isMatrimony])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id={filter === 'errors' ? 'tblSacramentImportErrors' : 'tblSacramentImportValid'}
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.rowNo)}
      loading={loading}
      searchPlaceholder="Search by name or member id"
      emptyTitle={filter === 'errors' ? 'No Rows With Errors' : 'No Rows To Import'}
      server={{ total, state, onStateChange }}
    />
  )
  //#endregion
}
