import { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { MissionParishLink } from '@app/types/parish'

/**
 * The mission parishes of one parish (the legacy "Mission Parish Details" grid of the parish edit and profile pages). The list is small
 * and comes with the parish, so it is shown in client mode; a row opens the mission parish when the user may edit it.
 */
export function MissionParishGrid({ rows, canOpen }: { rows: MissionParishLink[]; canOpen: boolean }) {
  const navigate = useNavigate()
  const columns = useMemo<ColumnDef<MissionParishLink>[]>(() => [
    { accessorKey: 'name', header: 'Mission Parish Name' },
    { accessorKey: 'code', header: 'Mission Parish Id' },
    { accessorKey: 'patron', header: 'Mission Parish Patron' },
    { accessorKey: 'city', header: 'City' },
  ], [])

  return (
    <DataTable
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.id)}
      searchable={false}
      onRowClick={canOpen ? (row) => { void navigate(`/mission-parishes/${String(row.id)}/edit`) } : undefined}
      emptyTitle="No mission parishes"
      emptyDescription="This parish has no mission parishes yet."
    />
  )
}
