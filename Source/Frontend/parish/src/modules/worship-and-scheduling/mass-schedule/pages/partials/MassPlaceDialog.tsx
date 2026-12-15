import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateMassPlace, useSaveMassPlace } from '../../hooks/useMassSchedule'
import type { MassPlace, MassPlaceFormValues } from '../../types/MassSchedule.types'
import { MASS_SCHEDULE_FIELD_LIMITS, massPlaceSchema } from '../../validators/MassSchedule.validator'

export interface MassPlaceDialogProps {
  open: boolean
  /** The place to rename; undefined for an add. */
  place?: MassPlace
  pageTitle: string
  /** Called with the id of a new place once the place lists are fetched again (the + of the Add Time dialog selects it); given, the dialog only adds and leaves the schedule being edited as it is. */
  onSaved?: (id: number) => void
  onClose: () => void
}

/** "Add Place" / "Edit Place" (legacy place dialog of the schedule page): the name, unique in the parish, saved at once. */
export function MassPlaceDialog({ open, place, pageTitle, onSaved, onClose }: MassPlaceDialogProps) {
  //#region Hooks
  const save = useSaveMassPlace()
  const create = useCreateMassPlace()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MassPlaceFormValues>({ resolver: zodResolver(massPlaceSchema), defaultValues: { name: place?.name ?? '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: MassPlaceFormValues) => {
    try {
      const name = values.name.trim()
      const result = onSaved === undefined ? await save.mutateAsync({ id: place?.id ?? 0, name }) : await create.mutateAsync(name)
      notify.result(pageTitle, result)
      if (result.data !== null) onSaved?.(result.data)
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<MassPlaceFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMassPlace" open={open} onClose={onClose} title={place ? 'Edit Place' : 'Add Place'}>
      <Form id="formMassPlace" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtPlaceName" name="name" label="Place Name" required autoFocus placeholder="Enter place name" maxLength={MASS_SCHEDULE_FIELD_LIMITS.placeName} />
        <FormRequiredNote id="txtPlaceRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSavePlace" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPlace" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}