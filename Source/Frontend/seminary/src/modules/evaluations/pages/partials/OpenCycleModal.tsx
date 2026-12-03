import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { CalendarPlus, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, joinFilled } from '@app/utilities/valueConvert'
import { useEvaluationChange, useEvaluationLookups } from '../../hooks/useEvaluations'
import { evaluationsService } from '../../services/evaluationsService'
import type { OpenCycleInput, OpenCycleValues } from '../../types/Evaluations.types'
import { CYCLE_TYPE_OPTIONS, SCOPE_OPTIONS, emptyOpenCycleValues, templateOptions, toOpenCycleInput } from '../../utils/evaluationsUtils'
import { EVALUATION_FIELD_LIMITS, openCycleSchema } from '../../validators/Evaluations.validator'

const TITLE = 'Open Cycle'

/** Open Cycle (Admin, Formation Decisions): the cycle name, academic year, type, form templates, the three due dates and the seminarians; a Draft is created for each. */
export function OpenCycleModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  //#region Hooks
  const { data: lookups } = useEvaluationLookups(open)
  const openCycle = useEvaluationChange((input: OpenCycleInput) => evaluationsService.openCycle(input))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<OpenCycleValues>({ resolver: zodResolver(openCycleSchema), mode: 'onBlur', defaultValues: emptyOpenCycleValues(undefined) })
  const scope = useWatch({ control, name: 'scope' })
  const yearOptions = useMemo(() => (lookups?.academicYears ?? []).map((year) => ({ value: idToText(year.id), label: year.name })), [lookups])
  const formatorTemplates = useMemo(() => templateOptions(lookups, false), [lookups])
  const selfTemplates = useMemo(() => templateOptions(lookups, true), [lookups])
  const stageOptions = useMemo(() => (lookups?.stages ?? []).map((stage) => ({ value: idToText(stage.id), label: stage.name })), [lookups])
  const levelOptions = useMemo(() => (lookups?.yearLevels ?? []).map((level) => ({ value: idToText(level.id), label: level.name })), [lookups])
  const seminarianOptions = useMemo(() => (lookups?.seminarians ?? []).map((person) => ({
    value: idToText(person.id),
    label: person.name,
    description: joinFilled([lookups?.stages.find((stage) => stage.id === person.stageId)?.name, lookups?.yearLevels.find((level) => level.id === person.yearLevelId)?.name], ' · '),
  })), [lookups])
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(emptyOpenCycleValues(lookups)) }, [open, lookups, reset])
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
          <FormTextField control={control} id="txtCycleName" name="name" label="Cycle Name" placeholder="Enter cycle name" maxLength={EVALUATION_FIELD_LIMITS.cycleName} autoFocus required />
          <FormSelect control={control} id="ddlCycleYear" name="academicYearId" label="Academic Year" placeholder="Select academic year" options={yearOptions} searchable={false} clearable={false} required />
          <FormSelect control={control} id="ddlCycleType" name="cycleType" label="Cycle Type" placeholder="Select cycle type" options={CYCLE_TYPE_OPTIONS} searchable={false} clearable={false} required />
          <FormSelect control={control} id="ddlTemplate" name="templateId" label="Form Template" placeholder="Select form template" options={formatorTemplates} searchable={false} clearable={false} required />
          <FormSelect control={control} id="ddlSelfTemplate" name="selfTemplateId" label="Self-Evaluation Template" placeholder="Select self-evaluation template" options={selfTemplates} searchable={false} />
          <FormTextField control={control} id="dtpSelfDue" name="selfDue" label="Self-Evaluation Due Date" type="date" placeholder="Select self-evaluation due date" required />
          <FormTextField control={control} id="dtpDraftDue" name="draftDue" label="Draft Due Date" type="date" placeholder="Select draft due date" required />
          <FormTextField control={control} id="dtpReviewClose" name="reviewClose" label="Faculty Review Close Date" type="date" placeholder="Select faculty review close date" required />
          <FormSpan>
            <FormRadioGroup control={control} id="rdoCycleScope" name="scope" legend="Seminarians" options={SCOPE_OPTIONS} inline required />
          </FormSpan>
          <Show when={scope === '2'}>
            <FormSelect control={control} id="ddlCycleStage" name="stageId" label="Stage" placeholder="Select stage" options={stageOptions} searchable={false} required />
          </Show>
          <Show when={scope === '3'}>
            <FormSelect control={control} id="ddlCycleYearLevel" name="yearLevelId" label="Year Level" placeholder="Select year level" options={levelOptions} searchable={false} required />
          </Show>
          <Show when={scope === '4'}>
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
