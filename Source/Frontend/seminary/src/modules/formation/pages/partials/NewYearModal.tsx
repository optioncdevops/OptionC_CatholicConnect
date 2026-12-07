import { useEffect, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useFormation, useSaveYearLevels } from '../../hooks/useFormation'
import type { FormationLookups, YearLevelChange } from '../../types/Formation.types'
import { NEW_YEAR_QUERY, nextYearLevels, yearLevelOptions } from '../../utils/formationUtils'

/**
 * Start New Academic Year (Admin): the next year level of every active seminarian is proposed from Settings and can be changed before saving. The API
 * saves at most 100 changes at a time, so the first 100 seminarians by name are listed.
 */
export function NewYearModal({ open, lookups, onClose }: { open: boolean; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const save = useSaveYearLevels()
  const { data, isLoading, error } = useFormation(NEW_YEAR_QUERY, open)
  //#endregion

  //#region States
  const [changes, setChanges] = useState<YearLevelChange[]>([])
  //#endregion

  //#region Effects
  useEffect(() => { if (open) setChanges(nextYearLevels(data?.items ?? [], lookups)) }, [open, data, lookups])
  //#endregion

  //#region Handlers
  const handleSave = () => {
    save.mutate(changes, {
      onSuccess: (result) => { notify.result('Formation', result); onClose() },
      onError: (e) => { notify.failure('Formation', e) },
    })
  }
  const setLevel = (seminarianId: number, yearLevelId: string | null) => {
    const id = toPositiveInt(yearLevelId)
    setChanges((current) => current.map((change) => (change.seminarianId === seminarianId && id ? { ...change, yearLevelId: id } : change)))
  }
  //#endregion

  //#region Columns
  const rowOf = (id: number) => data?.items.find((row) => row.id === id)
  const columns: ColumnDef<YearLevelChange>[] = [
    { id: 'name', header: 'Seminarian', accessorFn: (change) => rowOf(change.seminarianId)?.name ?? '-', cell: ({ row }) => <Text weight="semibold">{rowOf(row.original.seminarianId)?.name ?? '-'}</Text> },
    { id: 'stage', header: 'Stage', accessorFn: (change) => rowOf(change.seminarianId)?.stageName ?? '-' },
    { id: 'current', header: 'Current Year Level', accessorFn: (change) => rowOf(change.seminarianId)?.yearLevel ?? '-' },
    {
      id: 'next',
      header: 'New Year Level',
      enableSorting: false,
      cell: ({ row }) => (
        <Select id={`ddlNewYearLevel${String(row.original.seminarianId)}`} label="New Year Level" hideLabel compact clearable={false} searchable={false} placeholder="Select year level"
          options={yearLevelOptions(lookups, rowOf(row.original.seminarianId)?.stageId)} value={String(row.original.yearLevelId)} onChange={(value) => { setLevel(row.original.seminarianId, value) }} />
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
        <DataTable
          id="tblNewAcademicYear" columns={columns} data={changes} getRowId={(change) => String(change.seminarianId)} loading={isLoading} error={error ? errorMessage(error) : undefined}
          searchable={false} columnMenu={false} hidePrint level="secondary" emptyTitle="No Active Seminarians"
        />
      </Stack>
    </Modal>
  )
  //#endregion
}
