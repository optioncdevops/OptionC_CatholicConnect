import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { CheckCircle2, CircleDashed, Save, XCircle } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormTextField } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useSavePetitionFacts } from '../../hooks/useMilestones'
import type { FactsValues, MilestoneCheck, Petition } from '../../types/Milestones.types'
import { PETITION_STATUS, isReligious, milestoneName, toFactsInput, toFactsValues } from '../../utils/milestonesUtils'
import { MILESTONE_FIELD_LIMITS, factsSchema } from '../../validators/Milestones.validator'

const TITLE = 'Petition Details'

/** Check state 1 passed, 0 failed, 2 not applicable (the backend values). */
const PASSED = 1
const FAILED = 0
const NOT_APPLICABLE = 2

const lookOf = (state: number) => (state === PASSED
  ? { tone: 'success' as const, icon: CheckCircle2, text: 'Passed' }
  : state === FAILED ? { tone: 'danger' as const, icon: XCircle, text: 'Missing' } : { tone: 'neutral' as const, icon: CircleDashed, text: 'Not Applicable' })

/** The petition is still open to its facts: Petitioned, Voting or Sent To Sponsor. */
const OPEN_STATUSES: readonly number[] = [PETITION_STATUS.petitioned, PETITION_STATUS.voting, PETITION_STATUS.sentToSponsor]

/**
 * The canonical checks of the petition (a green tick passed, a red cross missing, grey not applicable), each with its canon, and the facts they need
 * (declaration of freedom, retreat, certificates, scrutiny, celibacy or perpetual vows) the Admin records while the petition is open.
 */
export function ChecksCard({ petition, checks }: { petition: Petition; checks: MilestoneCheck[] }) {
  //#region Hooks
  const save = useSavePetitionFacts()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<FactsValues>({ resolver: zodResolver(factsSchema), mode: 'onBlur', defaultValues: toFactsValues(petition) })
  //#endregion

  //#region Effects
  useEffect(() => { reset(toFactsValues(petition)) }, [petition, reset])
  //#endregion

  //#region Functions
  const counted = checks.filter((item) => item.state !== NOT_APPLICABLE)
  const passed = counted.filter((item) => item.state === PASSED).length
  const editable = petition.canDecide && OPEN_STATUSES.includes(petition.status)
  const vowsLabel = isReligious(petition) ? 'Perpetual Vows On' : 'Promise Of Celibacy On'
  const renderCheck = (item: MilestoneCheck) => {
    const look = lookOf(item.state)
    const detail = [item.on ? formatDate(item.on) : '', item.age !== null ? `Age ${intToText(item.age)}` : ''].filter(Boolean).join(' · ')
    return (
      <Row key={item.checkType} justify="between" align="start" gap={3}>
        <Row gap={2} align="start">
          <Badge tone={look.tone}><Icon as={look.icon} size="xs" /> {look.text}</Badge>
          <Stack gap={0}>
            <Text weight="semibold">{item.label}</Text>
            <Show when={detail}><Text size="xs" tone="muted">{detail}</Text></Show>
          </Stack>
        </Row>
        <Show when={item.canon}><Badge>{item.canon}</Badge></Show>
      </Row>
    )
  }
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toFactsInput(petition, values), {
      onSuccess: (result) => { notify.result(TITLE, result) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Petition Facts', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardCanonicalChecks"
      title="Canonical Checks"
      description={`Measured on the planned date of the ${milestoneName(petition.milestone).toLowerCase()}.`}
      actions={<Badge tone={counted.some((item) => item.state === FAILED) ? 'danger' : 'success'} dot>{intToText(passed)}/{intToText(counted.length)} Passed</Badge>}
    >
      <Stack gap={4}>
        <Stack gap={3}>{checks.map(renderCheck)}</Stack>
        <TertiaryCard id="cardPetitionFacts" title="Documents And Dates" description={editable ? 'Record each date when it is known; the checks are measured again.' : undefined}>
          <Show
            when={editable}
            fallback={(
              <Grid cols={2}>
                <Fact id="txtDeclarationOfFreedomOn" label="Declaration Of Freedom On" value={formatDate(petition.declarationOfFreedomOn)} />
                <Fact id="txtRetreat" label="Retreat" value={petition.retreatDate ? `${formatDate(petition.retreatDate)}${petition.retreatPlace ? ` · ${petition.retreatPlace}` : ''}` : ''} />
                <Fact id="txtCertificatesReceivedOn" label="Certificates Received On" value={formatDate(petition.certificatesReceivedOn)} />
                <Fact id="txtScrutinyOn" label="Scrutiny On" value={formatDate(petition.scrutinyOn)} />
                <Fact id="txtVowsOrCelibacyOn" label={vowsLabel} value={formatDate(isReligious(petition) ? petition.perpetualVowsOn : petition.celibacyPromiseOn)} />
              </Grid>
            )}
          >
            <Form id="formPetitionFacts" onSubmit={(e) => { void submit(e) }}>
              <FormGrid cols={2}>
                <FormTextField control={control} id="dtpDeclarationOfFreedomOn" name="declarationOfFreedomOn" label="Declaration Of Freedom On" type="date" placeholder="Select declaration of freedom on" />
                <FormTextField control={control} id="dtpCertificatesReceivedOn" name="certificatesReceivedOn" label="Certificates Received On" type="date" placeholder="Select certificates received on" />
                <FormTextField control={control} id="dtpRetreatDate" name="retreatDate" label="Retreat Date" type="date" placeholder="Select retreat date" />
                <FormTextField control={control} id="txtRetreatPlace" name="retreatPlace" label="Retreat Place" placeholder="Enter retreat place" maxLength={MILESTONE_FIELD_LIMITS.place} />
                <FormTextField control={control} id="dtpScrutinyOn" name="scrutinyOn" label="Scrutiny On" type="date" placeholder="Select scrutiny on" />
                <FormTextField control={control} id="dtpVowsOrCelibacyOn" name="vowsOrCelibacyOn" label={vowsLabel} type="date" placeholder={`Select ${vowsLabel.toLowerCase()}`} />
              </FormGrid>
              <FormActions variant="inline">
                <Button id="btnSavePetitionFacts" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
              </FormActions>
            </Form>
          </Show>
        </TertiaryCard>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
