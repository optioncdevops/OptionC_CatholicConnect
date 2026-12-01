import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Gavel, Save, Send, Church, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRecordCeremony, useRecordDecision, useSendToSponsor } from '../../hooks/useMilestones'
import type { CeremonyValues, DecisionValues, PetitionDetail, RecommendationValues } from '../../types/Milestones.types'
import { DECISION_OPTIONS, EMPTY_DECISION, isOrdination, toCeremonyInput, toCeremonyValues, toDecisionInput } from '../../utils/milestonesUtils'
import { MILESTONE_FIELD_LIMITS, ceremonySchema, decisionSchema, recommendationSchema } from '../../validators/Milestones.validator'

const TITLE = 'Petition Details'

/**
 * The Admin's steps (Formation Decisions): the recommendation and Send To Sponsor (blocked while a canonical check fails), the sponsor's decision once
 * it is made in the sponsor's own portal, and the ceremony after he is called. The Sponsor Approval Authority (who decides) and the Ordaining Bishop
 * (who ordains) are separate.
 */
export function DecisionCard({ petition }: { petition: PetitionDetail }) {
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
  const religious = petition.sponsorType === 'Religious'
  const ordination = isOrdination(petition)
  const ceremonyResolver = useMemo(() => zodResolver(ceremonySchema(religious, ordination)), [religious, ordination])
  const recommendationForm = useForm<RecommendationValues>({ resolver: zodResolver(recommendationSchema), mode: 'onBlur', defaultValues: { recommendation: petition.recommendation ?? '' } })
  const decisionForm = useForm<DecisionValues>({ resolver: zodResolver(decisionSchema), mode: 'onBlur', defaultValues: EMPTY_DECISION })
  const ceremonyForm = useForm<CeremonyValues>({ resolver: ceremonyResolver, mode: 'onBlur', defaultValues: toCeremonyValues(petition) })
  const otherBishop = useWatch({ control: ceremonyForm.control, name: 'otherBishop' })
  const { reset: resetDecision } = decisionForm
  const { reset: resetCeremony } = ceremonyForm
  //#endregion

  //#region Effects
  useEffect(() => { if (deciding) resetDecision(EMPTY_DECISION) }, [deciding, resetDecision])
  useEffect(() => { if (celebrating) resetCeremony(toCeremonyValues(petition)) }, [celebrating, petition, resetCeremony])
  //#endregion

  //#region Functions
  const failing = petition.checks.filter((item) => item.state === 'fail')
  const open = ['Petitioned', 'Voting'].includes(petition.status)
  const needsDimissorial = ordination && (religious || otherBishop)
  //#endregion

  //#region Handlers
  const submitRecommendation = recommendationForm.handleSubmit((values) => {
    send.mutate({ id: petition.id, recommendation: values.recommendation.trim() }, {
      onSuccess: (result) => { notify.result(TITLE, result) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Send To Sponsor', collectFieldErrorMessages(errors)) })

  const submitDecision = decisionForm.handleSubmit((values) => {
    decide.mutate({ id: petition.id, input: toDecisionInput(values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); setDeciding(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Record Decision', collectFieldErrorMessages(errors)) })

  const submitCeremony = ceremonyForm.handleSubmit((values) => {
    ceremony.mutate({ id: petition.id, input: toCeremonyInput(values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); setCelebrating(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Record Ceremony', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardDecision" title="Recommendation And Decision" description={`Sponsor Approval Authority: ${petition.approvalAuthority}`}>
      <Stack gap={4}>
        <Show when={petition.canDecide && open}>
          <Show when={failing.length > 0}>
            <Alert tone="danger" title="Send To Sponsor Is Blocked">{`Missing: ${failing.map((item) => item.label).join(', ')}.`}</Alert>
          </Show>
          <Form id="formRecommendation" onSubmit={(e) => { void submitRecommendation(e) }}>
            <FormTextarea control={recommendationForm.control} id="txtaRecommendation" name="recommendation" label="Admin Recommendation" placeholder="Enter admin recommendation" rows={3} maxLength={MILESTONE_FIELD_LIMITS.recommendation} required />
            <FormActions variant="inline">
              <Button id="btnSendToSponsor" type="submit" startIcon={<Icon as={Send} />} disabled={failing.length > 0} loading={send.isPending}>Send To Sponsor</Button>
            </FormActions>
          </Form>
        </Show>
        <Show when={!open || !petition.canDecide}>
          <Grid cols={2}>
            <Fact id="txtRecommendation" label="Admin Recommendation" value={petition.recommendation} multiline />
            <Fact id="txtSentOn" label="Sent To Sponsor On" value={formatDate(petition.sentOn)} />
          </Grid>
        </Show>
        <Show when={petition.decision}>
          <SecondaryCard id="cardSponsorDecision" title={`Decision: ${petition.decision?.result ?? ''}`}>
            <Grid cols={3}>
              <Fact id="txtDecidedBy" label="Decided By" value={petition.decision?.by} />
              <Fact id="txtDecidedOn" label="Date" value={formatDate(petition.decision?.on)} />
              <Fact id="txtDecisionNote" label="Note" value={petition.decision?.note} />
            </Grid>
          </SecondaryCard>
        </Show>
        <Show when={petition.ceremony}>
          <SecondaryCard id="cardCeremony" title="Ceremony">
            <Grid cols={3}>
              <Fact id="txtCeremonyDate" label="Date" value={formatDate(petition.ceremony?.date)} />
              <Fact id="txtCeremonyPlace" label="Place" value={petition.ceremony?.place} />
              <Fact id="txtCeremonyMinister" label="Ordaining Bishop Or Minister" value={petition.ceremony?.minister} />
              <Show when={petition.ceremony?.dimissorial}>
                <Fact id="txtDimissorial" label="Dimissorial Letter" value={`${petition.ceremony?.dimissorial?.issuedBy ?? ''} · ${formatDate(petition.ceremony?.dimissorial?.date)} · ${petition.ceremony?.dimissorial?.file ?? ''}`} />
              </Show>
            </Grid>
          </SecondaryCard>
        </Show>
        <Show when={petition.canDecide && (petition.status === 'Sent To Sponsor' || petition.status === 'Called')}>
          <Row gap={2} wrap>
            <Show when={petition.status === 'Sent To Sponsor'}>
              <Button id="btnRecordDecision" startIcon={<Icon as={Gavel} />} onClick={() => { setDeciding(true) }}>Record Decision</Button>
            </Show>
            <Show when={petition.status === 'Called'}>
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
        description={`Decided by ${petition.approvalAuthority}.`}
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
            <FormSelect control={decisionForm.control} id="ddlDecision" name="result" label="Decision" placeholder="Select decision" options={DECISION_OPTIONS} searchable={false} required />
            <FormTextField control={decisionForm.control} id="dtpDecidedOn" name="on" label="Decision Date" type="date" placeholder="Select decision date" required />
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
        title={`Record Ceremony · ${petition.milestone}`}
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
                maxLength={MILESTONE_FIELD_LIMITS.minister} hint={ordination ? 'Only a bishop ordains (canon 1012). Separate from the Sponsor Approval Authority.' : 'The bishop or his delegate.'} required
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
              <FormTextField control={ceremonyForm.control} id="txtDimissorialIssuedBy" name="dimissorialIssuedBy" label="Issued By" placeholder="Enter issued by" maxLength={MILESTONE_FIELD_LIMITS.minister} required />
              <FormTextField control={ceremonyForm.control} id="dtpDimissorialDate" name="dimissorialDate" label="Letter Date" type="date" placeholder="Select letter date" required />
              <FormSpan>
                <FormTextField control={ceremonyForm.control} id="txtDimissorialFile" name="dimissorialFile" label="File Name" placeholder="Enter file name" maxLength={MILESTONE_FIELD_LIMITS.fileName} hint="Prototype: only the file name is kept." required />
              </FormSpan>
            </Show>
          </FormGrid>
        </Form>
      </Modal>
    </PrimaryCard>
  )
  //#endregion
}
