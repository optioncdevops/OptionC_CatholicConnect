import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormGrid, FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useFormationStages, useSaveFormationStage } from '../../hooks/useMembers'
import type { FormationStage, FormationStageFormValues } from '../../types/Member.types'
import { EMPTY_FORMATION_STAGE, toFormationStageFormValues, toFormationStageInput, toLookupOptions } from '../../utils/memberUtils'
import { FORMATION_FIELD_LIMITS, formationStageSchema } from '../../validators/Member.validator'

const PAGE_TITLE = 'Member Details'

export interface FormationStageModalProps {
  memberId: number
  /** The row to edit, or `undefined` to add one. */
  stage?: FormationStage
  onClose: () => void
}

/** The Add Stage and Edit Stage dialog of the Formation tab: stage (of the congregation's type), institution, head, Date From, Date To and place. */
export function FormationStageModal({ memberId, stage, onClose }: FormationStageModalProps) {
  //#region Hooks
  const stages = useFormationStages()
  const save = useSaveFormationStage()
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<FormationStageFormValues>({
    resolver: zodResolver(formationStageSchema),
    defaultValues: stage ? toFormationStageFormValues(stage) : EMPTY_FORMATION_STAGE,
  })
  //#endregion

  //#region Handlers
  const onValid = (values: FormationStageFormValues) => {
    save.mutate(toFormationStageInput(memberId, stage?.id ?? null, values), {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); onClose() },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<FormationStageFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${stage ? 'Edit' : 'Add'}FormationStage`}
      open
      onClose={onClose}
      title={stage ? 'Edit Formation Stage' : 'Add Formation Stage'}
      footer={(
        <>
          <Button id="btnSaveFormationStage" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelFormationStage" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect id="ddlFormationStage" control={control} name="formationStageId" label="Formation Stage" required placeholder="Select formation stage" searchable={false} options={toLookupOptions(stages.data ?? [])} loading={stages.isFetching} />
        <FormTextField id="txtFormationInstitution" control={control} name="institution" label="Institution" required placeholder="Enter institution" maxLength={FORMATION_FIELD_LIMITS.institution} />
        <FormTextField id="txtFormationHeadOfInstitution" control={control} name="headOfInstitution" label="Head Of Institution" required placeholder="Enter head of institution" maxLength={FORMATION_FIELD_LIMITS.headOfInstitution} />
        <FormGrid cols={2}>
          <FormTextField id="dtpFormationDateFrom" control={control} name="dateFrom" label="Date From" type="date" required placeholder="Select date from" max={todayIsoDate()} />
          <FormTextField id="dtpFormationDateTo" control={control} name="dateTo" label="Date To" type="date" required placeholder="Select date to" max={todayIsoDate()} />
        </FormGrid>
        <FormTextField id="txtFormationPlace" control={control} name="place" label="Place" placeholder="Enter place" maxLength={FORMATION_FIELD_LIMITS.place} />
      </Stack>
    </Modal>
  )
  //#endregion
}
