import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Alert, Modal, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useHealthClergyAssignments } from '../../hooks/useHealthDashboard'
import type { ClergyAssignmentRow, HealthPeriod } from '../../types/HealthDashboard.types'

export interface ClergyAssignmentsModalProps {
  personId: number | undefined
  personName: string | null
  period: HealthPeriod
  pageTitle: string
  onClose: () => void
}

/** The assignment history of one clergy member (current and former postings that overlap the selected period). */
export function ClergyAssignmentsModal({ personId, personName, period, pageTitle, onClose }: ClergyAssignmentsModalProps) {
  //#region Hooks
  const assignments = useHealthClergyAssignments(personId, period)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ClergyAssignmentRow>[]>(() => [
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    { id: 'role', header: 'Role', accessorKey: 'role' },
    { id: 'from', header: 'From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'to', header: 'To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : 'Ongoing') },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgClergyAssignments" open={personId !== undefined} onClose={onClose} title={`Assignment History - ${personName ?? 'Clergy Member'}`} size="lg">
      {assignments.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(assignments.error)}</Alert> : null}
      {assignments.isLoading ? <PageSpinner /> : (
        <DataTable id="tblClergyAssignments" level="secondary" embedded columns={columns} data={assignments.data ?? []} searchable={false} hidePrint columnMenu={false} initialPageSize={6} emptyTitle="No Assignments In This Period" />
      )}
    </Modal>
  )
  //#endregion
}
