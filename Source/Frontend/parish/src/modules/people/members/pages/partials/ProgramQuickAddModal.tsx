import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateMemberSupportData } from '../../hooks/useMembers'
import type { MemberLookupOption, MemberProgramQuickAddValues } from '../../types/Member.types'
import { MEMBER_QUICK_ADDS, toMemberProgramInput } from '../../utils/memberUtils'
import { MEMBER_FIELD_LIMITS, memberProgramQuickAddSchema } from '../../validators/Member.validator'

export interface ProgramQuickAddModalProps {
  /** The study levels of the parish (the Study Level select of the member form). */
  studyLevels: readonly MemberLookupOption[]
  /** The study level chosen on the member form, '' when none: the dialog starts with it. */
  studyLevelId: string
  /** The title of the page that opened it: the title of its toasts. */
  pageTitle: string
  /** The API added the program: the page chooses its study level and the program (and closes the dialog). */
  onSaved: (programId: number, studyLevelId: string) => void
  onClose: () => void
}

/**
 * Add Program, the + of Program on the member form: the program's name and the study level it belongs to (a program always has one), starting with the study level
 * chosen on the form. Saved to the Data Acquisition list Program; a refused save keeps the dialog open.
 */
export function ProgramQuickAddModal({ studyLevels, studyLevelId, pageTitle, onSaved, onClose }: ProgramQuickAddModalProps) {
  //#region Hooks
  const create = useCreateMemberSupportData()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MemberProgramQuickAddValues>({
    resolver: zodResolver(memberProgramQuickAddSchema),
    defaultValues: { name: '', studyLevelId },
  })
  //#endregion

  //#region Functions
  const dialogId = MEMBER_QUICK_ADDS.programId.dialogId
  const studyLevelOptions = studyLevels.map((item) => ({ value: idToText(item.id), label: item.name }))
  //#endregion

  //#region Handlers
  const onValid = async (values: MemberProgramQuickAddValues) => {
    try {
      const result = await create.mutateAsync(toMemberProgramInput(values))
      notify.result(pageTitle, result)
      onSaved(result.data, values.studyLevelId)
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<MemberProgramQuickAddValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id={dialogId} open onClose={onClose} title={MEMBER_QUICK_ADDS.programId.title} size="sm">
      <Form id={`${dialogId}Form`} onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id={`${dialogId}Name`} name="name" label="Program" required autoFocus placeholder="Enter program" maxLength={MEMBER_FIELD_LIMITS.supportDataName} />
        <FormSelect control={control} id={`${dialogId}StudyLevel`} name="studyLevelId" label="Study Level" required placeholder="Select study level" options={studyLevelOptions} />
        <FormRequiredNote id={`${dialogId}RequiredNote`} placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id={`${dialogId}Save`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id={`${dialogId}Cancel`} variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
