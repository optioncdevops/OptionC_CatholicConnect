import { useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Check, X } from '@app/components/icons/fontAwesome'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveAssignment } from '../../hooks/useClergyAssignments'
import type { ClergyPerson, PostAssignment, PostAssignmentFormValues, PostTabKey } from '../../types/ClergyAssignment.types'
import { POST_TAB_CONFIG, emptyAssignmentForm, isRefused, parishPostWarning, personChoices, placeChoices, toAssignmentForm, toAssignmentInput, toNameOptions } from '../../utils/clergyAssignmentUtils'
import { CLERGY_FIELD_LIMITS, postAssignmentSchema } from '../../validators/ClergyAssignment.validator'

export interface PostAssignmentModalProps {
  type: PostTabKey
  /** The assignment to edit; undefined for an add. */
  item?: PostAssignment
  people: ClergyPerson[]
  parishOptions: string[]
  pageTitle: string
  onClose: () => void
}

/**
 * The add and edit dialog of an assignment ("Assign To Institution", "Send For Study", "Add Outside Clergy", "Assign To Office"): the priest (or, for the outside clergy,
 * the name and home diocese), the place, the role, the dates, the letter of good standing, and whether the priest keeps his parish post, with a warning when he leaves it.
 */
export function PostAssignmentModal({ type, item, people, parishOptions, pageTitle, onClose }: PostAssignmentModalProps) {
  //#region Hooks
  const save = useSaveAssignment()
  //#endregion

  //#region Form
  const isEdit = item !== undefined
  const config = POST_TAB_CONFIG[type]
  const schema = useMemo(() => postAssignmentSchema(type, isEdit), [type, isEdit])
  const { control, handleSubmit } = useForm<PostAssignmentFormValues>({ resolver: zodResolver(schema), defaultValues: item ? toAssignmentForm(item) : emptyAssignmentForm(type) })
  const userId = useWatch({ control, name: 'userId' })
  const keepsPost = useWatch({ control, name: 'keepsPost' })
  //#endregion

  //#region Functions
  const warning = isEdit ? '' : parishPostWarning(people.find((person) => String(person.id) === userId), type, keepsPost)
  //#endregion

  //#region Handlers
  const onValid = (values: PostAssignmentFormValues) => {
    save.mutate(toAssignmentInput(type, values, item), {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        if (!isRefused(result)) onClose()
      },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<PostAssignmentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgAssignment" open onClose={onClose} title={item ? `Edit ${config.noun}` : config.add} size="lg">
      <Form id="formAssignment" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormRequiredNote id="txtAssignmentRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          {type === 'outside' ? (
            <>
              <FormTextField control={control} id="txtPerson" name="person" label="Priest Name" required autoFocus placeholder="Enter name" maxLength={CLERGY_FIELD_LIMITS.person} />
              <FormTextField control={control} id="txtHome" name="home" label="Home Diocese Or Order" required placeholder="Enter home diocese or order" maxLength={CLERGY_FIELD_LIMITS.home} />
            </>
          ) : (
            <FormSelect control={control} id="ddlPriest" name="userId" label="Priest" required disabled={isEdit} placeholder="Select priest" options={isEdit ? [{ value: String(item.userId), label: item.name }] : personChoices(people)} />
          )}
          <FormSelect control={control} id="ddlPlace" name="place" label={config.place} required placeholder={`Select ${config.place.toLowerCase()}`} options={placeChoices(type, parishOptions)} />
          <FormSelect control={control} id="ddlRole" name="role" label={config.role} required placeholder={`Select ${config.role.toLowerCase()}`} options={toNameOptions(config.roles)} />
          {type === 'study' && (
            <>
              <FormTextField control={control} id="txtCity" name="city" label="City" placeholder="Enter city" maxLength={CLERGY_FIELD_LIMITS.city} />
              <FormTextField control={control} id="txtCountry" name="country" label="Country" placeholder="Enter country" maxLength={CLERGY_FIELD_LIMITS.country} />
            </>
          )}
          <FormTextField control={control} id="dtpStart" name="start" type="date" label="Start Date" required placeholder="Select start date" />
          <FormTextField control={control} id="dtpEnd" name="expectedEnd" type="date" label={config.until} required={type === 'study' || type === 'outside'} placeholder="Select date" />
          {type === 'outside' && <FormTextField control={control} id="dtpStanding" name="goodStandingOn" type="date" label="Letter Of Good Standing Date" required placeholder="Select date" />}
          {(type === 'institution' || type === 'office') && !isEdit && <FormCheckbox control={control} id="chkKeepsPost" name="keepsPost" label="Keeps Current Parish Post" fieldAligned />}
        </FormGrid>
        <FormTextarea control={control} id="txtaNotes" name="notes" label="Notes" rows={2} placeholder="Enter notes" maxLength={CLERGY_FIELD_LIMITS.notes} />
        {warning !== '' && <Alert tone="warning" title="Parish Post Will End">{warning}</Alert>}
        <FormActions variant="inline">
          <Button id="btnSaveAssignment" type="submit" variant="primary" startIcon={<Icon as={Check} />} loading={save.isPending}>Save</Button>
          <Button id="btnCancelAssignment" variant="outline" startIcon={<Icon as={X} />} disabled={save.isPending} onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
