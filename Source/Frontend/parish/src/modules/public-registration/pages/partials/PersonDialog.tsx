import { useMemo } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormRequiredNote } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { PersonFormValues } from '../../types/PublicRegistration.types'
import { emptyPerson } from '../../utils/publicRegistrationUtils'
import { personSchema } from '../../validators/PublicRegistration.validator'
import { PersonFields, type PersonFieldOptions } from './PersonFields'

export interface PersonDialogProps {
  open: boolean
  /** The values of the person being edited; undefined for a new one. */
  initial?: PersonFormValues
  /** True when another person of the family is already the head. */
  headTaken: boolean
  options: PersonFieldOptions
  pageTitle: string
  /** Called with the valid values; the family form keeps the list and sends it with the family. */
  onSave: (values: PersonFormValues) => void
  onClose: () => void
}

/** "Add Member" / "Edit Member" of the family registration (legacy dialog): the profile of one person; no API call, the family form sends the list. */
export function PersonDialog({ open, initial, headTaken, options, pageTitle, onSave, onClose }: PersonDialogProps) {
  //#region Form
  const schema = useMemo(() => personSchema(false, headTaken), [headTaken])
  const { control, handleSubmit } = useForm<PersonFormValues>({ resolver: zodResolver(schema), defaultValues: initial ?? emptyPerson() })
  //#endregion

  //#region Handlers
  const onValid = (values: PersonFormValues) => {
    onSave(values)
    onClose()
  }

  const onInvalid = (errors: FieldErrors<PersonFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRegistrationPerson" open={open} onClose={onClose} title={initial ? 'Edit Member' : 'Add Member'} size="lg">
      <Form id="formRegistrationPerson" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} errorTitle={pageTitle}>
        <FormRequiredNote id="txtPersonRequiredNote" placement="inline" />
        <PersonFields control={control} options={options} emailRequired={false} />
        <FormCheckbox control={control} id="chkIsHead" name="isHead" label="Head Of The Family" hint="At most one member is the head; the first member becomes the head when none is chosen." />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveRegistrationPerson" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelRegistrationPerson" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
