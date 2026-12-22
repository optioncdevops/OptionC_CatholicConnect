import { useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSwitch, FormTextField, FormTextarea, FormSpan } from '@app/components/formControls'
import { FilterAction, Row, Stack } from '@app/components/layout'
import { Alert, Button, Icon, IconButton, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useReadingPlan, useSaveReadingPlan } from '../../hooks/usePrayerContent'
import type { ReadingPlanFormValues, ReadingPlanRow } from '../../types/PrayerContent.types'
import { emptyReadingPlan, toReadingPlanFormValues, toReadingPlanInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, PRAYER_CONTENT_RANGE_LIMITS, readingPlanSchema } from '../../validators/PrayerContent.validator'

interface ReadingPlanModalProps {
  pageTitle: string
  /** The plan to edit; none adds a new one. */
  row: ReadingPlanRow | null
  onClose: () => void
}

interface ReadingPlanFormProps {
  pageTitle: string
  id: number
  initial: ReadingPlanFormValues
  onClose: () => void
}

/** The form of a reading plan: the plan data and its passages in reading order. */
function ReadingPlanForm({ pageTitle, id, initial, onClose }: ReadingPlanFormProps) {
  //#region Hooks
  const save = useSaveReadingPlan()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ReadingPlanFormValues>({ resolver: zodResolver(readingPlanSchema), defaultValues: initial })
  const { fields, append, remove } = useFieldArray({ control, name: 'items', keyName: 'key' })
  //#endregion

  //#region Handlers
  const handleValid = async (v: ReadingPlanFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toReadingPlanInput(id, v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ReadingPlanFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formReadingPlan" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
      <FormRequiredNote id="txtReadingPlanRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormSpan span="full">
          <FormTextField control={control} id="txtReadingPlanTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.planTitle} />
        </FormSpan>
        <FormSpan span="full">
          <FormTextarea control={control} id="txtaReadingPlanDescription" name="description" label="Description" placeholder="Enter description" rows={2} maxLength={PRAYER_CONTENT_FIELD_LIMITS.planDescription} showCount />
        </FormSpan>
        <FormTextField control={control} id="dtpReadingPlanStartDate" name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
        <FormTextField control={control} id="dtpReadingPlanEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" />
        <FormSpan span="full">
          <FormSwitch control={control} id="chkReadingPlanActive" name="isActive" label="Active" />
        </FormSpan>
        <FormSpan span="full">
          <Stack gap={3}>
            {fields.map((field, index) => (
              <Row key={field.key} align="end" gap={2}>
                <FormTextField control={control} id={`txtPlanReference${index + 1}`} name={`items.${index}.reference`} label={`Passage ${index + 1}`} required placeholder="Enter reference (Luke 1:26-38)" maxLength={PRAYER_CONTENT_FIELD_LIMITS.readingReference} />
                <FormTextField control={control} id={`txtPlanPassageTitle${index + 1}`} name={`items.${index}.title`} label="Passage Title" placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.planItemTitle} />
                <FilterAction><IconButton id={`ibtnRemovePassage${index + 1}`} label="Remove Passage" tone="danger" icon={<Icon as={Trash2} />} disabled={fields.length <= PRAYER_CONTENT_RANGE_LIMITS.planMinItems} onClick={() => { remove(index) }} /></FilterAction>
              </Row>
            ))}
            <Row>
              <Button id="btnAddPassage" variant="outline" startIcon={<Icon as={Plus} />} disabled={fields.length >= PRAYER_CONTENT_RANGE_LIMITS.planMaxItems} onClick={() => { append({ reference: '', title: '' }) }}>Add Passage</Button>
            </Row>
          </Stack>
        </FormSpan>
      </FormGrid>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveReadingPlan" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelReadingPlan" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** The Add and Edit dialog of a reading plan; an edit first loads the plan with its passages. */
export function ReadingPlanModal({ pageTitle, row, onClose }: ReadingPlanModalProps) {
  //#region Hooks
  const plan = useReadingPlan(row?.id ?? 0)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgReadingPlan" open onClose={onClose} title={row ? 'Edit Reading Plan' : 'Add Reading Plan'} size="xl">
      {row === null ? <ReadingPlanForm pageTitle={pageTitle} id={0} initial={emptyReadingPlan()} onClose={onClose} /> : null}
      {row !== null && plan.isLoading ? <PageSpinner /> : null}
      {row !== null && plan.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(plan.error)}</Alert> : null}
      {row !== null && plan.data ? <ReadingPlanForm pageTitle={pageTitle} id={row.id} initial={toReadingPlanFormValues(plan.data)} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
