import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { CalendarPlus, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useEvaluationChange, useOpenCycleLookups } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { OpenCycleInput, OpenCycleValues } from '../../types/Evaluations.types'
import { CYCLE_TYPE_OPTIONS, EMPTY_OPEN_CYCLE_VALUES, SCOPE_OPTIONS, toOpenCycleInput } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, openCycleSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Open Cycle'

/** Open Cycle (Admin, Formation Decisions): the cycle type, year, form version, the three due dates and the seminarians; a Draft is created for each. */
export function OpenCycleModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  //#region Hooks
  const { data: lookups } = useOpenCycleLookups(open)
  const openCycle = useEvaluationChange((input: OpenCycleInput) => evaluationsService.openCycle(input))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<OpenCycleValues>({ resolver: zodResolver(openCycleSchema), mode: 'onBlur', defaultValues: EMPTY_OPEN_CYCLE_VALUES(1) })
  const scope = useWatch({ control, name: 'scope' })
  const versionOptions = useMemo(() => (lookups ? [{ value: intToText(lookups.templateVersion), label: `Version ${intToText(lookups.templateVersion)} (In Use)` }] : []), [lookups])
  const stageOptions = useMemo(() => (lookups?.stages ?? []).map((stage) => ({ value: stage, label: stage })), [lookups])
  const levelOptions = useMemo(() => (lookups?.yearLevels ?? []).map((level) => ({ value: level, label: level })), [lookups])
  const seminarianOptions = useMemo(() => (lookups?.seminarians ?? []).map((person) => ({ value: intToText(person.id), label: person.name, description: `${person.stage} · ${person.yearLevel}` })), [lookups])
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(EMPTY_OPEN_CYCLE_VALUES(lookups?.templateVersion ?? 1)) }, [open, lookups, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    openCycle.mutate(toOpenCycleInput(values), {
      onSuccess: (result) => { notify.result('Evaluations', result); onClose() },
      onError: (e) => { notify.failure('Evaluations', e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgOpenCycle"
      open={open}
      onClose={onClose}
      title={TITLE}
      description="A Draft evaluation is created for each seminarian; his Formator writes it."
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnConfirmOpenCycle" type="submit" form="formOpenCycle" startIcon={<Icon as={CalendarPlus} />} loading={openCycle.isPending}>Open Cycle</Button>
          <Button id="btnCancelOpenCycle" variant="outline" startIcon={<Icon as={X} />} disabled={openCycle.isPending} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formOpenCycle" onSubmit={(e) => { void submit(e) }}>
        <FormRequiredNote placement="inline" />
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlCycleType" name="type" label="Cycle Type" placeholder="Select cycle type" options={CYCLE_TYPE_OPTIONS} searchable={false} clearable={false} required />
          <FormTextField control={control} id="txtCycleYear" name="year" label="Academic Year" placeholder="Enter academic year" maxLength={EVALUATION_FIELD_LIMITS.year} autoFocus required />
          <FormSelect control={control} id="ddlTemplateVersion" name="templateVersion" label="Form Template Version" placeholder="Select form template version" options={versionOptions} searchable={false} clearable={false} required />
          <FormTextField control={control} id="dtpSelfDue" name="selfDue" label="Self-Evaluation Due Date" type="date" placeholder="Select self-evaluation due date" required />
          <FormTextField control={control} id="dtpDraftDue" name="draftDue" label="Draft Due Date" type="date" placeholder="Select draft due date" required />
          <FormTextField control={control} id="dtpReviewClose" name="reviewClose" label="Faculty Review Close Date" type="date" placeholder="Select faculty review close date" required />
          <FormSpan>
            <FormRadioGroup control={control} id="rdoCycleScope" name="scope" legend="Seminarians" options={SCOPE_OPTIONS} inline required />
          </FormSpan>
          <Show when={scope === 'stage'}>
            <FormSelect control={control} id="ddlCycleStage" name="stage" label="Stage" placeholder="Select stage" options={stageOptions} searchable={false} required />
          </Show>
          <Show when={scope === 'yearLevel'}>
            <FormSelect control={control} id="ddlCycleYearLevel" name="yearLevel" label="Year Level" placeholder="Select year level" options={levelOptions} searchable={false} required />
          </Show>
          <Show when={scope === 'pick'}>
            <FormSpan>
              <FormMultiSelect control={control} id="ddlCycleSeminarians" name="seminarianIds" label="Seminarians" placeholder="Select seminarians" options={seminarianOptions} required />
            </FormSpan>
          </Show>
        </FormGrid>
      </Form>
    </Modal>
  )
  //#endregion
}
