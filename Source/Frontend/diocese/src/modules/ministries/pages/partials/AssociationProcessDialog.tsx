import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { FormTextField, FormTextarea } from '@app/components/form'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import type { AssociationProcess, AssociationProcessFormValues } from '../../types/Ministry.types'
import { MINISTRY_FIELD_LIMITS, processSchema } from '../../validators/Ministry.validator'

export interface AssociationProcessDialogProps {
  /** The process being edited, or undefined for a new one. */
  process: AssociationProcess | undefined
  saving: boolean
  onSave: (values: AssociationProcessFormValues) => void
  onClose: () => void
}

/** The dialog of one association process (legacy "Add Association Process" modal). It is mounted only while open, so it always starts from the process being edited. */
export function AssociationProcessDialog({ process, saving, onSave, onClose }: AssociationProcessDialogProps) {
  const { control, handleSubmit } = useForm<AssociationProcessFormValues>({
    resolver: zodResolver(processSchema),
    defaultValues: { title: process?.title ?? '', description: process?.description ?? '' },
  })
  const submit = handleSubmit(onSave)

  return (
    <Modal
      id="dlgAssociationProcess"
      open
      onClose={onClose}
      title={process ? 'Edit Association Process' : 'Add Association Process'}
      footer={(
        <>
          <Button id="btnCancelAssociationProcess" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
          <Button id="btnSaveAssociationProcess" variant="primary" startIcon={<Icon as={Save} />} loading={saving} onClick={() => { void submit() }}>Save</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormTextField id="txtProcessTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={MINISTRY_FIELD_LIMITS.processTitle} />
        <FormTextarea id="txtaProcessDescription" control={control} name="description" label="Description" required placeholder="Enter description" rows={6} maxLength={MINISTRY_FIELD_LIMITS.processDescription} />
      </Stack>
    </Modal>
  )
}
