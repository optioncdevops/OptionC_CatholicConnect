import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Church, Gavel, Save, Send, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useRecordCeremony, useRecordDecision, useSendToSponsor } from '../../hooks/useMilestones'
import type { CeremonyValues, DecisionValues, MilestoneCheck, Petition, RecommendationValues } from '../../types/Milestones.types'
import {
  DECISION_OPTIONS, OFFICE_OPTIONS, PETITION_STATUS, RECOMMENDATION_OPTIONS, emptyDecision, isOrdination, isReligious, milestoneName, officeName, statusName, toCeremonyInput,
  toCeremonyValues, toDecisionInput,
} from '../../utils/milestonesUtils'
import { MILESTONE_FIELD_LIMITS, ceremonySchema, decisionSchema, recommendationSchema } from '../../validators/Milestones.validator'

const TITLE = 'Petition Details'

/** Check state 0: failed. */
const FAILED = 0

/** The statuses that carry the sponsor's decision: 4 Called, 5 Deferred, 6 Not Called, 7 Received. */
const DECIDED: readonly number[] = [PETITION_STATUS.called, PETITION_STATUS.deferred, PETITION_STATUS.notCalled, PETITION_STATUS.received]

/**
 * The Admin's steps (Formation Decisions): the recommendation and Send To Sponsor (blocked while a canonical check fails), the sponsor's decision once
 * it is made in the sponsor's own portal, and the ceremony after he is called. Who decides for the sponsor and the Ordaining Bishop (who ordains) are
 * separate.
 */
