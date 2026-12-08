import { useEffect, useMemo, useState } from 'react'
import { Save, X, ListChecks, UserRound } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormRadioGroup, FormSelect, Select } from '@app/components/formControls'
import { Fact, Grid, PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useCommitmentEvents, usePledgeForm, useSavePledges } from '../hooks/useCommitments'
import type { PledgeFormValues } from '../types/Commitment.types'
import {
  COMMITMENT_PATHS, DONOR_TYPE_OPTIONS, emptyPledgeForm, eventIdFromState, eventPickerOptions, groupOptions, orDash, toPledgeFormValues, toPledgeInput,
} from '../utils/commitmentUtils'
import { COMMITMENT_MESSAGES, DONOR_TYPE_IDS, pledgeSchema } from '../validators/Commitment.validator'
import { PledgeItemsTable } from './partials/PledgeItemsTable'

const PAGE_TITLE = 'Pledge'

/**
 * The pledge page (`/my-commitments/pledge`, Donor; legacy pledge screen): the donor chooses a fund-raising event of his organisations (the
 * event of the edited row when opened from My Commitments), then commits per offered item a quantity and a date, individually or for one of
 * his joined groups; the form opens with his open pledges. Save sends every shown item (an empty quantity removes the open pledge), shows the
 * API's message and goes back to My Commitments; Cancel goes back without saving.
 */
export default function PledgeFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const access = useFeatureAccess(COMMITMENT_PATHS.list)
  const events = useCommitmentEvents()
  const save = useSavePledges()
  //#endregion

  //#region States
  const [eventId, setEventId] = useState(() => idToText(eventIdFromState(routeState)))
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  const selectedEventId = toPositiveInt(eventId)
  const pledgeForm = usePledgeForm(selectedEventId)
  const loaded = pledgeForm.data !== undefined && pledgeForm.data.event.eventId === selectedEventId ? pledgeForm.data : undefined
  const groups = loaded?.groups ?? []
  //#endregion

  //#region Form
  const schema = useMemo(() => pledgeSchema(today), [today])
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<PledgeFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPledgeForm() })
  const { fields } = useFieldArray({ control, name: 'lines', keyName: 'fieldKey' })
  const donorTypeId = useWatch({ control, name: 'donorTypeId' })
  const isGroup = donorTypeId === DONOR_TYPE_IDS.group
  //#endregion

  //#region Effects
  /** The form follows the loaded event: its items and the caller's open pledges of them. */
  useEffect(() => { if (loaded) reset(toPledgeFormValues(loaded)) }, [loaded, reset])
  //#endregion

  //#region Handlers
  const handleEvent = (value: string) => {
    setFormError(undefined)
    setEventId(value)
  }

  const handleValid = async (values: PledgeFormValues) => {
    if (!selectedEventId) return
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toPledgeInput(selectedEventId, values)))
      void navigate(COMMITMENT_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PledgeFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(COMMITMENT_PATHS.list) }
  //#endregion

  //#region Render
  if (events.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      {/* One page panel under the title band (owner request 2026-12-07, the pattern of Survey Response): the event picker, then the form with secondary blocks and the Save bar at the panel's bottom edge. */}
      <PagePanel>
      <Show when={events.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(events.error)}</Alert>
      </Show>
      <Grid cols={4}>
        <Select
          id="ddlEvent"
          label="Event"
          required
          autoFocus
          placeholder="Select event"
          options={eventPickerOptions(events.data ?? [])}
          value={eventId}
          onChange={(value) => { handleEvent(value ?? '') }}
        />
      </Grid>
      <Show when={pledgeForm.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(pledgeForm.error)}</Alert>
      </Show>
      <Show when={selectedEventId !== undefined && pledgeForm.isLoading}>
        <PageSpinner />
      </Show>
      {loaded && (
        <>
          <Form id="formPledge" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormRequiredNote id="txtRequiredNote" />
            {/* Event Info and Committed As side by side (owner, 2026-11-25: both panels in one row). */}
            <Grid cols={2}>
              <SecondaryCard id="cardPledgeEventInfo" title="Event Info">
                <Grid cols={3}>
                  <Fact id="txtEventName" label="Event Name" value={loaded.event.eventName} />
                  <Fact id="txtOrganizationName" label="Organization" value={orDash(loaded.event.organizationName)} />
                  <Fact id="txtEventLocation" label="Location" value={orDash(loaded.event.location)} />
                  <Fact id="txtEventStartDate" label="Start Date" value={formatDate(loaded.event.startDate)} />
                  <Fact id="txtEventEndDate" label="End Date" value={formatDate(loaded.event.endDate)} />
                </Grid>
              </SecondaryCard>
              <FormSection id="sectionCommittedAs" level="secondary" icon={<Icon as={UserRound} />} title="Committed As">
                <FormRadioGroup id="rdoCommittedAs" control={control} name="donorTypeId" legend="Committed As" inline options={[...DONOR_TYPE_OPTIONS]} />
                <Show when={isGroup}>
                  <Show when={groups.length > 0} fallback={<Text id="txtNoGroups" tone="muted">{COMMITMENT_MESSAGES.noGroups}</Text>}>
                    <FormGrid cols={2}>
                      <FormSelect id="ddlGroup" control={control} name="groupId" label="Group" required placeholder="Select group" options={groupOptions(groups)} clearable={false} />
                    </FormGrid>
                  </Show>
                </Show>
              </FormSection>
            </Grid>
            <FormSection id="sectionPledgeItems" level="secondary" icon={<Icon as={ListChecks} />} title="Items">
              <PledgeItemsTable control={control} fields={fields} today={today} />
            </FormSection>
            <FormActions>
              <Show when={access.canWrite}>
                <Button id="btnSavePledge" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
              </Show>
              <Button id="btnCancelPledge" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
            </FormActions>
          </Form>
        </>
      )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}
