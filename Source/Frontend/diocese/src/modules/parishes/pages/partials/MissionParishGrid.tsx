import { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import type { MissionParishLink } from '../../types/Parish.types'
import { PARISH_MISSION_PATHS } from '../../utils/parishUtils'

/**
 * The mission parishes of one parish (the legacy "Mission Parish Details" grid of the parish edit and profile pages). The list is small
 * and comes with the parish, so it is shown in client mode; a row opens the mission parish when the user may edit it.
 */
export function MissionParishGrid({ rows, canOpen }: { rows: MissionParishLink[]; canOpen: boolean }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MissionParishLink>[]>(() => [
    { id: 'name', header: 'Mission Parish Name', accessorKey: 'name' },
    { id: 'code', header: 'Mission Parish Id', accessorKey: 'code' },
    { id: 'patron', header: 'Mission Parish Patron', accessorKey: 'patron' },
    { id: 'city', header: 'City', accessorKey: 'city' },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable level="secondary"
      id="tblMissionParishLinks"
      columns={columns}
      data={rows}
      getRowId={(row) => String(row.id)}
      searchable={false}
      onRowClick={canOpen ? (row) => { void navigate(PARISH_MISSION_PATHS.edit, { state: { id: row.id } }) } : undefined}
      emptyTitle="No Mission Parishes"
      emptyDescription="This parish has no mission parishes yet."
    />
  )
  //#endregion
}