export function DecisionCard({ petition, checks }: { petition: Petition; checks: MilestoneCheck[] }) {
  //#region Hooks
  const send = useSendToSponsor()
  const decide = useRecordDecision()
  const ceremony = useRecordCeremony()
  //#endregion

  //#region States
  const [deciding, setDeciding] = useState(false)
  const [celebrating, setCelebrating] = useState(false)
  //#endregion

  //#region Form
  const religious = isReligious(petition)
  const ordination = isOrdination(petition)
  const ceremonyResolver = useMemo(() => zodResolver(ceremonySchema(religious, ordination)), [religious, ordination])
  const recommendationForm = useForm<RecommendationValues>({
    resolver: zodResolver(recommendationSchema), mode: 'onBlur', defaultValues: { recommendation: petition.adminRecommendation ? String(petition.adminRecommendation) : '', note: petition.recommendationNote ?? '' },
  })
  const decisionForm = useForm<DecisionValues>({ resolver: zodResolver(decisionSchema), mode: 'onBlur', defaultValues: emptyDecision(petition) })
  const ceremonyForm = useForm<CeremonyValues>({ resolver: ceremonyResolver, mode: 'onBlur', defaultValues: toCeremonyValues(petition) })
  const otherBishop = useWatch({ control: ceremonyForm.control, name: 'otherBishop' })
  const { reset: resetDecision } = decisionForm
  const { reset: resetCeremony } = ceremonyForm
  //#endregion

  //#region Effects
  useEffect(() => { if (deciding) resetDecision(emptyDecision(petition)) }, [deciding, petition, resetDecision])
  useEffect(() => { if (celebrating) resetCeremony(toCeremonyValues(petition)) }, [celebrating, petition, resetCeremony])
  //#endregion

  //#region Functions
  const failing = checks.filter((item) => item.state === FAILED)
  const open = petition.status === PETITION_STATUS.petitioned || petition.status === PETITION_STATUS.voting
  const needsDimissorial = ordination && (religious || otherBishop)
  const recommendation = RECOMMENDATION_OPTIONS.find((option) => option.value === String(petition.adminRecommendation))?.label
  const bishop = [petition.ordainingBishopName, petition.ordainingBishopSee].filter(Boolean).join(', ')
  //#endregion

  //#region Handlers
  const submitRecommendation = recommendationForm.handleSubmit((values) => {
    const note = values.note.trim()
    send.mutate({ id: petition.id, recommendation: toPositiveInt(values.recommendation) ?? 0, note: note === '' ? null : note }, {
      onSuccess: (result) => { notify.result(TITLE, result) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Send To Sponsor', collectFieldErrorMessages(errors)) })

  const submitDecision = decisionForm.handleSubmit((values) => {
    decide.mutate(toDecisionInput(petition.id, values), {
      onSuccess: (result) => { notify.result(TITLE, result); setDeciding(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Record Decision', collectFieldErrorMessages(errors)) })

  const submitCeremony = ceremonyForm.handleSubmit((values) => {
    ceremony.mutate(toCeremonyInput(petition.id, values, needsDimissorial), {
      onSuccess: (result) => { notify.result(TITLE, result); setCelebrating(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Record Ceremony', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardDecision" title="Recommendation And Decision" description={`Sponsor: ${petition.sponsorName ?? '-'}`}>
      <Stack gap={4}>
        <Show when={petition.canDecide && open}>
          <Show when={failing.length > 0}>
            <Alert tone="danger" title="Send To Sponsor Is Blocked">{`Missing: ${failing.map((item) => item.label).join(', ')}.`}</Alert>
          </Show>
          <Form id="formRecommendation" onSubmit={(e) => { void submitRecommendation(e) }}>
            <FormGrid cols={2}>
              <FormSelect control={recommendationForm.control} id="ddlRecommendation" name="recommendation" label="Admin Recommendation" placeholder="Select admin recommendation" options={RECOMMENDATION_OPTIONS} searchable={false} required />
              <FormSpan>
                <FormTextarea control={recommendationForm.control} id="txtaRecommendationNote" name="note" label="Note" placeholder="Enter note" rows={3} maxLength={MILESTONE_FIELD_LIMITS.note} />
              </FormSpan>
            </FormGrid>
            <FormActions variant="inline">
              <Button id="btnSendToSponsor" type="submit" startIcon={<Icon as={Send} />} disabled={failing.length > 0} loading={send.isPending}>Send To Sponsor</Button>
            </FormActions>
          </Form>
        </Show>
        <Show when={!open || !petition.canDecide}>
          <Grid cols={3}>
            <Fact id="txtRecommendation" label="Admin Recommendation" value={recommendation} />
            <Fact id="txtRecommendationNote" label="Note" value={petition.recommendationNote} multiline />
            <Fact id="txtSentOn" label="Sent To Sponsor On" value={petition.sentToSponsorAt ? formatDateTimeMedium(petition.sentToSponsorAt) : ''} />
          </Grid>
        </Show>
        <Show when={DECIDED.includes(petition.status) && petition.decisionDate}>
          <TertiaryCard id="cardSponsorDecision" title={`Decision: ${petition.status === PETITION_STATUS.received ? statusName(PETITION_STATUS.called) : statusName(petition.status)}`}>
            <Grid cols={3}>
              <Fact id="txtDecidedBy" label="Decided By" value={[petition.sponsorAuthorityName, officeName(petition.sponsorAuthorityOffice)].filter(Boolean).join(' · ')} />
              <Fact id="txtDecidedOn" label="Date" value={formatDate(petition.decisionDate)} />
              <Fact id="txtDecisionNote" label="Note" value={petition.decisionNote} />
            </Grid>
          </TertiaryCard>
        </Show>
        <Show when={petition.ceremonyDate}>
          <TertiaryCard id="cardCeremony" title="Ceremony">
            <Grid cols={3}>
              <Fact id="txtCeremonyDate" label="Date" value={formatDate(petition.ceremonyDate)} />
              <Fact id="txtCeremonyPlace" label="Place" value={petition.ceremonyPlace} />
              <Fact id="txtCeremonyMinister" label="Ordaining Bishop Or Minister" value={bishop} />
              <Show when={petition.dimissorialIssuedBy}>
                <Fact id="txtDimissorial" label="Dimissorial Letter" value={`${petition.dimissorialIssuedBy ?? ''} · ${formatDate(petition.dimissorialDate)}`} />
              </Show>
            </Grid>
          </TertiaryCard>
        </Show>
        <Show when={petition.canDecide && (petition.status === PETITION_STATUS.sentToSponsor || petition.status === PETITION_STATUS.called)}>
          <Row gap={2} wrap>
            <Show when={petition.status === PETITION_STATUS.sentToSponsor}>
              <Button id="btnRecordDecision" startIcon={<Icon as={Gavel} />} onClick={() => { setDeciding(true) }}>Record Decision</Button>
            </Show>
            <Show when={petition.status === PETITION_STATUS.called}>
              <Button id="btnRecordCeremony" variant="success" startIcon={<Icon as={Church} />} onClick={() => { setCelebrating(true) }}>Record Ceremony</Button>
            </Show>
            <Text size="xs" tone="muted">The sponsor decides in its own portal; record its decision here.</Text>
          </Row>
        </Show>
      </Stack>
      <Modal
        id="dlgRecordDecision"
        open={deciding}
        onClose={() => { setDeciding(false) }}
        title="Record Decision"
        description={`Decided for ${petition.sponsorName ?? 'the sponsor'}.`}
        footer={(
          <>
            <Button id="btnSaveDecision" type="submit" form="formDecision" startIcon={<Icon as={Save} />} loading={decide.isPending}>Save</Button>
            <Button id="btnCancelDecision" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setDeciding(false) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formDecision" onSubmit={(e) => { void submitDecision(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormSelect control={decisionForm.control} id="ddlDecision" name="decision" label="Decision" placeholder="Select decision" options={DECISION_OPTIONS} searchable={false} required />
            <FormTextField control={decisionForm.control} id="dtpDecidedOn" name="decisionDate" label="Decision Date" type="date" placeholder="Select decision date" required />
            <FormTextField control={decisionForm.control} id="txtAuthorityName" name="authorityName" label="Decided By" placeholder="Enter decided by" maxLength={MILESTONE_FIELD_LIMITS.name} required />
            <FormSelect control={decisionForm.control} id="ddlAuthorityOffice" name="authorityOffice" label="Office" placeholder="Select office" options={OFFICE_OPTIONS} searchable={false} required />
            <FormSpan>
              <FormTextarea control={decisionForm.control} id="txtaDecisionNote" name="note" label="Note" placeholder="Enter note" rows={3} maxLength={MILESTONE_FIELD_LIMITS.note} />
            </FormSpan>
          </FormGrid>
        </Form>
      </Modal>
      <Modal
        id="dlgRecordCeremony"
        open={celebrating}
        onClose={() => { setCelebrating(false) }}
        title={`Record Ceremony · ${milestoneName(petition.milestone)}`}
        description="The milestone is then received on his record."
        size="lg"
        footer={(
          <>
            <Button id="btnSaveCeremony" type="submit" form="formCeremony" startIcon={<Icon as={Save} />} loading={ceremony.isPending}>Save</Button>
            <Button id="btnCancelCeremony" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setCelebrating(false) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formCeremony" onSubmit={(e) => { void submitCeremony(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormTextField control={ceremonyForm.control} id="dtpCeremonyDate" name="date" label="Ceremony Date" type="date" placeholder="Select ceremony date" required />
            <FormTextField control={ceremonyForm.control} id="txtCeremonyPlace" name="place" label="Place" placeholder="Enter place" maxLength={MILESTONE_FIELD_LIMITS.place} required />
            <FormSpan>
              <FormTextField
                control={ceremonyForm.control} id="txtOrdainingMinister" name="minister" label={ordination ? 'Ordaining Bishop' : 'Minister'} placeholder={ordination ? 'Enter ordaining bishop' : 'Enter minister'}
                maxLength={MILESTONE_FIELD_LIMITS.name} hint={ordination ? 'Only a bishop ordains (canon 1012). Separate from who decides for the sponsor.' : 'The bishop or his delegate.'} required
              />
            </FormSpan>
            <Show when={ordination && !religious}>
              <FormSpan>
                <FormCheckbox control={ceremonyForm.control} id="chkOtherBishop" name="otherBishop" label="Ordained By Another Bishop" hint="A dimissorial letter is then required." />
              </FormSpan>
            </Show>
            <Show when={needsDimissorial}>
              <FormSpan>
                <Text size="sm" weight="semibold">Dimissorial Letter{religious ? ' (Required For A Religious)' : ''}</Text>
              </FormSpan>
              <FormTextField control={ceremonyForm.control} id="txtDimissorialIssuedBy" name="dimissorialIssuedBy" label="Issued By" placeholder="Enter issued by" maxLength={MILESTONE_FIELD_LIMITS.name} required />
              <FormTextField control={ceremonyForm.control} id="dtpDimissorialDate" name="dimissorialDate" label="Letter Date" type="date" placeholder="Select letter date" required />
            </Show>
          </FormGrid>
        </Form>
      </Modal>
    </SecondaryCard>
  )
  //#endregion
}
