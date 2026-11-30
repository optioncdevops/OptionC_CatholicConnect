import { useEffect, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Save, X } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { useSetYearLevels } from '../../hooks/useFormation'
import type { FormationAnswer, FormationRow, YearLevelChange } from '../../types/Formation.types'
import { nextYearLevels, yearLevelOptions } from '../../utils/formationUtils'

/** Start New Academic Year (Admin): the next year level of every active seminarian is proposed from Settings and can be changed before saving. */
export function NewYearModal({ open, rows, answer, onClose }: { open: boolean; rows: FormationRow[]; answer: FormationAnswer | undefined; onClose: () => void }) {
  //#region Hooks
  const save = useSetYearLevels()
  //#endregion

  //#region States
  const [changes, setChanges] = useState<YearLevelChange[]>([])
  //#endregion

  //#region Effects
  useEffect(() => { if (open) setChanges(nextYearLevels(rows, answer)) }, [open, rows, answer])
  //#endregion

  //#region Handlers
  const handleSave = () => {
    save.mutate(changes, {
      onSuccess: (result) => { notify.result('Formation', result); onClose() },
      onError: (e) => { notify.failure('Formation', e) },
    })
  }
  const setLevel = (seminarianId: number, yearLevel: string | null) => {
    setChanges((current) => current.map((change) => (change.seminarianId === seminarianId ? { ...change, yearLevel: yearLevel ?? change.yearLevel } : change)))
  }
  //#endregion

  //#region Columns
  const rowOf = (id: number) => rows.find((row) => row.id === id)
  const columns: ColumnDef<YearLevelChange>[] = [
    { id: 'name', header: 'Seminarian', accessorFn: (change) => rowOf(change.seminarianId)?.name ?? '-', cell: ({ row }) => <Text weight="semibold">{rowOf(row.original.seminarianId)?.name ?? '-'}</Text> },
    { id: 'stage', header: 'Stage', accessorFn: (change) => rowOf(change.seminarianId)?.stage ?? '-' },
    { id: 'current', header: 'Current Year Level', accessorFn: (change) => rowOf(change.seminarianId)?.yearLevel ?? '-' },
    {
      id: 'next',
      header: 'New Year Level',
      enableSorting: false,
      cell: ({ row }) => (
        <Select id={`ddlNewYearLevel${String(row.original.seminarianId)}`} label="New Year Level" hideLabel compact clearable={false} searchable={false} placeholder="Select year level"
          options={yearLevelOptions(answer, rowOf(row.original.seminarianId)?.stage)} value={row.original.yearLevel} onChange={(value) => { setLevel(row.original.seminarianId, value) }} />
      ),
    },
  ]
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgNewAcademicYear"
      open={open}
      onClose={onClose}
      title="Start New Academic Year"
      description="Each active seminarian moves to the next year level of his stage. Change any line before saving."
      size="xl"
      footer={(
        <>
          <Button id="btnSaveNewYear" startIcon={<Icon as={Save} />} loading={save.isPending} disabled={changes.length === 0} onClick={handleSave}>Save</Button>
          <Button id="btnCancelNewYear" variant="outline" startIcon={<Icon as={X} />} disabled={save.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Alert tone="info" title="Stages Do Not Change Here">A new stage needs a proposal and an approval.</Alert>
        <DataTable id="tblNewAcademicYear" columns={columns} data={changes} getRowId={(change) => String(change.seminarianId)} searchable={false} columnMenu={false} hidePrint level="secondary" emptyTitle="No Active Seminarians" />
      </Stack>
    </Modal>
  )
  //#endregion
}
