import { useEffect, useMemo } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { CheckCircle2, XCircle } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Icon, SecondaryCard, Skeleton } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePropose, useProposalChecks } from '../../hooks/useFormation'
import type { FormationAnswer, FormationRow, ProposeValues } from '../../types/Formation.types'
import { FORMATION_TODAY, asStage, yearLevelOptions } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, proposeSchema } from '../../validators/Formation.validator'
import { FormationDialog } from './FormationDialog'

/**
 * Propose Next Stage (his Formator, or an Admin): the next PPF stage, its year level, the effective date and a note. The checks of the move are shown and
 * must all pass: the released evaluation recommends Advance, the theology prerequisites before Configuration, the diaconate before Vocational Synthesis.
 */
export function ProposeModal({ row, answer, onClose }: { row: FormationRow | null; answer: FormationAnswer | undefined; onClose: () => void }) {
  //#region Hooks
  const propose = usePropose()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue } = useForm<ProposeValues>({ resolver: zodResolver(proposeSchema), mode: 'onBlur', defaultValues: { toStage: '', yearLevel: '', effectiveDate: FORMATION_TODAY, note: '' } })
  const toStage = useWatch({ control, name: 'toStage' })
  const levels = useMemo(() => yearLevelOptions(answer, toStage), [answer, toStage])
  const { data: checks, isLoading } = useProposalChecks(row?.id, toStage)
  const failing = (checks ?? []).some((item) => !item.ok)
  //#endregion

  //#region Effects
  useEffect(() => { if (row) reset({ toStage: row.nextStage ?? '', yearLevel: '', effectiveDate: FORMATION_TODAY, note: '' }) }, [row, reset])
  useEffect(() => { if (row) setValue('yearLevel', levels[0]?.value ?? '') }, [row, levels, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    if (!row) return
    propose.mutate({ seminarianId: row.id, toStage: asStage(values.toStage), yearLevel: values.yearLevel, effectiveDate: values.effectiveDate, note: values.note.trim() }, {
      onSuccess: (result) => { notify.result('Formation', result); onClose() },
      onError: (e) => { notify.failure('Formation', e) },
    })
  }, (errors) => { notify.error('Propose Next Stage', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <FormationDialog id="dlgProposeStage" formId="formProposeStage" open={row !== null} title="Propose Next Stage" description={row ? `${row.name} · now ${row.stage} (${row.yearLevel})` : undefined} saving={propose.isPending} saveDisabled={failing || isLoading} saveLabel="Propose" size="lg" onClose={onClose}>
      <Form id="formProposeStage" onSubmit={(e) => { void submit(e) }}>
        <Stack gap={3}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={3}>
            <FormSelect control={control} id="ddlProposedStage" name="toStage" label="Proposed Stage" placeholder="Select proposed stage" options={row?.nextStage ? [{ value: row.nextStage, label: row.nextStage }] : []} searchable={false} clearable={false} required />
            <FormSelect control={control} id="ddlProposedYearLevel" name="yearLevel" label="Proposed Year Level" placeholder="Select proposed year level" options={levels} searchable={false} required />
            <FormTextField control={control} id="dtpEffectiveDate" name="effectiveDate" label="Effective Date" type="date" placeholder="Select effective date" autoFocus required />
            <FormSpan>
              <FormTextarea control={control} id="txtaProposalNote" name="note" label="Note" placeholder="Enter note" rows={2} maxLength={FORMATION_FIELD_LIMITS.note} />
            </FormSpan>
          </FormGrid>
          <SecondaryCard id="cardProposalChecks" title="Checks">
            <Stack gap={2}>
              <Show when={isLoading}><Skeleton height="md" /></Show>
              {(checks ?? []).map((item) => (
                <Row key={item.label} justify="between" gap={3}>
                  <Row gap={2}><Icon as={item.ok ? CheckCircle2 : XCircle} /><Text tone={item.ok ? 'default' : 'danger'} weight="semibold">{item.label}</Text></Row>
                  <Badge tone={item.ok ? 'success' : 'danger'} dot>{item.detail}</Badge>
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
