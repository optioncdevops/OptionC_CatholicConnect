import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { FormSection } from '@app/components/formControls'
import { formatDate } from '@app/utilities/dateFormat'
import type { PriestHistory } from '../../types/Priest.types'
import { priestRoleText } from '../../utils/priestUtils'

export interface PriestHistoryTabProps {
  rows: readonly PriestHistory[]
}

/** The History tab of the pastor form: the postings of the pastor, newest first (read only; a posting is made by adding the pastor or by Pastor Transfer). */
export function PriestHistoryTab({ rows }: PriestHistoryTabProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<PriestHistory>[]>(() => [
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
    { id: 'clusterName', header: 'Cluster', accessorFn: (posting) => posting.clusterName ?? '-' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (posting) => formatDate(posting.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (posting) => (posting.dateTo ? formatDate(posting.dateTo) : 'Present') },
    { id: 'roleName', header: 'Assignments', accessorFn: priestRoleText },
    { id: 'experienceText', header: 'Experience', accessorKey: 'experienceText' },
  ], [])
  //#endregion

  //#region Render
  return (
    <FormSection level="secondary" id="sectionHistoryRows" title="History">
      <DataTable level="tertiary" id="tblPriestHistory" columns={columns} data={[...rows]} getRowId={(posting) => String(posting.id)} searchable={false} columnMenu={false} emptyTitle="No History Found" />
    </FormSection>
  )
  //#endregion
}
