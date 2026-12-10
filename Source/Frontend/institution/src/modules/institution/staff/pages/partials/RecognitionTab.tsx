import { useMemo, useState } from 'react'
import { Award, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteStaffRecognition, useServiceRecord, useStaffRecognitions } from '../../hooks/useStaffTracking'
import type { StaffRecognitionRow, StaffRecognitionTarget } from '../../types/StaffTracking.types'
import { toRecognitionQuery } from '../../utils/staffTrackingUtils'
import { StaffRecognitionModal } from './StaffRecognitionModal'

export interface RecognitionTabProps {
  staffId: number
  pageTitle: string
  canWrite: boolean
}

/**
 * The Recognition tab of Staff Details (feature 3, IN5-6): the person's awards, paged on the server, and the milestones of 5, 10 and 25 years of service the person has
 * reached without an award; the Admin confirms one by saving it as an award.
 */
export function RecognitionTab({ staffId, pageTitle, canWrite }: RecognitionTabProps) {
  //#region Hooks
  const record = useServiceRecord(staffId)
  const remove = useDeleteStaffRecognition()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [target, setTarget] = useState<StaffRecognitionTarget>()
  const [toDelete, setToDelete] = useState<StaffRecognitionRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useStaffRecognitions(toRecognitionQuery(state, staffId))
  const milestones = record.data?.milestones ?? []
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StaffRecognitionRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'awardedBy', header: 'Awarded By', accessorFn: (row) => row.awardedBy ?? '-', enableSorting: false },
    { id: 'awardedOn', header: 'Awarded On', accessorFn: (row) => formatDate(row.awardedOn) },
    { id: 'milestone', header: 'Milestone', accessorFn: (row) => (row.milestoneYears ? `${intToText(row.milestoneYears)} Years` : '-'), enableSorting: false },
    actionsColumn<StaffRecognitionRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditRecognition', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setTarget({ id: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteRecognition', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={record.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(record.error)}</Alert>
      </Show>
      <Show when={milestones.length > 0}>
        <SecondaryCard>
          <Stack gap={3}>
            <Text id="txtMilestoneHint" tone="muted">This person has reached a milestone of service without an award.</Text>
            <Row gap={2} wrap>
              {milestones.map((milestone) => (
                <Button
                  key={milestone.milestoneYears}
                  id={`btnConfirmMilestone${intToText(milestone.milestoneYears)}`}
                  variant="outline"
                  startIcon={<Icon as={Award} />}
                  disabled={!canWrite}
                  onClick={() => { setTarget({ milestone }) }}
                >
                  {milestone.title}
                </Button>
              ))}
            </Row>
          </Stack>
        </SecondaryCard>
      </Show>
      <Show when={canWrite}>
        <Row gap={2} justify="end">
          <Button id="btnAddRecognition" startIcon={<Icon as={Plus} />} onClick={() => { setTarget({}) }}>Add Recognition</Button>
        </Row>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblStaffRecognitions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        columnMenu={false}
        emptyTitle="No Recognition"
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StaffRecognitionModal target={target} staffId={staffId} pageTitle={pageTitle} onClose={() => { setTarget(undefined) }} />
      <ConfirmDialog
        id="dlgDeleteRecognition"
        open={toDelete !== null}
        title="Delete Recognition"
        message="Are you sure to delete this recognition? This cannot be undone."
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
