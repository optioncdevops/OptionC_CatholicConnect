import { useEffect } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, IconButton, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { FieldOption } from '@app/components/formControls'
import type { FormFieldDialogValues, FormFieldRow } from '../../types/DocumentLibrary.types'
import { emptyFormField, startingOptions, toFormFieldDialogValues, toFormFieldRow } from '../../utils/documentLibraryUtils'
import { DOCUMENT_FORM_LIMITS, documentFormFieldSchema, isChoiceFormFieldType } from '../../validators/DocumentLibrary.validator'

export interface FormFieldModalProps {
  /** The row to edit; undefined for an add. */
  row?: FormFieldRow
  /** The field type choices (the lookup of the API). */
  fieldTypes: readonly FieldOption[]
  pageTitle: string
  /** Save: the field row (kept in the editor until the form is saved). */
  onSave: (row: FormFieldRow) => void
  onClose: () => void
}

/**
 * "Add Field" / "Edit Field" of the form editor: the label, the type (locked when the field already has answers), Required, Active, a help text and, for a choice
 * field, its options (2 to 20, in their order). Save puts the field in the editor; nothing is sent until the editor is saved.
 */
export function FormFieldModal({ row, fieldTypes, pageTitle, onSave, onClose }: FormFieldModalProps) {
  //#region Form
  const { control, handleSubmit, getValues, setValue } = useForm<FormFieldDialogValues>({
    resolver: zodResolver(documentFormFieldSchema),
    defaultValues: row ? toFormFieldDialogValues(row) : emptyFormField(),
  })
  const { fields: options, append, remove } = useFieldArray({ control, name: 'options', keyName: 'key' })
  const fieldType = useWatch({ control, name: 'fieldType' })
  const isChoice = isChoiceFormFieldType(fieldType)
  const typeLocked = row?.hasAnswers ?? false
  //#endregion

  //#region Effects
  // A field that becomes a choice starts with two empty options.
  useEffect(() => {
    if (isChoice && getValues('options').length === 0) setValue('options', startingOptions())
  }, [isChoice, getValues, setValue])
  //#endregion

  //#region Handlers
  const onValid = (values: FormFieldDialogValues) => { onSave(toFormFieldRow(values, row)) }
  const onInvalid = (errors: FieldErrors<FormFieldDialogValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFormField" open onClose={onClose} title={row ? 'Edit Field' : 'Add Field'} size="lg">
      <Form id="formFormField" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtFieldLabel" name="label" label="Label" required autoFocus placeholder="Enter label" maxLength={DOCUMENT_FORM_LIMITS.label} />
          <FormSelect
            control={control}
            id="ddlFieldType"
            name="fieldType"
            label="Field Type"
            required
            placeholder="Select field type"
            options={fieldTypes}
            searchable={false}
            clearable={false}
            disabled={typeLocked}
            hint={typeLocked ? 'This field has answers, so its type cannot change.' : undefined}
          />
          <FormSwitch control={control} id="chkFieldRequired" name="isRequired" label="Required" description="Parishioners must answer this field." />
          <FormSwitch control={control} id="chkFieldActive" name="isActive" label="Active" description="An inactive field is hidden from the form; its answers are kept." />
        </FormGrid>
        <FormTextarea control={control} id="txtaFieldHelpText" name="helpText" label="Help Text" placeholder="Enter help text" rows={2} maxLength={DOCUMENT_FORM_LIMITS.helpText} showCount />
        <Show when={isChoice}>
          <FormSection level="secondary" id="sectionFieldOptions" title="Options" description={`Between ${String(DOCUMENT_FORM_LIMITS.optionsMin)} and ${String(DOCUMENT_FORM_LIMITS.optionsMax)} different options, in the order they are shown.`}>
            <Stack gap={3}>
              {options.map((option, index) => (
                <Row key={option.key} align="end">
                  <FormTextField control={control} id={`txtFieldOption${String(index + 1)}`} name={`options.${index}.text`} label={`Option ${String(index + 1)}`} required placeholder="Enter option" maxLength={DOCUMENT_FORM_LIMITS.option} />
                  <IconButton id={`ibtnRemoveFieldOption${String(index + 1)}`} label="Remove Option" tone="danger" icon={<Icon as={Trash2} />} disabled={options.length <= DOCUMENT_FORM_LIMITS.optionsMin} onClick={() => { remove(index) }} />
                </Row>
              ))}
              <Row>
                <Button id="btnAddFieldOption" variant="outline" startIcon={<Icon as={Plus} />} disabled={options.length >= DOCUMENT_FORM_LIMITS.optionsMax} onClick={() => { append({ text: '' }) }}>Add Option</Button>
              </Row>
            </Stack>
          </FormSection>
        </Show>
        <FormRequiredNote id="txtFormFieldRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveFormField" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelFormField" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
