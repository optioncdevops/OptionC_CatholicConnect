import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField, QuickAddButton } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import type { MassLookup, MassTimeFormRow } from '../../types/MassSchedule.types'
import { emptyMassTimeRow, lookupOptions } from '../../utils/massScheduleUtils'
import { MASS_SCHEDULE_FIELD_LIMITS, massTimeRowSchema } from '../../validators/MassSchedule.validator'
import { MassPlaceDialog } from './MassPlaceDialog'

export interface MassTimeDialogProps {
  open: boolean
  /** The row to edit; undefined for an add. */
  row?: MassTimeFormRow
  places: MassLookup[]
  languages: MassLookup[]
  pageTitle: string
  /** The person may add places: the + beside Place opens Add Place and selects the new place. */
  canAddPlace: boolean
  onSave: (row: MassTimeFormRow) => void
  onClose: () => void
}

/** "Add Time" / "Edit Time" (legacy time row of the schedule form): the time, the place, the language and a note, kept in the form and saved with it. */
export function MassTimeDialog({ open, row, places, languages, pageTitle, canAddPlace, onSave, onClose }: MassTimeDialogProps) {
  //#region States
  const [placeOpen, setPlaceOpen] = useState(false)
  //#endregion

  //#region Form
  const schema = useMemo(() => massTimeRowSchema(), [])
  const { control, handleSubmit, setValue } = useForm<MassTimeFormRow>({ resolver: zodResolver(schema), defaultValues: row ?? emptyMassTimeRow() })
  const placeChoices = useMemo(() => lookupOptions(places), [places])
  const languageChoices = useMemo(() => lookupOptions(languages), [languages])
  //#endregion

  //#region Handlers
  const onValid = (values: MassTimeFormRow) => {
    onSave({
      ...values,
      note: values.note.trim(),
      placeName: placeChoices.find((choice) => choice.value === values.placeId)?.label ?? values.placeName,
      languageName: languageChoices.find((choice) => choice.value === values.languageId)?.label ?? values.languageName,
    })
  }

  const onInvalid = (errors: FieldErrors<MassTimeFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  /** The new place is in the refetched places: select it. */
  const placeSaved = (placeId: number) => {
    setValue('placeId', idToText(placeId), { shouldDirty: true, shouldValidate: true })
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMassTime" open={open} onClose={onClose} title={row ? 'Edit Time' : 'Add Time'}>
      <Form id="formMassTime" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtMassTime" name="startsAt" label="Time" type="time" required autoFocus placeholder="Enter time" />
        <FormSelect control={control} id="ddlMassPlace" name="placeId" label="Place" required placeholder="Select place" options={placeChoices}
          actionButton={canAddPlace ? <QuickAddButton id="ibtnAddMassPlace" label="Add Place" onClick={() => { setPlaceOpen(true) }} /> : undefined} />
        <FormSelect control={control} id="ddlMassLanguage" name="languageId" label="Language" required placeholder="Select language" options={languageChoices} />
        <FormTextField control={control} id="txtMassNote" name="note" label="Note" placeholder="Enter note" maxLength={MASS_SCHEDULE_FIELD_LIMITS.text} />
        <FormRequiredNote id="txtMassTimeRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveMassTime" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelMassTime" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
      {placeOpen && <MassPlaceDialog open pageTitle={pageTitle} onSaved={placeSaved} onClose={() => { setPlaceOpen(false) }} />}
    </Modal>
  )
  //#endregion
}