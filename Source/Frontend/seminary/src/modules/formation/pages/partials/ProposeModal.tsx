import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { CheckCircle2, XCircle } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { usePropose, useProposalChecks } from '../../hooks/useFormation'
import type { FormationLookups, FormationRow, ProposeValues } from '../../types/Formation.types'
import { checkDetail, stageName, yearLevelOptions } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, proposeSchema } from '../../validators/Formation.validator'
import { FormationDialog } from './FormationDialog'

/**
 * Propose Next Stage (his Formator, or an Admin): the next PPF stage (given by the API), its year level, the effective date and a note. The checks of the
 * move come from the API and must all pass: the released evaluation recommends Advance, the theology prerequisites before Configuration, the diaconate
 * before Vocational Synthesis.
 */
export function ProposeModal({ row, lookups, onClose }: { row: FormationRow | null; lookups: FormationLookups | undefined; onClose: () => void }) {
  //#region Hooks
  const propose = usePropose()
  const { data: checks, isLoading } = useProposalChecks(row?.id, row?.nextStageId)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue } = useForm<ProposeValues>({ resolver: zodResolver(proposeSchema), mode: 'onBlur', defaultValues: { yearLevelId: '', effectiveDate: todayIsoDate(), note: '' } })
  const levels = useMemo(() => yearLevelOptions(lookups, row?.nextStageId ?? -1), [lookups, row])
  const failing = (checks ?? []).some((item) => !item.passed)
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset({ yearLevelId: '', effectiveDate: todayIsoDate(), note: '' }) }, [row, reset])
  useEffect(() => { if (row) setValue('yearLevelId', levels[0]?.value ?? '') }, [row, levels, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row?.nextStageId) return
    const note = values.note.trim()
    propose.mutate({ seminarianId: row.id, stageId: row.nextStageId, yearLevelId: toPositiveInt(values.yearLevelId) ?? null, effectiveDate: values.effectiveDate, note: note === '' ? null : note }, {
      onSuccess: (result) => { notify.result('Formation', result); onClose() },
      onError: (e) => { notify.failure('Formation', e) },
    })
  }, (errors) => { notify.error('Propose Next Stage', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog
      id="dlgProposeStage" formId="formProposeStage" open={row !== null} title="Propose Next Stage" description={row ? `${row.name} · now ${row.stageName ?? '-'} (${row.yearLevel ?? '-'})` : undefined}
      saving={propose.isPending} saveDisabled={failing || isLoading} saveLabel="Propose" size="lg" onClose={onClose}
    >
      <Form id="formProposeStage" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={3}>
            <Fact id="txtProposedStage" label="Proposed Stage" value={stageName(lookups, row?.nextStageId)} />
            <FormSelect control={control} id="ddlProposedYearLevel" name="yearLevelId" label="Proposed Year Level" placeholder="Select proposed year level" options={levels} searchable={false} />
            <FormTextField control={control} id="dtpEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" autoFocus required />
            <FormSpan>
              <FormTextarea control={control} id="txtaProposalNote" name="note" label="Note" placeholder="Enter note" rows={2} maxLength={FORMATION_FIELD_LIMITS.note} />
            </FormSpan>
          </FormGrid>
          <SecondaryCard id="cardProposalChecks" title="Checks">
            <Stack gap={2}>
              <Show when={isLoading}><Skeleton height="md" /></Show>
              {(checks ?? []).map((item) => (
                <Row key={item.checkType} justify="between" gap={3}>
                  <Row gap={2}><Icon as={item.passed ? CheckCircle2 : XCircle} /><Text tone={item.passed ? 'default' : 'danger'} weight="semibold">{item.label}</Text></Row>
                  <Badge tone={item.passed ? 'success' : 'danger'} dot>{checkDetail(item, formatDate)}</Badge>
                </Row>
              ))}
            </Stack>
          </SecondaryCard>
          <Show when={failing}>
            <Alert tone="danger" title="A Required Check Is Not Met">The proposal cannot be sent until every check passes.</Alert>
          </Show>
        </Stack>
      </Form>
    </FormationDialog>
  )
  //#endregion
}
