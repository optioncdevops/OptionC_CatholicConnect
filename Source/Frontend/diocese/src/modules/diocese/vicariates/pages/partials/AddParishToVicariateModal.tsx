import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { useAddParishesToVicariate, useVicariateParishOptions } from '../../hooks/useVicariates'
import type { VicariateParishOption } from '../../types/Vicariate.types'
import { parishPastorName, toVicariateParishInput } from '../../utils/vicariateUtils'

export interface AddParishToVicariateModalProps {
  vicariateId: number
  /** The page title, the title of the toasts. */
  title: string
  onClose: () => void
}

/**
 * The "Add Parish To The Vicariate" dialog: the parishes of the diocese that have no vicariate yet (with their pastor and city), searched in the dialog;
 * the ticked parishes are mapped to the vicariate on Save. A parish already in another vicariate is not offered and stays where it is. It closes after a successful save and stays open on a refusal.
 */
export function AddParishToVicariateModal({ vicariateId, title, onClose }: AddParishToVicariateModalProps) {
  //#region Hooks
  const options = useVicariateParishOptions(vicariateId, true)
  const save = useAddParishesToVicariate()
  //#endregion

  //#region States
  const [chosen, setChosen] = useState<VicariateParishOption[]>([])
  //#endregion

  //#region Handlers
  const handleSave = () => {
    save.mutate(toVicariateParishInput(vicariateId, chosen), {
      onSuccess: (result) => { notify.result(title, result); onClose() },
      onError: (e) => { notify.failure(title, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<VicariateParishOption>[]>(() => [
    { id: 'name', header: 'Parish Name', accessorKey: 'name' },
    { id: 'code', header: 'Parish Id', accessorKey: 'code' },
    { id: 'pastorName', header: 'Pastor Name', accessorFn: (parish) => parishPastorName(parish) },
    { id: 'city', header: 'City', accessorKey: 'city' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAddParishToVicariate"
      open
      onClose={onClose}
      title="Add Parish To The Vicariate"
      description="Tick the parishes to add to this vicariate. Only parishes that have no vicariate are listed."
      size="2xl"
      footer={(
        <>
          <Button id="btnSaveVicariateParishes" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} disabled={chosen.length === 0} onClick={handleSave}>Save</Button>
          <Button id="btnCancelVicariateParishes" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtVicariateParishesChosen" tone="muted">{`${String(chosen.length)} Selected`}</Text>
        <DataTable level="secondary"
          id="tblVicariateParishOptions"
          columns={columns}
          data={options.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={options.isLoading || options.isFetching}
          selectable
          onSelectionChange={setChosen}
          columnMenu={false}
          fitDialog
          error={options.error ? errorMessage(options.error) : undefined}
          onRetry={() => { void options.refetch() }}
          emptyTitle="No Parishes To Add"
          emptyDescription="Every parish of the diocese already belongs to a vicariate."
        />
      </Stack>
    </Modal>
  )
  //#endregion
}
